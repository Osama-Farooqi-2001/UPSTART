using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Upstart.Entities;
using Upstart.Models.Auth;

namespace Upstart.Services.Auth
{
    public class TemporaryCredentialService : ITemporaryCredentialService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AppDbContext _context;
        private readonly IPasswordHasher<ApplicationUser> _passwordHasher;
        private readonly IOtpService _otpService;
        private readonly PasswordResetSettings _settings;
        private readonly ILogger<TemporaryCredentialService> _logger;

        public TemporaryCredentialService(UserManager<ApplicationUser> userManager,AppDbContext context,IPasswordHasher<ApplicationUser> passwordHasher,IOtpService otpService,IOptions<PasswordResetSettings> settings,ILogger<TemporaryCredentialService> logger)
        {
            _userManager = userManager;
            _context = context;
            _passwordHasher = passwordHasher;
            _otpService = otpService;
            _settings = settings.Value;
            _logger = logger;
        }

        /// <summary>Default initial password for admin-created accounts (must change on first login).</summary>
        public const string AdminDefaultPassword = "Pakistan@123";

        public string GenerateTemporaryPassword() => AdminDefaultPassword;

        public async Task<string> IssueAsync(
            ApplicationUser user,
            string purpose,
            string? ipAddress,
            CancellationToken cancellationToken = default)
        {
            if (user == null)
            {
                throw new ArgumentNullException(nameof(user));
            }

            var userId = user.Id;
            var email = user.Email ?? string.Empty;
            var plain = GenerateTemporaryPassword();
            var passwordHash = _passwordHasher.HashPassword(user, plain);
            var otpHash = _otpService.HashOtp(plain);

            await ExpireAsync(user, cancellationToken);
            DetachUser(userId);

            var passwordSet = await TrySetIdentityPasswordAsync(userId, plain);
            if (!passwordSet)
            {
                await UpdatePasswordViaStoredProcedureAsync(userId, passwordHash, "TEMP_CREDENTIAL");
                DetachUser(userId);
            }

            var now = DateTime.UtcNow;
            // Admin-create default password stays usable until first change; OTP expiry only applies to forgot-password.
            var expiresAt = string.Equals(purpose, TemporaryCredential.PurposeAdminCreate, StringComparison.OrdinalIgnoreCase) ? now.AddDays(90) : now.AddMinutes(_settings.GetOtpExpiryMinutes());

            _context.TemporaryCredentials.Add(new TemporaryCredential
            {
                Id = Guid.NewGuid().ToString("N"),
                UserId = userId,
                Email = email,
                NormalizedEmail = email.Trim().ToUpperInvariant(),
                CredentialHash = otpHash,
                Purpose = purpose,
                ExpiresAtUtc = expiresAt,
                VerifiedAtUtc = null,
                ConsumedAtUtc = null,
                FailedAttempts = 0,
                CreatedAtUtc = now,
                ClientIp = ipAddress
            });
            await _context.SaveChangesAsync(cancellationToken);

            var freshUser = await _userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("Unable to finalize the temporary password.");
            
            await SetMustChangePasswordFlagAsync(freshUser, required: true);

            _logger.LogInformation("Temporary login credential issued for {UserId} purpose={Purpose}.",userId, purpose);

            return plain;
        }

