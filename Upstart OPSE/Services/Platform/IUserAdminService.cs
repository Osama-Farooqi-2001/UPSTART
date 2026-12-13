using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public interface IUserAdminService
    {
        /// <summary>Full admin view of every user. Super admin records are never returned.</summary>
        Task<List<object>> GetAllUsersAsync();

        /// <summary>Manage Users grid: role filter, search, pagination. Super Admin never returned.</summary>
        Task<(int TotalCount, List<object> Items)> GetManageUsersAsync(ManageUsersQuery query);

        /// <summary>Excel export for the same filter/search/visibility rules as the Manage Users grid.</summary>
        Task<byte[]> ExportManageUsersExcelAsync(ManageUsersQuery query);

        /// <summary>Activate or deactivate a user. Super Admin cannot be targeted.</summary>
        Task<object> SetUserActiveAsync(string actorUserId, string targetUserId, bool isActive);

        /// <summary>Reduced, non-sensitive user list for non-admin roles.</summary>
        Task<List<object>> GetBrowseUsersAsync();

        Task<object?> GetBrowseUserByIdAsync(string userId);
    }
}
