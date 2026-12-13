using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Upstart.Constants;
using Upstart.Helpers;
using Upstart.Models.Auth;

namespace Upstart.Services.Auth
{
    public class RoleService : IRoleService
    {
        private static readonly TimeSpan SuperAdminCacheWindow = TimeSpan.FromMinutes(5);

        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SuperAdminSettings _superAdminSettings;
        private readonly IMemoryCache _cache;
        private readonly ILogger<RoleService> _logger;

        public RoleService(AppDbContext context,UserManager<ApplicationUser> userManager,IOptions<SuperAdminSettings> superAdminSettings,IMemoryCache cache,ILogger<RoleService> logger)
        {
            _context = context;
            _userManager = userManager;
            _superAdminSettings = superAdminSettings.Value;
            _cache = cache;
            _logger = logger;
        }

        public async Task<string> GetUserRoleAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return string.Empty;
            }

            var platformRole = await _context.SetupPlatformMaster
                .AsNoTracking()
                .Where(p => p.UserId == userId)
                .Select(p => p.RoleName)
                .FirstOrDefaultAsync();

            if (!string.IsNullOrWhiteSpace(platformRole))
            {
                return RoleNormalizer.Normalize(platformRole);
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return string.Empty;
            }

            var identityRole = (await _userManager.GetRolesAsync(user)).FirstOrDefault();

            return string.IsNullOrWhiteSpace(identityRole) ? string.Empty : RoleNormalizer.Normalize(identityRole);
        }

        public bool IsConfiguredSuperAdmin(string? userNameOrEmailOrId)
        {
            if (string.IsNullOrWhiteSpace(userNameOrEmailOrId))
            {
                return false;
            }

            var candidate = userNameOrEmailOrId.Trim();

            var configured = _superAdminSettings.UserNames ?? Array.Empty<string>();

            return configured.Any(name => !string.IsNullOrWhiteSpace(name) && string.Equals(name.Trim(), candidate, StringComparison.OrdinalIgnoreCase));
        }

        public async Task<bool> IsSuperAdminAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return false;
            }

            var cacheKey = $"super-admin:{userId}";

            if (_cache.TryGetValue(cacheKey, out bool cached))
            {
                return cached;
            }

            var isSuperAdmin = IsConfiguredSuperAdmin(userId);

            if (!isSuperAdmin)
            {
                var user = await _userManager.FindByIdAsync(userId);

                if (user != null)
                {
                    isSuperAdmin = IsConfiguredSuperAdmin(user.UserName) || IsConfiguredSuperAdmin(user.Email);
                }
            }

            if (!isSuperAdmin)
            {
                isSuperAdmin = await ReadSuperAdminColumnAsync(userId);
            }

            _cache.Set(cacheKey, isSuperAdmin, SuperAdminCacheWindow);

            return isSuperAdmin;
        }

        public string GetDashboardRoute(string role) => RoleNormalizer.Normalize(role) switch
        {
            AppRoles.Admin => "/dashboard/admin",
            AppRoles.Entrepreneur => "/dashboard/entrepreneur",
            AppRoles.Mentor => "/dashboard/mentor",
            AppRoles.Vendor => "/dashboard/vendor",
            AppRoles.Marketing => "/dashboard/marketing",
            AppRoles.Courier => "/dashboard/courior",
            _ => "/dashboard"
        };

        /// <summary>
        /// ApplicationUser.IsSuperAdmin is EF-ignored, so the optional ISSUPERADMIN column is read directly.
        /// Missing column or unreachable database simply means "not a super admin".
        /// </summary>
        private async Task<bool> ReadSuperAdminColumnAsync(string userId)
        {
            try
            {
                var connection = _context.Database.GetDbConnection();
                var shouldClose = connection.State != System.Data.ConnectionState.Open;
                if (shouldClose)
                {
                    await connection.OpenAsync();
                }

                try
                {
                    await using var command = connection.CreateCommand();
                    command.CommandText ="SELECT CAST(ISSUPERADMIN AS bit) FROM SETUP_USERS_PERSONAL_MASTER WHERE Id = @id";
                    var parameter = command.CreateParameter();
                    parameter.ParameterName = "@id";
                    parameter.Value = userId;
                    command.Parameters.Add(parameter);

                    var result = await command.ExecuteScalarAsync();
                    if (result is null or DBNull)
                    {
                        return false;
                    }
                    if (result is bool flag)
                    {
                        return flag;
                    }
                    return Convert.ToBoolean(result);
                }
                finally
                {
                    if (shouldClose)
                    {
                        await connection.CloseAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "ISSUPERADMIN column unavailable; relying on SuperAdmin:UserNames configuration.");
                return false;
            }
        }
    }
}
