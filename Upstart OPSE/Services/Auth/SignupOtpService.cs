using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Helpers;
using Upstart.Models.Auth;
using Upstart.Services.Email;

namespace Upstart.Services.Auth
{
    /// <summary>
    /// Signup flow (deferred user creation):
    /// 1) Validate signup details and store them + OTP hash in SETUP_PENDING_SIGNUPS only
    /// 2) Email the OTP
    /// 3) On verify → insert the real user into masters/Identity, delete pending row, issue JWT
    /// </summary>
    public class SignupOtpService : ISignupOtpService
    {
        private static readonly JsonSerializerOptions PayloadJsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AppDbContext _context;
        private readonly IUserRegistrationService _registrationService;
        private readonly IJwtTokenService _jwtTokenService;
        private readonly IRoleService _roleService;
        private readonly IProfileCompletionService _profileCompletion;
        private readonly IEmailService _emailService;
        private readonly IOtpService _otpService;
        private readonly PasswordResetSettings _settings;
        private readonly IHostEnvironment _environment;
        private readonly ILogger<SignupOtpService> _logger;

        public SignupOtpService(UserManager<ApplicationUser> userManager,AppDbContext context,IUserRegistrationService registrationService, IJwtTokenService jwtTokenService,IRoleService roleService,IProfileCompletionService profileCompletion,IEmailService emailService,IOtpService otpService,IOptions<PasswordResetSettings> settings,IHostEnvironment environment,ILogger<SignupOtpService> logger)
        {
            _userManager = userManager;
            _context = context;
            _registrationService = registrationService;
            _jwtTokenService = jwtTokenService;
            _roleService = roleService;
            _profileCompletion = profileCompletion;
            _emailService = emailService;
            _otpService = otpService;
            _settings = settings.Value;
            _environment = environment;
            _logger = logger;
        }

        // -----------------------------------------------------------------
        // START — store pending signup + OTP only (no master/Identity insert yet)
        // -----------------------------------------------------------------
        public async Task<StartSignupResult> StartSignupAsync(RegisterModel model, string? ipAddress)
        {
            await ValidateNewSignupAsync(model);

            var email = model.Email.Trim();
            var session = await CreateAndStorePendingAsync(model, ipAddress);
            var delivered = await SendOtpEmailAsync(email, session.PlainOtp, session.SessionId);

            return new StartSignupResult
            {
                OtpSent = delivered,
                SessionId = session.SessionId,
                Email = email,
                Username = string.Empty,
                ExpiresInMinutes = _settings.GetOtpExpiryMinutes(),
                ExpiresAtUtc = session.ExpiresAtUtc,
                Message = delivered
                    ? $"We sent a 6-digit verification code to {email}. Your account will be created after you verify."
                    : "We could not send the verification email. Please try again shortly."
            };
        }

        // -----------------------------------------------------------------
        // RESEND — new OTP for an existing pending signup (still no user row)
        // -----------------------------------------------------------------
        public async Task<StartSignupResult> ResendOtpAsync(string email, string? sessionId, string? ipAddress)
        {
            EmailValidator.EnsureValid(email);
            
            var normalizedEmail = email.Trim().ToUpperInvariant();

            var row = await ResolvePendingAsync(normalizedEmail, sessionId) ?? throw new InvalidOperationException("No pending verification found. Please sign up again.");

            if (await _userManager.FindByEmailAsync(row.Email) != null)
            {
                _context.PendingSignups.Remove(row);
                await _context.SaveChangesAsync();

                throw new InvalidOperationException("This email is already registered. Please sign in.");
            }

            EnforceRateLimit(row);

            var ticket = _otpService.ResendOtp(_settings.GetOtpExpiryMinutes());
            row.OtpHash = ticket.OtpHash;
            row.ExpiresAt = ticket.ExpiresAtUtc;
            row.FailedAttempts = 0;
            row.OtpSendCount += 1;
            row.ClientIp = ipAddress ?? row.ClientIp;

            await _context.SaveChangesAsync();

            var delivered = await SendOtpEmailAsync(row.Email, ticket.PlainOtp, row.SessionId);

            return new StartSignupResult
            {
                OtpSent = delivered,
                SessionId = row.SessionId,
                Email = row.Email,
                Username = string.Empty,
                ExpiresInMinutes = _settings.GetOtpExpiryMinutes(),
                ExpiresAtUtc = row.ExpiresAt,
                Message = delivered
                    ? $"We sent a new verification code to {row.Email}."
                    : "We could not send the verification email. Please try again shortly."
            };
        }