        public async Task<(string SessionId, string PlainOtp, DateTime ExpiresAtUtc)> IssueForgotPasswordOtpAsync(ApplicationUser user,string? ipAddress,CancellationToken cancellationToken = default)
        {
            await ExpireForgotPasswordForEmailAsync(user.Email ?? string.Empty, cancellationToken);

            var ticket = _otpService.IssueOtp(_settings.GetOtpExpiryMinutes());
            var sessionId = Guid.NewGuid().ToString("N");
            var now = DateTime.UtcNow;

            _context.TemporaryCredentials.Add(new TemporaryCredential
            {
                Id = sessionId,
                UserId = user.Id,
                Email = user.Email ?? string.Empty,
                NormalizedEmail = (user.Email ?? string.Empty).Trim().ToUpperInvariant(),
                CredentialHash = ticket.OtpHash,
                Purpose = TemporaryCredential.PurposeForgotPassword,
                ExpiresAtUtc = ticket.ExpiresAtUtc,
                VerifiedAtUtc = null,
                ConsumedAtUtc = null,
                FailedAttempts = 0,
                CreatedAtUtc = now,
                ClientIp = ipAddress
            });
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Forgot-password OTP issued for {UserId} session={SessionId}.",user.Id, sessionId);

            return (sessionId, ticket.PlainOtp, ticket.ExpiresAtUtc);
        }

        public async Task<(string SessionId, string PlainOtp, DateTime ExpiresAtUtc)> ResendForgotPasswordOtpAsync(string email,string? sessionId,string? ipAddress,CancellationToken cancellationToken = default)
        {
            var user = await _userManager.FindByEmailAsync((email ?? string.Empty).Trim()) ?? throw new InvalidOperationException("Unable to resend the code. Please try again.");

            // Fresh OTP session (same as signup resend issuing a new code).
            return await IssueForgotPasswordOtpAsync(user, ipAddress, cancellationToken);
        }

