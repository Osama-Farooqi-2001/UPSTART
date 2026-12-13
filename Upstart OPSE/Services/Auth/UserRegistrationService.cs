using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Helpers;
using Upstart.Models.Auth;
using Upstart.Services.Email;
using Upstart.Services.Platform;

namespace Upstart.Services.Auth
{
    /// <summary>
    /// User create paths (self-signup + admin) persist via dbo.SP_USERS_INSERT_RECORDS.
    /// </summary>
    public class UserRegistrationService : IUserRegistrationService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AppDbContext _context;
        private readonly IEmailService _emailService;
        private readonly IPasswordHasher<ApplicationUser> _passwordHasher;
        private readonly ITemporaryCredentialService _temporaryCredentials;
        private readonly IRoleMasterSyncService _roleMasterSync;
        private readonly ILogger<UserRegistrationService> _logger;

        public UserRegistrationService(UserManager<ApplicationUser> userManager,AppDbContext context,IEmailService emailService,IPasswordHasher<ApplicationUser> passwordHasher,ITemporaryCredentialService temporaryCredentials,IRoleMasterSyncService roleMasterSync,ILogger<UserRegistrationService> logger)
        {
            _userManager = userManager;
            _context = context;
            _emailService = emailService;
            _passwordHasher = passwordHasher;
            _temporaryCredentials = temporaryCredentials;
            _roleMasterSync = roleMasterSync;
            _logger = logger;
        }

