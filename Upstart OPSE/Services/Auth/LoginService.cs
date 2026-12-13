using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Models.Auth;
using Upstart.Services.Email;
using Upstart.Services.Platform;

namespace Upstart.Services.Auth
{
    public class LoginService : ILoginService
    {
        private const string InvalidCredentials = "Invalid username or password.";

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IJwtTokenService _jwtTokenService;
        private readonly IRoleService _roleService;
        private readonly IProfileCompletionService _profileCompletion;
        private readonly ITemporaryCredentialService _temporaryCredentials;
        private readonly IBackgroundEmailQueue _emailQueue;
        private readonly INetworkIpService _networkIp;
        private readonly IMessagingService _messaging;
        private readonly ILogger<LoginService> _logger;

        public LoginService(
            UserManager<ApplicationUser> userManager,
            IJwtTokenService jwtTokenService,
            IRoleService roleService,
            IProfileCompletionService profileCompletion,
            ITemporaryCredentialService temporaryCredentials,
            IBackgroundEmailQueue emailQueue,
            INetworkIpService networkIp,
            IMessagingService messaging,
            ILogger<LoginService> logger)
        {
            _userManager = userManager;
            _jwtTokenService = jwtTokenService;
            _roleService = roleService;
            _profileCompletion = profileCompletion;
            _temporaryCredentials = temporaryCredentials;
            _emailQueue = emailQueue;
            _networkIp = networkIp;
            _messaging = messaging;
            _logger = logger;
        }

