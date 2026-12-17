using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Upstart.Helpers;
using Upstart.Models.Auth;
using Upstart.Models.Email;
using Upstart.Services.Email;

namespace Upstart.Services.Auth
{
    /// <summary>
    /// Forgot password uses the same OTP pattern as signup:
    /// email 6-digit code → verify → set permanent password.
    /// </summary>
    public class PasswordResetService : IPasswordResetService
    {
        public const string MustChangePasswordClaim = "MustChangePassword";
        public const string PasswordSetupRequiredStatus = "PASSWORD_SETUP_REQUIRED";

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IBackgroundEmailQueue _emailQueue;
        private readonly ITemporaryCredentialService _temporaryCredentials;
        private readonly IPasswordHasher<ApplicationUser> _passwordHasher;
        private readonly AppDbContext _context;
        private readonly PasswordResetSettings _settings;
        private readonly SmtpSettings _smtp;
        private readonly ILogger<PasswordResetService> _logger;

        public PasswordResetService(
            UserManager<ApplicationUser> userManager,
            IBackgroundEmailQueue emailQueue,
            ITemporaryCredentialService temporaryCredentials,
            IPasswordHasher<ApplicationUser> passwordHasher,
            AppDbContext context,
            IOptions<PasswordResetSettings> settings,
            IOptions<SmtpSettings> smtp,
            ILogger<PasswordResetService> logger)
        {
            _userManager = userManager;
            _emailQueue = emailQueue;
            _temporaryCredentials = temporaryCredentials;
            _passwordHasher = passwordHasher;
            _context = context;
            _settings = settings.Value;
            _smtp = smtp.Value;
            _logger = logger;
        }

        public Task<ForgotPasswordResult> SendTemporaryPasswordAsync(string email, string? ipAddress) => SendResetOtpAsync(email, ipAddress);

        public async Task<ForgotPasswordResult> SendResetOtpAsync(string email, string? ipAddress)
        {
            EmailValidator.EnsureValid(email);
            var normalizedEmail = email.Trim();

            var user = await _userManager.FindByEmailAsync(normalizedEmail);

            // Enumeration-safe response when account is unknown/inactive.
            if (user == null || !user.IsActive)
            {
                _logger.LogInformation("Forgot-password OTP requested for unknown/inactive email from {Ip}.",ipAddress ?? "unknown");

                return new ForgotPasswordResult
                {
                    OtpSent = true,
                    Email = normalizedEmail,
                    ExpiresInMinutes = _settings.GetOtpExpiryMinutes(),
                    ExpiresAtUtc = DateTime.UtcNow.AddMinutes(_settings.GetOtpExpiryMinutes()),
                    Message = "If an account exists for that email, a verification code has been sent."
                };
            }

            if (!_smtp.IsConfigured)
            {
                _logger.LogError(
                    "Forgot-password OTP for {Email} blocked: SmtpSettings incomplete on this host.",
                    user.Email);
                return new ForgotPasswordResult
                {
                    OtpSent = false,
                    Email = user.Email!,
                    ExpiresInMinutes = _settings.GetOtpExpiryMinutes(),
                    ExpiresAtUtc = DateTime.UtcNow.AddMinutes(_settings.GetOtpExpiryMinutes()),
                    Message = "We could not send the verification email. Please try again shortly."
                };
            }

            var (sessionId, plainOtp, expiresAtUtc) = await _temporaryCredentials.IssueForgotPasswordOtpAsync(user, ipAddress);
            var expiryMinutes = _settings.GetOtpExpiryMinutes();
            var toEmail = user.Email!;

            // Queue SMTP so the HTTP request does not hang on shared hosts that block/slow outbound mail.
            _emailQueue.Enqueue(
                async (email, ct) =>
                {
                    ct.ThrowIfCancellationRequested();
                    var sent = await email.SendPasswordResetOtpEmailAsync(toEmail, plainOtp, expiryMinutes)
                        .ConfigureAwait(false);
                    if (!sent)
                    {
                        _logger.LogWarning(
                            "Background password-reset OTP email failed for {Email} (from {Ip}).",
                            toEmail,
                            ipAddress ?? "unknown");
                    }
                },
                $"password-reset-otp:{toEmail}");

            return new ForgotPasswordResult
            {
                OtpSent = true,
                SessionId = sessionId,
                UserId = user.Id,
                Email = toEmail,
                ExpiresInMinutes = expiryMinutes,
                ExpiresAtUtc = expiresAtUtc,
                Message = $"We sent a 6-digit verification code to {toEmail}."
            };
        }

