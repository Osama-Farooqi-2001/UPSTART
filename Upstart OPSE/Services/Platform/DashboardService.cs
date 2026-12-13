using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Helpers;
using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public class DashboardService : IDashboardService
    {
        private readonly AppDbContext _context;

        public DashboardService(AppDbContext context) => _context = context;

        public async Task<object> GetRoleDashboardStatsAsync(string userId, string role)
        {
            var normalized = RoleNormalizer.Normalize(role);

            if (normalized == AppRoles.Admin)
            {
                return await BuildAdminStatsAsync(userId);
            }

            if (normalized == AppRoles.Mentor)
            {
                return await BuildMentorStatsAsync(userId);
            }

            if (normalized == AppRoles.Entrepreneur)
            {
                return await BuildEntrepreneurStatsAsync(userId);
            }

            if (normalized == AppRoles.Marketing)
            {
                return await BuildMarketingStatsAsync(userId);
            }

            return await BuildProviderStatsAsync(userId);
        }

        private async Task<AdminDashboardStatsDto> BuildAdminStatsAsync(string userId)
        {
            var totalUsers = await _context.Users.CountAsync();
            var activeUsers = await _context.Users.CountAsync(u => u.IsActive);

            var verificationRows = await (
                from u in _context.Users.AsNoTracking()
                join p in _context.SetupPlatformMaster.AsNoTracking() on u.Id equals p.UserId into platforms
                from p in platforms.DefaultIfEmpty()
                select new
                {
                    u.IsVerified,
                    IsRejected = p != null && p.IsRejected
                }).ToListAsync();

            var verifiedUsers = verificationRows.Count(r => !r.IsRejected && r.IsVerified);

            var rejectedUsers = verificationRows.Count(r => r.IsRejected);

            var unverifiedUsers = verificationRows.Count(r => !r.IsRejected && !r.IsVerified);

            var roleCounts = await _context.SetupPlatformMaster.AsNoTracking()
                .GroupBy(p => p.RoleName)
                .Select(g => new { Role = g.Key, Count = g.Count() })
                .ToListAsync();

            int RoleCount(string role) =>
                roleCounts
                    .Where(r => string.Equals(
                        RoleNormalizer.Normalize(r.Role ?? string.Empty),
                        role,
                        StringComparison.OrdinalIgnoreCase))
                    .Sum(r => r.Count);

            return new AdminDashboardStatsDto
            {
                TotalUsers = totalUsers,
                ActiveUsers = activeUsers,
                InactiveUsers = Math.Max(0, totalUsers - activeUsers),
                PendingVerifications = await _context.UserProfiles
                    .CountAsync(p => p.VerificationStatus == Constants.VerificationStatus.Submitted),
                VerifiedProviders = verifiedUsers,
                VerifiedUsers = verifiedUsers,
                RejectedUsers = rejectedUsers,
                UnverifiedUsers = unverifiedUsers,
                TotalBookings = await _context.MentorBookings.CountAsync(),
                TotalBookmarks = await _context.UserBookmarks.CountAsync(),
                UnreadNotifications = await _context.UserNotifications
                    .CountAsync(n => n.UserId == userId && !n.IsRead),
                TotalNotifications = await _context.PlatformNotifications.CountAsync(),
                TotalEntrepreneurs = RoleCount(AppRoles.Entrepreneur),
                TotalMentors = RoleCount(AppRoles.Mentor),
                TotalVendors = RoleCount(AppRoles.Vendor),
                TotalMarketing = RoleCount(AppRoles.Marketing),
                TotalCouriers = RoleCount(AppRoles.Courier)
            };
        }

        private async Task<MentorDashboardStatsDto> BuildMentorStatsAsync(string userId)
        {
            var profile = await LoadRatingAsync(userId);

            return new MentorDashboardStatsDto
            {
                PendingBookings = await _context.MentorBookings
                    .CountAsync(b => b.MentorUserId == userId && b.Status == "Pending"),
                CompletedSessions = await _context.MentorBookings
                    .CountAsync(b => b.MentorUserId == userId && b.Status == "Completed"),
                MyServices = await _context.ServiceOfferings.CountAsync(o => o.UserId == userId && o.IsActive),
                AverageRating = profile.Rating,
                ReviewCount = profile.Reviews
            };
        }

        private async Task<ProviderDashboardStatsDto> BuildProviderStatsAsync(string userId)
        {
            var profile = await LoadRatingAsync(userId);

            return new ProviderDashboardStatsDto
            {
                ServiceListings = await _context.ServiceOfferings.CountAsync(o => o.UserId == userId && o.IsActive),
                AverageRating = profile.Rating,
                ReviewCount = profile.Reviews,
                BookmarksReceived = await _context.UserBookmarks.CountAsync(b => b.BookmarkedUserId == userId)
            };
        }

        private async Task<MarketingDashboardStatsDto> BuildMarketingStatsAsync(string userId)
        {
            var profile = await LoadRatingAsync(userId);

            return new MarketingDashboardStatsDto
            {
                ServiceListings = await _context.ServiceOfferings.CountAsync(o => o.UserId == userId && o.IsActive),
                AverageRating = profile.Rating,
                ReviewCount = profile.Reviews,
                FavoritesReceived = await _context.UserBookmarks.CountAsync(b => b.BookmarkedUserId == userId)
            };
        }

        private async Task<EntrepreneurDashboardStatsDto> BuildEntrepreneurStatsAsync(string userId) => new()
        {
            MyBookings = await _context.MentorBookings.CountAsync(b => b.EntrepreneurUserId == userId),
            FavoritesCount = await _context.UserBookmarks.CountAsync(b => b.UserId == userId),
            UnreadNotifications = await _context.UserNotifications.CountAsync(n => n.UserId == userId && !n.IsRead),
            AvailableMentors = await (
                from p in _context.SetupPlatformMaster
                where p.RoleName == AppRoles.Mentor
                join u in _context.Users on p.UserId equals u.Id
                where u.IsActive
                select p.UserId).CountAsync(),
            AvailableVendors = await (
                from p in _context.SetupPlatformMaster
                where p.RoleName == AppRoles.Vendor
                join u in _context.Users on p.UserId equals u.Id
                where u.IsActive
                select p.UserId).CountAsync()
        };

        private async Task<(decimal? Rating, int? Reviews)> LoadRatingAsync(string userId)
        {
            var row = await _context.UserProfiles
                .AsNoTracking()
                .Where(p => p.UserId == userId)
                .Select(p => new { p.AverageRating, p.ReviewCount })
                .FirstOrDefaultAsync();

            return (row?.AverageRating, row?.ReviewCount);
        }
    }
}