        // -----------------------------------------------------------------
        // VERIFY — OTP ok → insert user into database → JWT
        // -----------------------------------------------------------------
        public async Task<AuthLoginResponse> VerifyAndRegisterAsync(SignupVerifyRequest request, string? ipAddress)
        {
            EmailValidator.EnsureValid(request?.Email);
            var email = request!.Email.Trim();
            var otp = request.GetOtp();

            if (otp.Length == 0)
            {
                throw new InvalidOperationException("Verification code is required.");
            }

            var row = await ResolvePendingAsync(email.ToUpperInvariant(), request.SessionId) ?? throw new InvalidOperationException("No pending verification found. Please sign up again.");

            if (DateTime.UtcNow > row.ExpiresAt)
            {
                _context.PendingSignups.Remove(row);

                await _context.SaveChangesAsync();
                
                throw new InvalidOperationException("The verification code has expired. Please sign up again.");
            }

            if (!_otpService.VerifyOtp(otp, row.OtpHash))
            {
                row.FailedAttempts++;
                if (row.FailedAttempts >= _settings.MaxFailedAttempts)
                {
                    _context.PendingSignups.Remove(row);

                    await _context.SaveChangesAsync();

                    _logger.LogWarning("Signup OTP locked out for {Email} from {Ip}.", row.Email, ipAddress ?? "unknown");

                    throw new InvalidOperationException("Too many invalid attempts. Please sign up again.");
                }

                await _context.SaveChangesAsync();

                throw new InvalidOperationException("The verification code is incorrect.");
            }

            var model = DeserializePayload(row.PayloadJson)
                ?? throw new InvalidOperationException("Signup details are missing. Please sign up again.");

            // OTP verified — only now create the real account in masters / Identity.
            var registerResult = await _registrationService.RegisterAsync(model, sendWelcomeEmail: true);

            _context.PendingSignups.Remove(row);

            await _context.SaveChangesAsync();

            var user = await _userManager.FindByIdAsync(registerResult.UserId) ?? throw new InvalidOperationException("Unable to complete verification. Please try again.");

            // Ensure email is confirmed after OTP success (SP already sets confirmed=1; keep explicit).
            await _registrationService.ConfirmEmailAsync(user.Id);

            _logger.LogInformation("Signup OTP verified; user created for {Email}. UserId={UserId}.",row.Email, user.Id);

            var role = RoleNormalizer.Normalize(model.Role);

            var isSuperAdmin = await _roleService.IsSuperAdminAsync(user.Id);

            var (token, expiration) = await _jwtTokenService.CreateTokenAsync(user, role, isSuperAdmin);

            var completion = await _profileCompletion.GetCompletionStatusAsync(user.Id);

            return new AuthLoginResponse
            {
                Token = token,
                Expiration = expiration,
                Role = role,
                UserId = user.Id,
                Username = user.UserName ?? registerResult.Username,
                IsSuperAdmin = isSuperAdmin,
                DashboardRoute = isSuperAdmin ? "/dashboard/admin" : _roleService.GetDashboardRoute(role),
                RequiresProfileCompletion = !completion.ProfileCompleted && !completion.SkipsCompletion,
                IsProfileComplete = completion.ProfileCompleted,
                MissingProfileFields = completion.MissingFields
            };
        }

