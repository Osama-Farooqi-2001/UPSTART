using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public interface IBookmarkService
    {
        Task<List<BookmarkItemDto>> GetBookmarksAsync(string userId, string? role);

        Task<int> GetBookmarkCountAsync(string userId);

        Task<bool> IsBookmarkedAsync(string userId, string providerUserId);

        /// <summary>Returns true when the provider is bookmarked after the toggle.</summary>
        Task<bool> ToggleBookmarkAsync(string userId, string bookmarkedUserId);
    }
}