        public async Task VerifyForgotPasswordOtpAsync(string email,string? sessionId,string otp,CancellationToken cancellationToken = default)
        {
            var entered = (otp ?? string.Empty).Trim();
            if (entered.Length == 0)
            {
                throw new InvalidOperationException("Verification code is required.");
            }

            var row = await ResolveForgotPasswordRowAsync(email, sessionId, cancellationToken) ?? throw new InvalidOperationException("No password reset session found. Please request a new code.");

            if (row.IsExpired)
            {
                row.ConsumedAtUtc = DateTime.UtcNow;
                
                await _context.SaveChangesAsync(cancellationToken);

                throw new InvalidOperationException("The verification code has expired. Request a new code.");
            }

            if (row.IsConsumed)
            {
                throw new InvalidOperationException("This verification code has already been used. Request a new code.");
            }

            if (!_otpService.VerifyOtp(entered, row.CredentialHash))
            {
                row.FailedAttempts++;
                if (row.FailedAttempts >= Math.Max(1, _settings.MaxFailedAttempts))
                {
                    row.ConsumedAtUtc = DateTime.UtcNow;

                    await _context.SaveChangesAsync(cancellationToken);

                    throw new InvalidOperationException("Too many invalid attempts. Please request a new code.");
                }

                await _context.SaveChangesAsync(cancellationToken);

                throw new InvalidOperationException("The verification code is incorrect.");
            }

            row.VerifiedAtUtc = DateTime.UtcNow;
            row.FailedAttempts = 0;
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task EnsureForgotPasswordVerifiedAsync(string email,string sessionId,CancellationToken cancellationToken = default)
        {
            var row = await ResolveForgotPasswordRowAsync(email, sessionId, cancellationToken) ?? throw new InvalidOperationException("Reset session is invalid. Please verify your email code again.");

            if (row.IsExpired || row.IsConsumed)
            {
                throw new InvalidOperationException("Reset session has expired. Please request a new code.");
            }

            if (!row.IsOtpVerified)
            {
                throw new InvalidOperationException("Please verify the email code before setting a new password.");
            }
        }

        public async Task<bool> MatchesAsync(ApplicationUser user,string plainPassword,CancellationToken cancellationToken = default)
        {
            var entered = (plainPassword ?? string.Empty).Trim();

            if (entered.Length == 0)
            {
                return false;
            }

            var row = await GetActiveRowAsync(user.Id, TemporaryCredential.PurposeAdminCreate, cancellationToken);

            if (row == null || row.IsExpired || row.IsConsumed)
            {
                return false;
            }

            return _otpService.VerifyOtp(entered, row.CredentialHash);
        }

        public async Task VerifyActiveAsync(ApplicationUser user, CancellationToken cancellationToken = default)
        {
            var row = await GetActiveRowAsync(user.Id, TemporaryCredential.PurposeAdminCreate, cancellationToken) ?? throw new InvalidOperationException("No active temporary password was found. Request a new one.");

            if (row.IsExpired)
            {
                row.ConsumedAtUtc = DateTime.UtcNow;

                await _context.SaveChangesAsync(cancellationToken);

                throw new InvalidOperationException("Your temporary password has expired. Please request a new one.");
            }

            if (row.IsConsumed)
            {
                throw new InvalidOperationException("This temporary password has already been used. Please request a new one.");
            }
        }

        public async Task VerifyCredentialAsync(ApplicationUser user,string plainPassword,CancellationToken cancellationToken = default)
        {
            await VerifyActiveAsync(user, cancellationToken);
            if (!await MatchesAsync(user, plainPassword, cancellationToken))
            {
                throw new InvalidOperationException("The temporary password is incorrect.");
            }
        }

        public async Task ConsumeAsync(ApplicationUser user, CancellationToken cancellationToken = default)
        {
            var userId = user.Id;
            var rows = await _context.TemporaryCredentials
                .Where(c => c.UserId == userId && c.ConsumedAtUtc == null)
                .ToListAsync(cancellationToken);

            var now = DateTime.UtcNow;
            foreach (var row in rows)
            {
                row.ConsumedAtUtc = now;
            }

            if (rows.Count > 0)
            {
                await _context.SaveChangesAsync(cancellationToken);
            }

            DetachUser(userId);
            var freshUser = await _userManager.FindByIdAsync(userId);
            if (freshUser != null)
            {
                await SetMustChangePasswordFlagAsync(freshUser, required: false);
            }
        }

        public async Task ExpireAsync(ApplicationUser user, CancellationToken cancellationToken = default)
        {
            var rows = await _context.TemporaryCredentials
                .Where(c => c.UserId == user.Id && c.ConsumedAtUtc == null)
                .ToListAsync(cancellationToken);

            if (rows.Count == 0)
            {
                return;
            }

            var now = DateTime.UtcNow;
            foreach (var row in rows)
            {
                row.ConsumedAtUtc = now;
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        private async Task ExpireForgotPasswordForEmailAsync(string email, CancellationToken cancellationToken)
        {
            var normalized = email.Trim().ToUpperInvariant();
            if (normalized.Length == 0)
            {
                return;
            }

            var rows = await _context.TemporaryCredentials
                .Where(c =>
                    c.NormalizedEmail == normalized
                    && c.Purpose == TemporaryCredential.PurposeForgotPassword
                    && c.ConsumedAtUtc == null)
                .ToListAsync(cancellationToken);

            if (rows.Count == 0)
            {
                return;
            }

            var now = DateTime.UtcNow;
            foreach (var row in rows)
            {
                row.ConsumedAtUtc = now;
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        private async Task<TemporaryCredential?> ResolveForgotPasswordRowAsync(string email,string? sessionId,CancellationToken cancellationToken)
        {
            var normalized = (email ?? string.Empty).Trim().ToUpperInvariant();

            if (!string.IsNullOrWhiteSpace(sessionId))
            {
                var bySession = await _context.TemporaryCredentials
                    .FirstOrDefaultAsync(c =>
                        c.Id == sessionId.Trim()
                        && c.Purpose == TemporaryCredential.PurposeForgotPassword,
                        cancellationToken);

                if (bySession != null
                    && string.Equals(bySession.NormalizedEmail, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    return bySession;
                }
            }

            return await _context.TemporaryCredentials
                .Where(c =>
                    c.NormalizedEmail == normalized
                    && c.Purpose == TemporaryCredential.PurposeForgotPassword
                    && c.ConsumedAtUtc == null)
                .OrderByDescending(c => c.CreatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);
        }

        private async Task<TemporaryCredential?> GetActiveRowAsync(string userId,string purpose,CancellationToken cancellationToken)
        {
            return await _context.TemporaryCredentials
                .Where(c => c.UserId == userId && c.Purpose == purpose && c.ConsumedAtUtc == null)
                .OrderByDescending(c => c.CreatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);
        }

        private async Task<bool> TrySetIdentityPasswordAsync(string userId, string plainPassword)
        {
            var fresh = await _userManager.FindByIdAsync(userId);
            if (fresh == null)
            {
                return false;
            }

            var validators = _userManager.PasswordValidators.ToList();
            _userManager.PasswordValidators.Clear();
            try
            {
                // Atomic reset so a failed AddPassword cannot wipe an existing hash.
                var token = await _userManager.GeneratePasswordResetTokenAsync(fresh);
                var reset = await _userManager.ResetPasswordAsync(fresh, token, plainPassword);
                return reset.Succeeded;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Identity temporary password update failed for {UserId}.", userId);
                return false;
            }
            finally
            {
                foreach (var validator in validators)
                {
                    _userManager.PasswordValidators.Add(validator);
                }
                DetachUser(userId);
            }
        }

        private void DetachUser(string userId)
        {
            var tracked = _context.ChangeTracker.Entries<ApplicationUser>()
                .Where(e => e.Entity.Id == userId)
                .ToList();

            foreach (var entry in tracked)
            {
                entry.State = EntityState.Detached;
            }
        }

        private async Task UpdatePasswordViaStoredProcedureAsync(string userId, string passwordHash, string modifiedBy)
        {
            var connection = _context.Database.GetDbConnection();
            var shouldClose = connection.State != ConnectionState.Open;

            try
            {
                if (shouldClose)
                {
                    await connection.OpenAsync();
                }

                await using var command = connection.CreateCommand();
                command.CommandText = "dbo.SP_USERS_INSERT_RECORDS";
                command.CommandType = CommandType.StoredProcedure;

                AddParam(command, "@Action", "UPDATE_PASSWORD");
                AddParam(command, "@UserId", userId);
                AddParam(command, "@PasswordHash", passwordHash);
                AddParam(command, "@CreatedBy", modifiedBy);

                var outUserId = AddOutputParam(command, "@OutUserId", 450);
                var outUserName = AddOutputParam(command, "@OutUserName", 256);

                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync()) { }
                await reader.CloseAsync();

                _ = outUserId.Value;
                _ = outUserName.Value;
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "SP_USERS_INSERT_RECORDS UPDATE_PASSWORD failed for {UserId}.", userId);
                throw new InvalidOperationException("Unable to update the password. Please try again.", ex);
            }
            finally
            {
                if (shouldClose && connection.State == ConnectionState.Open)
                {
                    await connection.CloseAsync();
                }
            }
        }

        private async Task SetMustChangePasswordFlagAsync(ApplicationUser user, bool required)
        {
            var existing = (await _userManager.GetClaimsAsync(user))
                .Where(c => c.Type == PasswordResetService.MustChangePasswordClaim)
                .ToList();

            foreach (var claim in existing)
            {
                await _userManager.RemoveClaimAsync(user, claim);
            }

            if (required)
            {
                await _userManager.AddClaimAsync(
                    user,
                    new Claim(PasswordResetService.MustChangePasswordClaim, "true"));
            }
        }

        private static void AddParam(System.Data.Common.DbCommand command, string name, object? value)
        {
            var p = command.CreateParameter();
            p.ParameterName = name;
            p.Value = value ?? DBNull.Value;
            command.Parameters.Add(p);
        }

        private static System.Data.Common.DbParameter AddOutputParam(
            System.Data.Common.DbCommand command,
            string name,
            int size)
        {
            var p = command.CreateParameter();
            p.ParameterName = name;
            p.DbType = DbType.String;
            p.Size = size;
            p.Direction = ParameterDirection.Output;
            command.Parameters.Add(p);
            return p;
        }
    }
}