        private async Task<(string SessionId, string PlainOtp, DateTime ExpiresAtUtc)> CreateAndStorePendingAsync(RegisterModel model,string? ipAddress)
        {
            var email = model.Email.Trim();
            var normalizedEmail = email.ToUpperInvariant();

            var existingForRate = await _context.PendingSignups
                .Where(o => o.NormalizedEmail == normalizedEmail)
                .OrderByDescending(o => o.CreatedAt)
                .FirstOrDefaultAsync();

            EnforceRateLimit(existingForRate);

            var sendCount = 1;

            var windowStart = DateTime.UtcNow;

            if (existingForRate != null && existingForRate.RateLimitWindowStart > DateTime.UtcNow.AddHours(-1))
            {
                sendCount = existingForRate.OtpSendCount + 1;
                windowStart = existingForRate.RateLimitWindowStart;
            }

            await RemovePendingForEmailAsync(normalizedEmail);

            var ticket = _otpService.IssueOtp(_settings.GetOtpExpiryMinutes());
            var sessionId = Guid.NewGuid().ToString("N");
            var now = DateTime.UtcNow;

            var row = new PendingSignup
            {
                SessionId = sessionId,
                Email = email,
                NormalizedEmail = normalizedEmail,
                PayloadJson = SerializePayload(model),
                OtpHash = ticket.OtpHash,
                ExpiresAt = ticket.ExpiresAtUtc,
                FailedAttempts = 0,
                OtpSendCount = sendCount,
                RateLimitWindowStart = windowStart,
                CreatedAt = now,
                ClientIp = ipAddress
            };

            _context.PendingSignups.Add(row);
            await _context.SaveChangesAsync();

            return (sessionId, ticket.PlainOtp, ticket.ExpiresAtUtc);
        }

        private static string SerializePayload(RegisterModel model)
        {
            var payload = new PendingSignupPayload
            {
                FirstName = model.FirstName.Trim(),
                MiddleName = string.IsNullOrWhiteSpace(model.MiddleName) ? null : model.MiddleName.Trim(),
                LastName = model.LastName.Trim(),
                Email = model.Email.Trim(),
                Password = model.Password,
                Role = RoleNormalizer.Normalize(model.Role),
                CNIC = string.IsNullOrWhiteSpace(model.CNIC) ? null : model.CNIC.Trim(),
                Address = string.IsNullOrWhiteSpace(model.Address) ? null : model.Address.Trim(),
                Address2 = string.IsNullOrWhiteSpace(model.Address2) ? null : model.Address2.Trim(),
                DateOfBirth = model.DateOfBirth
            };

            return JsonSerializer.Serialize(payload, PayloadJsonOptions);
        }

        private static RegisterModel? DeserializePayload(string payloadJson)
        {
            if (string.IsNullOrWhiteSpace(payloadJson))
            {
                return null;
            }

            var payload = JsonSerializer.Deserialize<PendingSignupPayload>(payloadJson, PayloadJsonOptions);
            if (payload == null || string.IsNullOrWhiteSpace(payload.Email) || string.IsNullOrWhiteSpace(payload.Password))
            {
                return null;
            }

            return new RegisterModel
            {
                FirstName = payload.FirstName ?? string.Empty,
                MiddleName = payload.MiddleName,
                LastName = payload.LastName ?? string.Empty,
                Email = payload.Email,
                Password = payload.Password,
                Role = payload.Role ?? string.Empty,
                CNIC = payload.CNIC,
                Address = payload.Address,
                Address2 = payload.Address2,
                DateOfBirth = payload.DateOfBirth
            };
        }

        private async Task<bool> SendOtpEmailAsync(string email, string plainOtp, string sessionId)
        {
            var delivered = await _emailService.SendSignupOtpEmailAsync(email, plainOtp, _settings.GetOtpExpiryMinutes());
            if (!delivered)
            {
                if (_environment.IsDevelopment())
                {
                    _logger.LogWarning("SMTP delivery unavailable. Development signup OTP for {Email} is {Otp} (session {SessionId}).",email, plainOtp, sessionId);
                }
                else
                {
                    _logger.LogWarning("SMTP delivery unavailable for signup OTP to {Email} (session {SessionId}).",email, sessionId);
                }
            }

            return delivered;
        }