        public async Task<ForgotPasswordResult> ResendResetOtpAsync(string email, string? sessionId, string? ipAddress)
        {
            EmailValidator.EnsureValid(email);
            var normalizedEmail = email.Trim();

            var user = await _userManager.FindByEmailAsync(normalizedEmail);
            if (user == null || !user.IsActive)
            {
                return new ForgotPasswordResult
                {
                    OtpSent = true,
                    Email = normalizedEmail,
                    ExpiresInMinutes = _settings.GetOtpExpiryMinutes(),
                    ExpiresAtUtc = DateTime.UtcNow.AddMinutes(_settings.GetOtpExpiryMinutes()),
                    Message = "If an account exists for that email, a verification code has been sent."
                };
            }

            if (!_smtp.IsConfigured)
            {
                _logger.LogError(
                    "Resend password-reset OTP for {Email} blocked: SmtpSettings incomplete on this host.",
                    user.Email);
                return new ForgotPasswordResult
                {
                    OtpSent = false,
                    Email = user.Email!,
                    ExpiresInMinutes = _settings.GetOtpExpiryMinutes(),
                    ExpiresAtUtc = DateTime.UtcNow.AddMinutes(_settings.GetOtpExpiryMinutes()),
                    Message = "We could not send the verification email. Please try again shortly."
                };
            }

            var (newSessionId, plainOtp, expiresAtUtc) = await _temporaryCredentials.ResendForgotPasswordOtpAsync(normalizedEmail, sessionId, ipAddress);
            var expiryMinutes = _settings.GetOtpExpiryMinutes();
            var toEmail = user.Email!;

            _emailQueue.Enqueue(
                async (email, ct) =>
                {
                    ct.ThrowIfCancellationRequested();
                    var sent = await email.SendPasswordResetOtpEmailAsync(toEmail, plainOtp, expiryMinutes)
                        .ConfigureAwait(false);
                    if (!sent)
                    {
                        _logger.LogWarning("Background resend password-reset OTP failed for {Email}.", toEmail);
                    }
                },
                $"password-reset-otp-resend:{toEmail}");

            return new ForgotPasswordResult
            {
                OtpSent = true,
                SessionId = newSessionId,
                UserId = user.Id,
                Email = toEmail,
                ExpiresInMinutes = expiryMinutes,
                ExpiresAtUtc = expiresAtUtc,
                Message = $"We sent a new verification code to {toEmail}."
            };
        }

        public async Task<VerifyOtpResult> VerifyResetOtpAsync(string email,string? sessionId,string otp,string? ipAddress)
        {
            EmailValidator.EnsureValid(email);
            
            var normalizedEmail = email.Trim();

            await _temporaryCredentials.VerifyForgotPasswordOtpAsync(normalizedEmail, sessionId, otp);

            var user = await _userManager.FindByEmailAsync(normalizedEmail) ?? throw new InvalidOperationException("Unable to verify the code. Please try again.");

            var resolvedSession = string.IsNullOrWhiteSpace(sessionId)
                ? (await _context.TemporaryCredentials
                    .AsNoTracking()
                    .Where(c =>
                        c.NormalizedEmail == normalizedEmail.ToUpperInvariant()
                        && c.Purpose == Entities.TemporaryCredential.PurposeForgotPassword
                        && c.ConsumedAtUtc == null
                        && c.VerifiedAtUtc != null)
                    .OrderByDescending(c => c.CreatedAtUtc)
                    .Select(c => c.Id)
                    .FirstOrDefaultAsync()) ?? string.Empty
                : sessionId.Trim();

            _logger.LogInformation("Forgot-password OTP verified for {UserId} from {Ip}.",user.Id, ipAddress ?? "unknown");

            return new VerifyOtpResult
            {
                ResetAllowed = true,
                SessionId = resolvedSession,
                UserId = user.Id,
                Email = user.Email ?? normalizedEmail,
                ExpiresAt = DateTime.UtcNow.AddMinutes(_settings.ResetTokenExpiryMinutes),
                Message = "Code verified. You can now set a new password."
            };
        }

