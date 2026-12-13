namespace Upstart.Services.Platform
{
    public interface IDashboardService
    {
        /// <summary>Returns the role specific *DashboardStatsDto for the supplied user.</summary>
        Task<object> GetRoleDashboardStatsAsync(string userId, string role);
    }
}
