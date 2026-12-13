namespace Upstart.Services.Auth
{
    public class SuperAdminGuardService : ISuperAdminGuardService
    {
        private readonly IRoleService _roleService;

        public SuperAdminGuardService(IRoleService roleService) => _roleService = roleService;

        public async Task EnsureCanAccessUserAsync(string actorUserId, string targetUserId)
        {
            if (string.IsNullOrWhiteSpace(targetUserId))
            {
                return;
            }

            if (string.Equals(actorUserId, targetUserId, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (!await IsSuperAdminUserAsync(targetUserId))
            {
                return;
            }

            if (await _roleService.IsSuperAdminAsync(actorUserId))
            {
                return;
            }

            // The platform owner stays invisible to everyone else.
            throw new InvalidOperationException("Profile not found.");
        }

        public Task<bool> IsSuperAdminUserAsync(string userId) => _roleService.IsSuperAdminAsync(userId);
    }
}