        public async Task ResetPasswordAfterOtpAsync(ResetPasswordRequest request, string? ipAddress)
        {
            foreach (var error in request.ValidateForOtpSession())
            {
                throw new InvalidOperationException(error);
            }

            var email = request.Email!.Trim();

            var sessionId = request.SessionId!.Trim();
            
            var password = request.GetPassword();

            await _temporaryCredentials.EnsureForgotPasswordVerifiedAsync(email, sessionId);

            var user = await _userManager.FindByEmailAsync(email) ?? throw new InvalidOperationException("Unable to reset the password. Please try again.");

            var newHash = _passwordHasher.HashPassword(user, password);
            
            await UpdatePasswordViaStoredProcedureAsync(user.Id, newHash, ipAddress ?? "PASSWORD_RESET");
            
            DetachUser(user.Id);
            
            await TrySetPermanentPasswordViaIdentityAsync(user.Id, password);

            await _temporaryCredentials.ConsumeAsync(user);

            _logger.LogInformation("Password reset via OTP completed for {UserId} from {Ip}.", user.Id, ipAddress ?? "unknown");
        }

        public async Task ChangePasswordAsync(ApplicationUser user, ChangePasswordRequest request, string? ipAddress)
        {
            var currentRaw = request.CurrentPassword ?? string.Empty;
            var current = currentRaw.Trim();
            var next = (request.NewPassword ?? string.Empty).Trim();
            var confirm = (request.ConfirmPassword ?? string.Empty).Trim();

            ValidateNewPassword(next, confirm);

            // Always reload — PasswordHash may have been updated via SP outside this instance.
            DetachUser(user.Id);
            var fresh = await _userManager.FindByIdAsync(user.Id) ?? throw new InvalidOperationException("Account not found.");

            var identityOk = await _userManager.CheckPasswordAsync(fresh, current) || (!string.Equals(current, currentRaw, StringComparison.Ordinal) && await _userManager.CheckPasswordAsync(fresh, currentRaw));

            // Admin-create temp password remains valid until first successful change.
            var tempOk = !identityOk && await _temporaryCredentials.MatchesAsync(fresh, current);

            if (!identityOk && !tempOk)
            {
                throw new InvalidOperationException("The current password is incorrect. If you just used the temporary password, sign out and sign in again, or use Forgot password.");
            }

            var newHash = _passwordHasher.HashPassword(fresh, next);
            
            await UpdatePasswordViaStoredProcedureAsync(fresh.Id, newHash, ipAddress ?? "PASSWORD_SETUP");
            
            DetachUser(fresh.Id);
            
            await TrySetPermanentPasswordViaIdentityAsync(fresh.Id, next);
            
            await _temporaryCredentials.ConsumeAsync(fresh);

            _logger.LogInformation("Password changed for {UserId} from {Ip}.", fresh.Id, ipAddress ?? "unknown");
        }

        /// <summary>
        /// Sets the permanent password after temp-password login.
        /// Never validates current/temp password here — login already did that.
        /// </summary>
        public async Task SetupPasswordAsync(ApplicationUser user, SetupPasswordRequest request, string? ipAddress)
        {
            var next = (request.NewPassword ?? string.Empty).Trim();
            var confirm = (request.ConfirmPassword ?? string.Empty).Trim();
            ValidateNewPassword(next, confirm);

            DetachUser(user.Id);

            var fresh = await _userManager.FindByIdAsync(user.Id) ?? throw new InvalidOperationException("Account not found.");

            var mustChange = await UserMustChangePasswordAsync(_userManager, fresh);

            if (!mustChange)
            {
                // Already completed (e.g. retry after success while old JWT still forced this page).
                // Still clear any leftover temp rows so the client can proceed with a fresh token.
                await _temporaryCredentials.ConsumeAsync(fresh);
                
                _logger.LogInformation("Setup-password no-op for {UserId}: MustChangePassword already cleared.",fresh.Id);
                
                return;
            }

            // Intentionally no CheckPasswordAsync / MatchesAsync here.
            // The authenticated JWT proves the user signed in with the temporary password.

            var newHash = _passwordHasher.HashPassword(fresh, next);

            await UpdatePasswordViaStoredProcedureAsync(fresh.Id, newHash, ipAddress ?? "PASSWORD_SETUP");
            
            DetachUser(fresh.Id);
            
            await TrySetPermanentPasswordViaIdentityAsync(fresh.Id, next);
            
            await _temporaryCredentials.ConsumeAsync(fresh);

            _logger.LogInformation("Setup-password completed for {UserId} from {Ip}.", fresh.Id, ipAddress ?? "unknown");
        }