        public async Task<AuthLoginResponse> LoginAsync(LoginModel model, string? ipAddress)
        {
            var identifier = (model.Username ?? string.Empty).Trim();
            var password = (model.Password ?? string.Empty).Trim();

            if (identifier.Length == 0 || password.Length == 0)
            {
                throw new UnauthorizedAccessException(InvalidCredentials);
            }

            // Sign-in uses SETUP_USERS_PERSONAL_MASTER.UserName only (not email).
            var user = await _userManager.FindByNameAsync(identifier);
            if (user == null)
            {
                // Exact / case-insensitive fallback on the personal-master username column.
                user = await _userManager.Users.FirstOrDefaultAsync(u => u.UserName != null && u.UserName.ToLower() == identifier.ToLower());
            }

            if (user == null)
            {
                _logger.LogInformation("Login failed for unknown username from {Ip}.", ipAddress ?? "unknown");
                throw new UnauthorizedAccessException(InvalidCredentials);
            }

            var passwordOk = await _userManager.CheckPasswordAsync(user, password);
            var requiresPasswordChange = await PasswordResetService.UserMustChangePasswordAsync(_userManager, user);
            var matchedViaTempCredential = false;

            // Admin-issued temporary passwords are verified against SETUP_TEMPORARY_CREDENTIALS when Identity hash does not match.
            if (!passwordOk && requiresPasswordChange)
            {
                passwordOk = await _temporaryCredentials.MatchesAsync(user, password);
                matchedViaTempCredential = passwordOk;
            }

            if (!passwordOk)
            {
                _logger.LogInformation("Login failed for {UserId} from {Ip}.", user.Id, ipAddress ?? "unknown");
                throw new UnauthorizedAccessException(InvalidCredentials);
            }

            if (!user.EmailConfirmed)
            {
                _logger.LogInformation("Login blocked for unverified email {UserId} from {Ip}.",user.Id, ipAddress ?? "unknown");
                
                throw new UnauthorizedAccessException("Please verify your email with the OTP we sent before signing in.");
            }

            var isSuperAdmin = await _roleService.IsSuperAdminAsync(user.Id);

            if (!user.IsActive && !isSuperAdmin)
            {
                throw new UnauthorizedAccessException("This account is deactivated. Please contact support.");
            }

            // Only enforce temp-credential row expiry when the password was matched against that row.
            // Identity password + MustChangePassword claim alone is enough for admin-created defaults.
            if (requiresPasswordChange && matchedViaTempCredential)
            {
                try
                {
                    await _temporaryCredentials.VerifyActiveAsync(user);
                }
                catch (InvalidOperationException ex)
                {
                    throw new UnauthorizedAccessException(ex.Message);
                }
            }

            var role = await _roleService.GetUserRoleAsync(user.Id);
            if (string.IsNullOrWhiteSpace(role) && isSuperAdmin)
            {
                role = AppRoles.Admin;
            }

            var loggedInAtUtc = DateTime.UtcNow;

            var (token, expiration) = await _jwtTokenService.CreateTokenAsync(user, role, isSuperAdmin, passwordSetupRequired: requiresPasswordChange);

            var completion = requiresPasswordChange ? null : await _profileCompletion.GetCompletionStatusAsync(user.Id);


            var requiresProfileCompletion = completion != null && !completion.ProfileCompleted && !completion.SkipsCompletion;

            // Always notify on successful sign-in — background queue so SMTP never blocks login.
            QueueLoginAlert(user, loggedInAtUtc, ipAddress);

            // Day-one inbox: pin Upstart Support (Super Admin) + all active admins
            try
            {
                await _messaging.SeedSupportInboxAsync(user.Id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Support inbox seeding failed for {UserId}.", user.Id);
            }

            return new AuthLoginResponse
            {
                Token = token,
                Expiration = expiration,
                Role = role,
                UserId = user.Id,
                Username = user.UserName ?? string.Empty,
                IsSuperAdmin = isSuperAdmin,
                DashboardRoute = isSuperAdmin ? "/dashboard/admin" : _roleService.GetDashboardRoute(role),
                RequiresProfileCompletion = requiresProfileCompletion,
                IsProfileComplete = completion?.ProfileCompleted ?? true,
                MissingProfileFields = completion?.MissingFields ?? Array.Empty<string>(),
                RequiresPasswordChange = requiresPasswordChange,
                PasswordSetupStatus = requiresPasswordChange
                    ? PasswordResetService.PasswordSetupRequiredStatus
                    : null
            };
        }

        private void QueueLoginAlert(ApplicationUser user, DateTime loggedInAtUtc, string? ipAddress)
        {
            var toEmail = user.Email?.Trim();
            if (string.IsNullOrWhiteSpace(toEmail))
            {
                _logger.LogWarning(
                    "Skipping login alert for {UserId} ({UserName}): no email on account.",
                    user.Id,
                    user.UserName);
                return;
            }

            var displayName = !string.IsNullOrWhiteSpace(user.FirstName)
                ? user.FirstName.Trim()
                : (user.UserName ?? toEmail);
            var userName = user.UserName ?? toEmail;
            var capturedIp = ipAddress;

            _emailQueue.Enqueue(
                async (email, ct) =>
                {
                    ct.ThrowIfCancellationRequested();

                    // Resolve public / Wi‑Fi IP when the HTTP peer is only loopback (local Vite proxy).
                    var resolvedIp = await _networkIp.ResolveLoginIpAsync(capturedIp, ct).ConfigureAwait(false);

                    _logger.LogInformation(
                        "Sending login alert to {Email} for user {UserName} from IP {Ip}.",
                        toEmail,
                        userName,
                        resolvedIp);

                    var sent = await email.SendLoginAlertEmailAsync(
                        toEmail,
                        displayName,
                        loggedInAtUtc,
                        resolvedIp).ConfigureAwait(false);

                    if (!sent)
                    {
                        _logger.LogError(
                            "Login alert email FAILED for {Email} (user {UserName}) at {LoggedInAtUtc:o}.",
                            toEmail,
                            userName,
                            loggedInAtUtc);
                    }
                    else
                    {
                        _logger.LogInformation(
                            "Login alert email SUCCEEDED for {Email} (user {UserName}).",
                            toEmail,
                            userName);
                    }
                },
                $"login-alert:{toEmail}");
        }
    }
}
