using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Entities.Providers;
using Upstart.Helpers;
using Upstart.Models;

namespace Upstart.Services.Platform
{
    public class RoleMasterSyncService : IRoleMasterSyncService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<RoleMasterSyncService> _logger;

        public RoleMasterSyncService(AppDbContext context, ILogger<RoleMasterSyncService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task SyncUserAsync(string userId, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return;
            }

            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct);
            if (user == null)
            {
                return;
            }

            var platform = await _context.SetupPlatformMaster.AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId, ct);
            var role = RoleNormalizer.Normalize(platform?.RoleName);
            var profile = await _context.UserProfiles.AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId, ct);

            await UpsertForRoleAsync(user, profile, role, ct);
            await RemoveFromOtherMastersAsync(userId, role, ct);
            await _context.SaveChangesAsync(ct);
        }

        public async Task<RoleMasterSyncResult> SyncAllAsync(CancellationToken ct = default)
        {
            var userIds = await _context.SetupPlatformMaster.AsNoTracking()
                .Where(p =>
                    p.RoleName == AppRoles.Mentor
                    || p.RoleName == AppRoles.Vendor
                    || p.RoleName == AppRoles.Marketing
                    || p.RoleName == AppRoles.Courier)
                .Select(p => p.UserId)
                .ToListAsync(ct);

            foreach (var id in userIds)
            {
                await SyncUserAsync(id, ct);
            }

            var orphans = await RemoveOrphanMastersAsync(ct);
            await _context.SaveChangesAsync(ct);

            _logger.LogInformation(
                "Role master sync complete. Synced={Synced}, OrphansRemoved={Orphans}.",
                userIds.Count, orphans);

            return new RoleMasterSyncResult { Synced = userIds.Count, OrphansRemoved = orphans };
        }

        private async Task UpsertForRoleAsync(
            ApplicationUser user,
            UserProfile? profile,
            string? role,
            CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(role)
                || !ServiceProviderRoles.All.Any(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            var displayName = BuildDisplayName(user);
            var category = FirstNonEmpty(profile?.Category, DefaultCategory(role));
            var domain = TrimOrNull(profile?.Domain);
            var about = TrimOrNull(profile?.Bio);
            var tagline = Truncate(about, 500);
            var verification = FirstNonEmpty(profile?.VerificationStatus, VerificationStatus.Pending);
            var (city, country) = ParseCityCountry(user.Address);
            var searchable = user.IsActive && (profile?.IsProfileComplete ?? false);
            var keywords = BuildKeywords(displayName, category, domain, user.UserName);
            var slug = BuildSlug(user.UserName);
            var now = DateTime.UtcNow;
            var actor = FirstNonEmpty(user.UserName, "system") ?? "system";

            if (string.Equals(role, AppRoles.Mentor, StringComparison.OrdinalIgnoreCase))
            {
                var row = await _context.SetupMentorMaster.FirstOrDefaultAsync(m => m.UserId == user.Id, ct);
                if (row == null)
                {
                    row = new SetupMentorMaster { UserId = user.Id, CreatedDate = now, CreatedBy = actor };
                    _context.SetupMentorMaster.Add(row);
                }
                else
                {
                    row.ModifiedDate = now;
                    row.ModifiedBy = actor;
                }

                row.DisplayName = displayName;
                row.Tagline = tagline;
                row.PrimaryCategory = category!;
                row.PrimaryDomain = domain;
                row.VerificationStatus = verification!;
                row.AverageRating = profile?.AverageRating ?? 0;
                row.ReviewCount = profile?.ReviewCount ?? 0;
                row.HourlyRate = profile?.HourlyRate ?? 0;
                row.ProfileImageUrl = TrimOrNull(profile?.ProfileImageUrl);
                row.CoverImageUrl = TrimOrNull(profile?.BannerImageUrl) ?? row.CoverImageUrl;
                row.City = city;
                row.Country = country ?? row.Country ?? "Pakistan";
                row.IsActive = user.IsActive;
                row.IsSearchable = searchable;
                row.SearchKeywords = keywords;
                row.ProfileSlug = slug;
                row.About = about;
                row.ExpertiseAreas = domain;
                row.CnicDocumentUrl = TrimOrNull(profile?.CnicDocumentUrl);
                row.VerifiedByAdminId = TrimOrNull(profile?.VerifiedByAdminId ?? user.VerifiedBy);
                row.VerifiedAt = profile?.VerifiedAt ?? user.VerifiedDate;
                return;
            }

            if (string.Equals(role, AppRoles.Vendor, StringComparison.OrdinalIgnoreCase))
            {
                var row = await _context.SetupVendorMaster.FirstOrDefaultAsync(m => m.UserId == user.Id, ct);
                if (row == null)
                {
                    row = new SetupVendorMaster { UserId = user.Id, CreatedDate = now, CreatedBy = actor };
                    _context.SetupVendorMaster.Add(row);
                }
                else
                {
                    row.ModifiedDate = now;
                    row.ModifiedBy = actor;
                }

                row.BusinessName = displayName;
                row.Tagline = tagline;
                row.PrimaryCategory = category!;
                row.PrimaryDomain = domain;
                row.NtnNumber = TrimOrNull(profile?.NtnNumber);
                row.VerificationStatus = verification!;
                row.AverageRating = profile?.AverageRating ?? 0;
                row.ReviewCount = profile?.ReviewCount ?? 0;
                row.ProfileImageUrl = TrimOrNull(profile?.ProfileImageUrl);
                row.CoverImageUrl = TrimOrNull(profile?.BannerImageUrl) ?? row.CoverImageUrl;
                row.City = city;
                row.Country = country ?? row.Country ?? "Pakistan";
                row.IsActive = user.IsActive;
                row.IsSearchable = searchable;
                row.SearchKeywords = keywords;
                row.ProfileSlug = slug;
                row.About = about;
                row.BusinessAddress = TrimOrNull(user.Address);
                row.CnicDocumentUrl = TrimOrNull(profile?.CnicDocumentUrl);
                row.VerifiedByAdminId = TrimOrNull(profile?.VerifiedByAdminId ?? user.VerifiedBy);
                row.VerifiedAt = profile?.VerifiedAt ?? user.VerifiedDate;
                return;
            }

            if (string.Equals(role, AppRoles.Marketing, StringComparison.OrdinalIgnoreCase))
            {
                var row = await _context.SetupMarketingMaster.FirstOrDefaultAsync(m => m.UserId == user.Id, ct);
                if (row == null)
                {
                    row = new SetupMarketingMaster { UserId = user.Id, CreatedDate = now, CreatedBy = actor };
                    _context.SetupMarketingMaster.Add(row);
                }
                else
                {
                    row.ModifiedDate = now;
                    row.ModifiedBy = actor;
                }

                row.AgencyName = displayName;
                row.Tagline = tagline;
                row.PrimaryCategory = category!;
                row.PrimaryDomain = domain;
                row.VerificationStatus = verification!;
                row.AverageRating = profile?.AverageRating ?? 0;
                row.ReviewCount = profile?.ReviewCount ?? 0;
                row.ProfileImageUrl = TrimOrNull(profile?.ProfileImageUrl);
                row.CoverImageUrl = TrimOrNull(profile?.BannerImageUrl) ?? row.CoverImageUrl;
                row.City = city;
                row.Country = country ?? row.Country ?? "Pakistan";
                row.IsActive = user.IsActive;
                row.IsSearchable = searchable;
                row.SearchKeywords = keywords;
                row.ProfileSlug = slug;
                row.About = about;
                row.TargetIndustries = domain;
                row.CnicDocumentUrl = TrimOrNull(profile?.CnicDocumentUrl);
                row.VerifiedByAdminId = TrimOrNull(profile?.VerifiedByAdminId ?? user.VerifiedBy);
                row.VerifiedAt = profile?.VerifiedAt ?? user.VerifiedDate;
                return;
            }

            if (string.Equals(role, AppRoles.Courier, StringComparison.OrdinalIgnoreCase))
            {
                var row = await _context.SetupCouriorMaster.FirstOrDefaultAsync(m => m.UserId == user.Id, ct);
                if (row == null)
                {
                    row = new SetupCouriorMaster { UserId = user.Id, CreatedDate = now, CreatedBy = actor };
                    _context.SetupCouriorMaster.Add(row);
                }
                else
                {
                    row.ModifiedDate = now;
                    row.ModifiedBy = actor;
                }

                row.BusinessName = displayName;
                row.Tagline = tagline;
                row.PrimaryCategory = category!;
                row.PrimaryDomain = domain;
                row.VerificationStatus = verification!;
                row.AverageRating = profile?.AverageRating ?? 0;
                row.ReviewCount = profile?.ReviewCount ?? 0;
                row.ProfileImageUrl = TrimOrNull(profile?.ProfileImageUrl);
                row.CoverImageUrl = TrimOrNull(profile?.BannerImageUrl) ?? row.CoverImageUrl;
                row.City = city;
                row.Country = country ?? row.Country ?? "Pakistan";
                row.IsActive = user.IsActive;
                row.IsSearchable = searchable;
                row.SearchKeywords = keywords;
                row.ProfileSlug = slug;
                row.About = about;
                row.CoverageCities = city;
                row.CnicDocumentUrl = TrimOrNull(profile?.CnicDocumentUrl);
                row.VerifiedByAdminId = TrimOrNull(profile?.VerifiedByAdminId ?? user.VerifiedBy);
                row.VerifiedAt = profile?.VerifiedAt ?? user.VerifiedDate;
            }
        }

        private async Task RemoveFromOtherMastersAsync(string userId, string? keepRole, CancellationToken ct)
        {
            keepRole = RoleNormalizer.Normalize(keepRole);

            if (!string.Equals(keepRole, AppRoles.Mentor, StringComparison.OrdinalIgnoreCase))
            {
                var mentors = await _context.SetupMentorMaster.Where(m => m.UserId == userId).ToListAsync(ct);
                _context.SetupMentorMaster.RemoveRange(mentors);
            }

            if (!string.Equals(keepRole, AppRoles.Vendor, StringComparison.OrdinalIgnoreCase))
            {
                var vendors = await _context.SetupVendorMaster.Where(m => m.UserId == userId).ToListAsync(ct);
                _context.SetupVendorMaster.RemoveRange(vendors);
            }

            if (!string.Equals(keepRole, AppRoles.Marketing, StringComparison.OrdinalIgnoreCase))
            {
                var marketing = await _context.SetupMarketingMaster.Where(m => m.UserId == userId).ToListAsync(ct);
                _context.SetupMarketingMaster.RemoveRange(marketing);
            }

            if (!string.Equals(keepRole, AppRoles.Courier, StringComparison.OrdinalIgnoreCase))
            {
                var couriers = await _context.SetupCouriorMaster.Where(m => m.UserId == userId).ToListAsync(ct);
                _context.SetupCouriorMaster.RemoveRange(couriers);
            }
        }

        private async Task<int> RemoveOrphanMastersAsync(CancellationToken ct)
        {
            var removed = 0;

            removed += await RemoveOrphansAsync(
                _context.SetupMentorMaster,
                AppRoles.Mentor,
                m => m.UserId,
                ct);
            removed += await RemoveOrphansAsync(
                _context.SetupVendorMaster,
                AppRoles.Vendor,
                m => m.UserId,
                ct);
            removed += await RemoveOrphansAsync(
                _context.SetupMarketingMaster,
                AppRoles.Marketing,
                m => m.UserId,
                ct);
            removed += await RemoveOrphansAsync(
                _context.SetupCouriorMaster,
                AppRoles.Courier,
                m => m.UserId,
                ct);

            return removed;
        }

        private async Task<int> RemoveOrphansAsync<T>(
            DbSet<T> set,
            string role,
            Func<T, string> userIdSelector,
            CancellationToken ct) where T : class
        {
            var liveIds = await _context.SetupPlatformMaster.AsNoTracking()
                .Where(p => p.RoleName.ToUpper() == role.ToUpper())
                .Select(p => p.UserId)
                .ToListAsync(ct);
            var live = liveIds.ToHashSet(StringComparer.OrdinalIgnoreCase);

            var rows = await set.ToListAsync(ct);
            var orphans = rows.Where(r => !live.Contains(userIdSelector(r))).ToList();
            if (orphans.Count == 0)
            {
                return 0;
            }

            set.RemoveRange(orphans);
            return orphans.Count;
        }

        private static string BuildDisplayName(ApplicationUser user)
        {
            var name = $"{user.FirstName} {user.LastName}".Trim();
            if (!string.IsNullOrWhiteSpace(name))
            {
                return Truncate(name, 200)!;
            }

            return Truncate(FirstNonEmpty(user.UserName, user.Email, "Provider")!, 200)!;
        }

        private static string DefaultCategory(string role) => role switch
        {
            AppRoles.Mentor => "Mentoring",
            AppRoles.Vendor => "Retail",
            AppRoles.Marketing => "Marketing",
            AppRoles.Courier => "Courier",
            _ => "General"
        };

        private static (string? City, string? Country) ParseCityCountry(string? address)
        {
            if (string.IsNullOrWhiteSpace(address))
            {
                return (null, null);
            }

            var parts = address.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
            {
                return (Truncate(parts[0], 100), Truncate(parts[^1], 100));
            }

            return (Truncate(parts[0], 100), null);
        }

        private static string? BuildKeywords(params string?[] parts)
        {
            var tokens = parts
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .SelectMany(p => p!.Split(new[] { ' ', ',', '/', '&', '-' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Where(t => t.Length > 1)
                .Distinct(StringComparer.OrdinalIgnoreCase);
            var joined = string.Join(' ', tokens);
            return string.IsNullOrWhiteSpace(joined) ? null : Truncate(joined, 1000);
        }

        private static string? BuildSlug(string? userName)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                return null;
            }

            var slug = new string(userName.Trim().ToLowerInvariant()
                .Select(ch => char.IsLetterOrDigit(ch) ? ch : '-')
                .ToArray());
            while (slug.Contains("--", StringComparison.Ordinal))
            {
                slug = slug.Replace("--", "-", StringComparison.Ordinal);
            }

            return Truncate(slug.Trim('-'), 200);
        }

        private static string? TrimOrNull(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private static string? FirstNonEmpty(params string?[] values) =>
            values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim();

        private static string? Truncate(string? value, int max)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value;
            }

            var trimmed = value.Trim();
            return trimmed.Length <= max ? trimmed : trimmed[..max];
        }
    }
}