        public static async Task<bool> UserMustChangePasswordAsync(UserManager<ApplicationUser> userManager, ApplicationUser user)
        {
            var claims = await userManager.GetClaimsAsync(user);
            
            return claims.Any(c => c.Type == MustChangePasswordClaim && string.Equals(c.Value, "true", StringComparison.OrdinalIgnoreCase));
        }

        private void DetachUser(string userId)
        {
            var tracked = _context.ChangeTracker.Entries<ApplicationUser>().Where(e => e.Entity.Id == userId).ToList();

            foreach (var entry in tracked)
            {
                entry.State = EntityState.Detached;
            }
        }

        private static void ValidateNewPassword(string next, string confirm) => PasswordPolicy.EnsureNewPassword(next, confirm, requireConfirmation: true);

        private async Task UpdatePasswordViaStoredProcedureAsync(string userId, string passwordHash, string modifiedBy)
        {
            var connection = _context.Database.GetDbConnection();
            var shouldClose = connection.State != System.Data.ConnectionState.Open;

            try
            {
                if (shouldClose)
                {
                    await connection.OpenAsync();
                }

                await using var command = connection.CreateCommand();
                command.CommandText = "dbo.SP_USERS_INSERT_RECORDS";
                command.CommandType = System.Data.CommandType.StoredProcedure;

                AddParam(command, "@Action", "UPDATE_PASSWORD");
                AddParam(command, "@UserId", userId);
                AddParam(command, "@PasswordHash", passwordHash);
                AddParam(command, "@CreatedBy", modifiedBy);

                var outUserId = AddOutputParam(command, "@OutUserId", 450);
                var outUserName = AddOutputParam(command, "@OutUserName", 256);

                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync()) { }
                await reader.CloseAsync();
            }
            finally
            {
                if (shouldClose && connection.State == System.Data.ConnectionState.Open)
                {
                    await connection.CloseAsync();
                }
            }
        }

        private async Task TrySetPermanentPasswordViaIdentityAsync(string userId, string plainPassword)
        {
            DetachUser(userId);
            var fresh = await _userManager.FindByIdAsync(userId);
            if (fresh == null)
            {
                return;
            }

            try
            {
                // Atomic reset — never RemovePassword + AddPassword (Remove can leave the account with no hash).
                var token = await _userManager.GeneratePasswordResetTokenAsync(fresh);
                var reset = await _userManager.ResetPasswordAsync(fresh, token, plainPassword);
                if (reset.Succeeded)
                {
                    return;
                }

                _logger.LogWarning(
                    "Identity password reset sync failed for {UserId}: {Error}. SP hash remains the login source.", userId,reset.Errors.FirstOrDefault()?.Description ?? "unknown");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Identity permanent password sync threw for {UserId}.", userId);
            }
            finally
            {
                DetachUser(userId);
            }
        }

        private static void AddParam(System.Data.Common.DbCommand command, string name, object? value)
        {
            var p = command.CreateParameter();
            p.ParameterName = name;
            p.Value = value ?? DBNull.Value;
            command.Parameters.Add(p);
        }

        private static System.Data.Common.DbParameter AddOutputParam(System.Data.Common.DbCommand command,string name,int size)
        {
            var p = command.CreateParameter();
            p.ParameterName = name;
            p.DbType = System.Data.DbType.String;
            p.Size = size;
            p.Direction = System.Data.ParameterDirection.Output;
            command.Parameters.Add(p);
            return p;
        }
    }
}
