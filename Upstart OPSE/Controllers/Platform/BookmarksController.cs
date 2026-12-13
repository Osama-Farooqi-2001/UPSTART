using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/bookmarks")]
    [Authorize]
    public class BookmarksController : ControllerBase
    {
        private readonly IBookmarkService _bookmarkService;

        public BookmarksController(IBookmarkService bookmarkService)
        {
            _bookmarkService = bookmarkService;
        }

        [HttpGet]
        public async Task<IActionResult> GetBookmarks([FromQuery] string? role)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var items = await _bookmarkService.GetBookmarksAsync(userId, role);

            var count = await _bookmarkService.GetBookmarkCountAsync(userId);

            return Ok(new { count, items });
        }

        [HttpGet("count")]
        public async Task<IActionResult> GetCount()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var count = await _bookmarkService.GetBookmarkCountAsync(userId);

            return Ok(new { count });
        }

        [HttpGet("check/{providerUserId}")]
        public async Task<IActionResult> CheckBookmark(string providerUserId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var isBookmarked = await _bookmarkService.IsBookmarkedAsync(userId, providerUserId);

            return Ok(new { isBookmarked });
        }

        [HttpPost("{bookmarkedUserId}")]
        public async Task<IActionResult> ToggleBookmark(string bookmarkedUserId)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                await _bookmarkService.ToggleBookmarkAsync(userId, bookmarkedUserId);

                var count = await _bookmarkService.GetBookmarkCountAsync(userId);

                var isBookmarked = await _bookmarkService.IsBookmarkedAsync(userId, bookmarkedUserId);

                return Ok(new { success = true, favoritesCount = count, isBookmarked });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