        public async Task<RegisterResult> RegisterAsync(RegisterModel model, bool sendWelcomeEmail = true)
        {
            EmailValidator.EnsureValid(model.Email);
            PasswordPolicy.EnsureValid(model.Password);
            var email = model.Email.Trim();
            model.Email = email;
            var role = RoleNormalizer.Normalize(model.Role);

            _logger.LogInformation("RegisterAsync starting for {Email}, rawRole={RawRole}, normalizedRole={Role}.",email, model.Role, role);

            if (!RoleNormalizer.IsValidRole(role))
            {
                throw new InvalidOperationException("Invalid role selected.");
            }

            if (string.Equals(role, AppRoles.Admin, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Invalid role selected.");
            }

            if (await _userManager.FindByEmailAsync(email) != null)
            {
                throw new InvalidOperationException("Email is already registered.");
            }

            var roleId = await ResolveRoleIdAsync(role) ?? throw new InvalidOperationException($"Role \"{role}\" was not found in SETUP_ROLES_MASTER. Seed roles first.");

            // Marketing / Courier never collect CNIC — persist shared placeholder.
            if (string.Equals(role, AppRoles.Marketing, StringComparison.OrdinalIgnoreCase)
                || string.Equals(role, AppRoles.Courier, StringComparison.OrdinalIgnoreCase))
            {
                model.CNIC = ProfileRequirementsService.PlaceholderCnic;
            }

            var plainPassword = model.Password;
            var passwordHash = _passwordHasher.HashPassword(new ApplicationUser(), plainPassword);

            _logger.LogInformation("Calling SP_USERS_INSERT_RECORDS for {Email} with RoleId={RoleId}.",email, roleId);

            var created = await InsertSignupViaStoredProcedureAsync(model, roleId, role, passwordHash, isSelfSignup: true, createdBy: null);

            _logger.LogInformation("SP_USERS_INSERT_RECORDS succeeded. UserId={UserId}, UserName={UserName}.",created.UserId, created.UserName);

            await EnsureProfileAsync(created.UserId, role);
            await _roleMasterSync.SyncUserAsync(created.UserId);

            if (!sendWelcomeEmail)
            {
                await SetEmailConfirmedAsync(created.UserId, confirmed: false);
            }

            var emailSent = false;
            if (sendWelcomeEmail)
            {
                emailSent = await SendCredentialsWelcomeEmailAsync(email,model.FirstName.Trim(),role,created.UserName,plainPassword,createdByAdmin: false);
            }

            return new RegisterResult
            {
                UserId = created.UserId,
                EmailSent = emailSent,
                Username = created.UserName,
                Email = email,
                PopupMessage = sendWelcomeEmail
                    ? $"Welcome aboard, {model.FirstName.Trim()}! Your username is {created.UserName}. "
                      + "We also emailed your username and password. Sign in and complete your profile to get started."
                    : $"Account created for {email}. Verify the OTP sent to your email to activate sign-in."
            };
        }

        public async Task<RegisterResult> CreateByAdminAsync(AdminCreateUserRequest request, string? createdBy)
        {
            EmailValidator.EnsureValid(request.Email);
            var email = request.Email.Trim();
            request.Email = email;
            var role = RoleNormalizer.Normalize(request.Role);

            _logger.LogInformation(
                "CreateByAdminAsync starting for {Email}, role={Role}, createdBy={CreatedBy}.",
                email, role, createdBy ?? "admin");

            if (!RoleNormalizer.IsValidRole(role))
            {
                throw new InvalidOperationException("Invalid role selected.");
            }

            if (await _userManager.FindByEmailAsync(email) != null)
            {
                throw new InvalidOperationException("Email is already registered.");
            }

            var roleId = await ResolveRoleIdAsync(role) ?? throw new InvalidOperationException($"Role \"{role}\" was not found in SETUP_ROLES_MASTER. Seed roles first.");

            // Always generate a secure one-time temp password on the server (never trust React).
            var placeholderHash = _passwordHasher.HashPassword(new ApplicationUser(), Guid.NewGuid().ToString("N"));

            var model = new RegisterModel
            {
                FirstName = request.FirstName.Trim(),
                MiddleName = request.MiddleName,
                LastName = request.LastName.Trim(),
                Email = email,
                // Username is always generated by SP (firstname.lastname[+n]).
                Username = null,
                Password = placeholderHash,
                Role = role,
                CNIC = string.Equals(role, AppRoles.Marketing, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(role, AppRoles.Courier, StringComparison.OrdinalIgnoreCase)
                        ? ProfileRequirementsService.PlaceholderCnic
                        : request.CNIC,
                Address = request.Address,
                DateOfBirth = request.DateOfBirth
            };

            var created = await InsertSignupViaStoredProcedureAsync(
                model,
                roleId,
                role,
                placeholderHash,
                isSelfSignup: false,
                createdBy: string.IsNullOrWhiteSpace(createdBy) ? "ADMIN" : createdBy.Trim());

            _logger.LogInformation("Admin-created user. UserId={UserId}, UserName={UserName}, Email={Email}.",created.UserId, created.UserName, email);

            await EnsureProfileAsync(created.UserId, role);
            await _roleMasterSync.SyncUserAsync(created.UserId);

            await SetEmailConfirmedAsync(created.UserId, confirmed: true);

            var user = await _userManager.FindByIdAsync(created.UserId) ?? throw new InvalidOperationException("Unable to finalize the new account.");

            // Issue temp credential (SP password update + claim + expiry row). Plaintext for email only.
            var tempPassword = await _temporaryCredentials.IssueAsync(user,TemporaryCredential.PurposeAdminCreate,ipAddress: null);

            var welcomeSent = false;

            var credentialsSent = false;

            try
            {
                welcomeSent = await _emailService.SendWelcomeEmailAsync(email, model.FirstName, role);

                credentialsSent = await _emailService.SendAccountCredentialsEmailAsync(email,model.FirstName,role,created.UserName,tempPassword);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Admin-create emails failed for {Email}.", email);
            }

            var emailSent = welcomeSent && credentialsSent;

            var message = emailSent
                ? $"Account created for {email}. Welcome and credential emails were sent (username {created.UserName})."
                : welcomeSent || credentialsSent
                    ? $"Account created for {email} (username {created.UserName}). One or more emails could not be delivered — check SMTP."
                    : $"Account created for {email} (username {created.UserName}), but the emails could not be sent.";

            return new RegisterResult
            {
                UserId = created.UserId,
                EmailSent = emailSent,
                Username = created.UserName,
                Email = email,
                PopupMessage = message
            };
        }

        public async Task ConfirmEmailAsync(string userId) => await SetEmailConfirmedAsync(userId, confirmed: true);

        public Task<bool> SendWelcomeCredentialsAsync( string email,string firstName,string role,string platformUserName,string plainPassword, bool createdByAdmin) => SendCredentialsWelcomeEmailAsync(email, firstName, role, platformUserName, plainPassword, createdByAdmin);

        private async Task SetEmailConfirmedAsync(string userId, bool confirmed)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return;
            }

            if (user.EmailConfirmed == confirmed)
            {
                return;
            }

            user.EmailConfirmed = confirmed;
            await _userManager.UpdateAsync(user);
        }

        private async Task<(string UserId, string UserName)> InsertSignupViaStoredProcedureAsync(RegisterModel model,string roleId,string roleName,string passwordHash,bool isSelfSignup,string? createdBy)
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