        private async Task ValidateNewSignupAsync(RegisterModel model)
        {
            if (model == null)
            {
                throw new InvalidOperationException("Registration details are required.");
            }

            var firstName = (model.FirstName ?? string.Empty).Trim();

            var lastName = (model.LastName ?? string.Empty).Trim();

            var email = (model.Email ?? string.Empty).Trim();

            var password = model.Password ?? string.Empty;

            var role = RoleNormalizer.Normalize(model.Role);

            if (firstName.Length == 0)
            {
                throw new InvalidOperationException("First name is required.");
            }

            if (lastName.Length == 0)
            {
                throw new InvalidOperationException("Last name is required.");
            }

            EmailValidator.EnsureValid(email);
            model.Email = email;
            model.FirstName = firstName;
            model.LastName = lastName;

            PasswordPolicy.EnsureValid(password);

            if (model.ConfirmPassword != null)
            {
                PasswordPolicy.EnsureMatch(password, model.ConfirmPassword);
            }

            if (!RoleNormalizer.IsValidRole(role))
            {
                throw new InvalidOperationException("Invalid role selected.");
            }

            if (string.Equals(role, AppRoles.Admin, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Invalid role selected.");
            }

            if (!string.IsNullOrWhiteSpace(model.CNIC)
                && !System.Text.RegularExpressions.Regex.IsMatch(model.CNIC.Trim(), @"^\d{5}-\d{7}-\d{1}$"))
            {
                throw new InvalidOperationException("CNIC must be in format 12345-1234567-1.");
            }

            if (await _userManager.FindByEmailAsync(email) != null)
            {
                throw new InvalidOperationException("Email is already registered.");
            }
        }

        private void EnforceRateLimit(PendingSignup? existing)
        {
            if (existing == null)
            {
                return;
            }

            if (existing.RateLimitWindowStart <= DateTime.UtcNow.AddHours(-1))
            {
                return;
            }

            if (existing.OtpSendCount >= _settings.MaxOtpRequestsPerHour)
            {
                throw new InvalidOperationException("Too many verification emails. Please try again in an hour.");
            }
        }

        private async Task<PendingSignup?> ResolvePendingAsync(string normalizedEmail, string? sessionId)
        {
            if (!string.IsNullOrWhiteSpace(sessionId))
            {
                var bySession = await _context.PendingSignups
                    .FirstOrDefaultAsync(o => o.SessionId == sessionId.Trim());
                if (bySession != null
                    && string.Equals(bySession.NormalizedEmail, normalizedEmail, StringComparison.OrdinalIgnoreCase))
                {
                    return bySession;
                }
            }

            return await _context.PendingSignups.Where(o => o.NormalizedEmail == normalizedEmail)
                .OrderByDescending(o => o.CreatedAt)
                .FirstOrDefaultAsync();
        }

        private async Task RemovePendingForEmailAsync(string normalizedEmail)
        {
            var existing = await _context.PendingSignups.Where(o => o.NormalizedEmail == normalizedEmail).ToListAsync();

            if (existing.Count == 0)
            {
                return;
            }

            _context.PendingSignups.RemoveRange(existing);

            await _context.SaveChangesAsync();
        }

        private sealed class PendingSignupPayload
        {
            public string? FirstName { get; set; }
            public string? MiddleName { get; set; }
            public string? LastName { get; set; }
            public string? Email { get; set; }
            public string? Password { get; set; }
            public string? Role { get; set; }
            public string? CNIC { get; set; }
            public string? Address { get; set; }
            public string? Address2 { get; set; }
            public DateTime? DateOfBirth { get; set; }
        }
    }
}
