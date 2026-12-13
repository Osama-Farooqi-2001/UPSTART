namespace Upstart.Services.Auth
{
    public interface ISuperAdminGuardService
    {
        /// <summary>Throws <see cref="InvalidOperationException"/> when the actor may not see the target user.</summary>
        Task EnsureCanAccessUserAsync(string actorUserId, string targetUserId);

        Task<bool> IsSuperAdminUserAsync(string userId);
    }
}