                AddParam(command, "@Action", "INSERT");
                AddParam(command, "@UserId", DBNull.Value);
                AddParam(command, "@FirstName", model.FirstName.Trim());
                AddParam(command, "@MiddleName", NullIfBlank(model.MiddleName));
                AddParam(command, "@LastName", model.LastName.Trim());
                AddParam(command, "@Email", model.Email.Trim());
                AddParam(command, "@PhoneNumber", DBNull.Value);
                AddParam(command, "@RoleId", roleId);
                AddParam(command, "@RoleName", roleName);
                AddParam(command, "@IsSelfSignup", isSelfSignup);
                AddParam(command, "@CreatedBy", NullIfBlank(createdBy));
                var outUserId = AddOutputParam(command, "@OutUserId", 450);
                var outUserName = AddOutputParam(command, "@OutUserName", 256);
                AddParam(command, "@PasswordHash", passwordHash);
                AddParam(command, "@CNIC", NullIfBlank(model.CNIC));
                AddParam(command, "@Address", NullIfBlank(model.Address));
                AddParam(command, "@Address2", NullIfBlank(model.Address2));
                AddParam(command,"@DateOfBirth",model.DateOfBirth ?? DateTime.UtcNow.AddYears(-18).Date);

                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync()) { }
                await reader.CloseAsync();

                var userId = outUserId.Value?.ToString();
                var userName = outUserName.Value?.ToString();

                if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(userName))
                {
                    throw new InvalidOperationException("Signup stored procedure did not return a user id/username. Check SP_USERS_INSERT_RECORDS.");
                }

                return (userId, userName);
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "SP_USERS_INSERT_RECORDS failed for {Email}.", model.Email);

                var message = ex.Message.Split('\n')[0].Trim();
                if (message.Contains("Email already exists", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Email is already registered.", ex);
                }
                if (message.Contains("User ID already exists", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Unable to create the account. Please try again.", ex);
                }
                if (message.Contains("Role ID was not found", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Selected role is not set up in the database.", ex);
                }

                throw new InvalidOperationException(string.IsNullOrWhiteSpace(message)? "Unable to create the account. Please review your details.": message, ex);
            }
            finally
            {
                if (shouldClose && connection.State == ConnectionState.Open)
                {
                    await connection.CloseAsync();
                }
            }
        }

        private async Task<string?> ResolveRoleIdAsync(string roleName)
        {
            var normalized = RoleNormalizer.Normalize(roleName);

            var normalizedUpper = RoleNormalizer.ToNormalizedName(roleName);

            if (normalized.Length == 0 || normalizedUpper.Length == 0)
            {
                return null;
            }

            var roles = await _context.Roles.AsNoTracking().ToListAsync();
            var match = roles.FirstOrDefault(r =>
                (!string.IsNullOrWhiteSpace(r.NormalizedName)
                    && string.Equals(r.NormalizedName, normalizedUpper, StringComparison.OrdinalIgnoreCase))
                || (!string.IsNullOrWhiteSpace(r.Name)
                    && string.Equals(RoleNormalizer.Normalize(r.Name), normalized, StringComparison.OrdinalIgnoreCase)));

            return match?.Id;
        }

        private async Task EnsureProfileAsync(string userId, string role)
        {
            var isAdmin = string.Equals(
                RoleNormalizer.Normalize(role),
                AppRoles.Admin,
                StringComparison.OrdinalIgnoreCase);

            var profile = await _context.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId);

            if (profile == null)
            {
                _context.UserProfiles.Add(new UserProfile
                {
                    UserId = userId,
                    VerificationStatus = VerificationStatus.Pending,
                    IsProfileComplete = isAdmin,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
            }
            else if (isAdmin && !profile.IsProfileComplete)
            {
                profile.IsProfileComplete = true;
                profile.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
        }

        private async Task<bool> SendCredentialsWelcomeEmailAsync(
            string email,
            string firstName,
            string role,
            string platformUserName,
            string plainPassword,
            bool createdByAdmin)
        {
            try
            {
                // Self-signup: keep combined welcome+credentials for continuity.
                var ok = await _emailService.SendAccountWelcomeCredentialsEmailAsync(email,firstName,role,platformUserName,plainPassword,createdByAdmin);

                if (!ok)
                {
                    _logger.LogWarning("Welcome credentials email failed for {Email}. Username={UserName}.",email, platformUserName);
                }

                return ok;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,"Welcome credentials email could not be sent to {Email}. Username={UserName}.",email, platformUserName);
                return false;
            }
        }

        private static object NullIfBlank(string? value) =>
            string.IsNullOrWhiteSpace(value) ? DBNull.Value : value.Trim();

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
            p.DbType = DbType.String;
            p.Size = size;
            p.Direction = ParameterDirection.Output;
            command.Parameters.Add(p);
            return p;
        }
    }
}
