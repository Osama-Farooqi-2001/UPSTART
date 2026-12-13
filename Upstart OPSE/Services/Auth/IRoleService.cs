namespace Upstart.Services.Auth
{
    public interface IRoleService
    {
        /// <summary>Canonical role name from SETUP_PLATFORM_MASTER, falling back to Identity role membership.</summary>
        Task<string> GetUserRoleAsync(string userId);

        Task<bool> IsSuperAdminAsync(string userId);

        /// <summary>Matches a user name / email / id against the configured SuperAdmin:UserNames list.</summary>
        bool IsConfiguredSuperAdmin(string? userNameOrEmailOrId);

        string GetDashboardRoute(string role);
    }
}
