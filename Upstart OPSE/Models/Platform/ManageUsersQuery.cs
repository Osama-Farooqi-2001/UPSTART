namespace Upstart.Models.Platform
{
    /// <summary>Query options for the Manage Users grid and Excel export.</summary>
    public class ManageUsersQuery
    {
        /// <summary>Role name filter. Empty / "All" / "All Roles" means no role filter.</summary>
        public string? Role { get; set; }

        /// <summary>Partial match against username, name parts, email, or role.</summary>
        public string? Search { get; set; }

        /// <summary>
        /// Effective verification filter: Verified | Rejected | Unverified | All (or empty).
        /// </summary>
        public string? VerificationStatus { get; set; }

        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 50;
    }
}
