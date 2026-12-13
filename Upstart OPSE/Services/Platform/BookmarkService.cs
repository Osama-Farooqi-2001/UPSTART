using Microsoft.EntityFrameworkCore;
using Upstart.Entities;
using Upstart.Helpers;
using Upstart.Models;
using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public class BookmarkService : IBookmarkService
    {
        private readonly AppDbContext _context;

        public BookmarkService(AppDbContext context) => _context = context;

        public async Task<List<BookmarkItemDto>> GetBookmarksAsync(string userId, string? role)
        {
            var normalizedRole = string.IsNullOrWhiteSpace(role) ? null : RoleNormalizer.Normalize(role);

            var rows = await (
                from b in _context.UserBookmarks.AsNoTracking()
                where b.UserId == userId
                join u in _context.Users.AsNoTracking() on b.BookmarkedUserId equals u.Id
                join p in _context.SetupPlatformMaster.AsNoTracking() on b.BookmarkedUserId equals p.UserId into platforms
                from p in platforms.DefaultIfEmpty()
                join prof in _context.UserProfiles.AsNoTracking() on b.BookmarkedUserId equals prof.UserId into profiles
                from prof in profiles.DefaultIfEmpty()
                select new { Bookmark = b, User = u, Platform = p, Profile = prof })
                .ToListAsync();

            var providerIds = rows.Select(r => r.User.Id).ToList();
            var minPrices = await _context.ServiceOfferings
                .AsNoTracking()
                .Where(o => o.IsActive && providerIds.Contains(o.UserId))
                .GroupBy(o => o.UserId)
                .Select(g => new { UserId = g.Key, MinPrice = g.Min(o => o.BasePrice) })
                .ToListAsync();

            var priceLookup = minPrices.ToDictionary(x => x.UserId, x => x.MinPrice);

            return rows
                .Select(r => new
                {
                    Row = r,
                    Role = RoleNormalizer.Normalize(r.Platform?.RoleName ?? string.Empty)
                })
                .Where(x => normalizedRole == null || x.Role == normalizedRole)
                .OrderByDescending(x => x.Row.Bookmark.CreatedAt)
                .Select(x => new BookmarkItemDto
                {
                    BookmarkId = x.Row.Bookmark.Id,
                    UserId = x.Row.User.Id,
                    UserName = x.Row.User.UserName,
                    DisplayName = FullName(x.Row.User),
                    Role = x.Role,
                    Category = x.Row.Profile?.Category ?? string.Empty,
                    Domain = x.Row.Profile?.Domain,
                    AverageRating = x.Row.Profile?.AverageRating ?? 0m,
                    MinPrice = priceLookup.TryGetValue(x.Row.User.Id, out var min)
                        ? min
                        : x.Row.Profile?.HourlyRate ?? 0m,
                    ProfileImageUrl = x.Row.Profile?.ProfileImageUrl,
                    Tagline = x.Row.Profile?.Bio,
                    BookmarkedAt = x.Row.Bookmark.CreatedAt
                })
                .ToList();
        }

        public Task<int> GetBookmarkCountAsync(string userId) => _context.UserBookmarks.CountAsync(b => b.UserId == userId);

        public Task<bool> IsBookmarkedAsync(string userId, string providerUserId) => _context.UserBookmarks.AnyAsync(b => b.UserId == userId && b.BookmarkedUserId == providerUserId);

        public async Task<bool> ToggleBookmarkAsync(string userId, string bookmarkedUserId)
        {
            var targetId = (bookmarkedUserId ?? string.Empty).Trim();

            if (targetId.Length == 0)
            {
                throw new InvalidOperationException("A provider id is required.");
            }

            if (string.Equals(targetId, userId, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("You cannot bookmark your own profile.");
            }

            var exists = await _context.Users.AnyAsync(u => u.Id == targetId);
            if (!exists)
            {
                throw new InvalidOperationException("Provider not found.");
            }

            var bookmark = await _context.UserBookmarks
                .FirstOrDefaultAsync(b => b.UserId == userId && b.BookmarkedUserId == targetId);

            if (bookmark != null)
            {
                _context.UserBookmarks.Remove(bookmark);
                await _context.SaveChangesAsync();
                return false;
            }

            _context.UserBookmarks.Add(new UserBookmark
            {
                UserId = userId,
                BookmarkedUserId = targetId,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return true;
        }

        private static string FullName(ApplicationUser user)
        {
            var name = string.Join(' ', new[] { user.FirstName, user.LastName }.Where(part => !string.IsNullOrWhiteSpace(part)));

            return name.Length == 0 ? user.UserName ?? user.Email ?? string.Empty : name;
        }
    }
}
