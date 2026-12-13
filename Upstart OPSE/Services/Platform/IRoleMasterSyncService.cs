namespace Upstart.Services.Platform
{
    public interface IRoleMasterSyncService
    {
        /// <summary>
        /// Upserts Mentor/Vendor/Marketing/Courier into the matching SETUP_*_MASTER from
        /// personal + profile data. Entrepreneur/Admin are not written to role masters.
        /// Removes the user from any other role-master table (role-change safety).
        /// </summary>
        Task SyncUserAsync(string userId, CancellationToken ct = default);

        /// <summary>
        /// Syncs every platform Mentor/Vendor/Marketing/Courier user, then deletes orphan
        /// master rows that do not belong to a matching live platform role.
        /// </summary>
        Task<RoleMasterSyncResult> SyncAllAsync(CancellationToken ct = default);
    }

    public sealed class RoleMasterSyncResult
    {
        public int Synced { get; set; }
        public int OrphansRemoved { get; set; }
    }
}
