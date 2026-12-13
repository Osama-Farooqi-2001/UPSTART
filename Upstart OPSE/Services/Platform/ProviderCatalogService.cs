using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Entities.Providers;
using Upstart.Helpers;
using Upstart.Models.Platform;
using Upstart.Services.Auth;

namespace Upstart.Services.Platform
{
    /// <summary>
    /// Builds the public provider page from shared profiles and
    /// role master tables (master + details + listings JSON in one row).
    /// </summary>
    public class ProviderCatalogService : IProviderCatalogService
    {
        private readonly AppDbContext _context;
        private readonly IRoleService _roleService;
        private readonly IConnectionService _connectionService;

        public ProviderCatalogService(AppDbContext context,IRoleService roleService,IConnectionService connectionService)
        {
            _context = context;
            _roleService = roleService;
            _connectionService = connectionService;
        }

        public async Task<ProviderDetailDto?> GetProviderDetailAsync(string userId, string? viewerUserId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return null;
            }

            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                return null;
            }

            if (_roleService.IsConfiguredSuperAdmin(user.UserName) || _roleService.IsConfiguredSuperAdmin(user.Email) || _roleService.IsConfiguredSuperAdmin(user.Id))
            {
                return null;
            }

            var platform = await _context.SetupPlatformMaster.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId);

            var profile = await _context.UserProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId);
            
            var role = RoleNormalizer.Normalize(platform?.RoleName ?? string.Empty);
            
            var listings = await GetProviderListingsAsync(userId);

            var detail = new ProviderDetailDto
            {
                UserId = user.Id,
                UserName = user.UserName,
                DisplayName = FullName(user),
                Role = role,
                Tagline = profile?.Bio,
                About = profile?.Bio,
                Category = profile?.Category ?? string.Empty,
                Domain = profile?.Domain,
                AverageRating = profile?.AverageRating ?? 0m,
                ReviewCount = profile?.ReviewCount ?? 0,
                MinPrice = listings.Count > 0 ? listings.Min(l => l.Price) : profile?.HourlyRate ?? 0m,
                ProfileImageUrl = profile?.ProfileImageUrl,
                VerificationStatus = profile?.VerificationStatus ?? Constants.VerificationStatus.Pending,
                IsVerified = profile?.VerificationStatus == Constants.VerificationStatus.Verified,
                NtnNumber = profile?.NtnNumber,
                HourlyRate = profile?.HourlyRate,
                Listings = listings
            };

            await EnrichFromRoleMasterAsync(detail, role, userId);

            var accountRejected = platform?.IsRejected ?? false;
            var accountVerified = user.IsVerified && !accountRejected;
            detail.IsVerified = accountVerified;
            detail.VerificationStatus = accountRejected
                ? EffectiveVerificationStatus.Rejected
                : accountVerified
                    ? EffectiveVerificationStatus.Verified
                    : EffectiveVerificationStatus.Unverified;

            if (!string.IsNullOrWhiteSpace(viewerUserId))
            {
                detail.IsBookmarked = await _context.UserBookmarks.AnyAsync(b => b.UserId == viewerUserId && b.BookmarkedUserId == userId);

                detail.ConnectionStatus = await _connectionService.GetRelationshipStatusLabelAsync(viewerUserId, userId);
            }

            return detail;
        }

        public async Task<List<ProviderListingDto>> GetProviderListingsAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return new List<ProviderListingDto>();
            }

            var role = RoleNormalizer.Normalize( await _context.SetupPlatformMaster.AsNoTracking().Where(p => p.UserId == userId).Select(p => p.RoleName).FirstOrDefaultAsync() ?? string.Empty);

            // Only service-provider roles publish viewable pricing/listings.
            // Entrepreneurs browse others' pricing — they do not have their own offerings.
            if (!ServiceOfferingService.IsServiceProviderRole(role))
            {
                return new List<ProviderListingDto>();
            }

            var offerings = await _context.ServiceOfferings.AsNoTracking().Include(o => o.PricingTiers).Where(o => o.UserId == userId && o.IsActive).ToListAsync();

            if (offerings.Count > 0)
            {
                return offerings.Select(o => new ProviderListingDto
                {
                    Id = o.Id,
                    Title = o.Title,
                    Description = o.Description,
                    Category = o.Category,
                    Domain = o.Domain,
                    Price = o.BasePrice,
                    PriceUnit = o.PriceUnit,
                    DeliveryDays = o.PricingTiers.Count > 0 ? o.PricingTiers.Min(t => t.DeliveryDays) : null,
                    PricingTiers = o.PricingTiers
                        .OrderBy(t => t.Price)
                        .Select(t => new SearchPricingTierDto
                        {
                            TierName = t.TierName,
                            Price = t.Price,
                            DeliveryDays = t.DeliveryDays,
                            Features = string.IsNullOrWhiteSpace(t.FeaturesJson)
                                ? new List<string>()
                                : (System.Text.Json.JsonSerializer.Deserialize<List<string>>(t.FeaturesJson) ?? new List<string>())
                        })
                        .ToList()
                }).ToList();
            }

            var json = role switch
            {
                AppRoles.Mentor => await _context.SetupMentorMaster.AsNoTracking()
                    .Where(m => m.UserId == userId).Select(m => m.ListingsJson).FirstOrDefaultAsync(),
                AppRoles.Vendor => await _context.SetupVendorMaster.AsNoTracking()
                    .Where(m => m.UserId == userId).Select(m => m.ListingsJson).FirstOrDefaultAsync(),
                AppRoles.Marketing => await _context.SetupMarketingMaster.AsNoTracking()
                    .Where(m => m.UserId == userId).Select(m => m.ListingsJson).FirstOrDefaultAsync(),
                AppRoles.Courier => await _context.SetupCouriorMaster.AsNoTracking()
                    .Where(m => m.UserId == userId).Select(m => m.ListingsJson).FirstOrDefaultAsync(),
                _ => null
            };

            return ProviderListingsJson.Parse(json).Where(l => l.IsActive).Select(ToDto).ToList();
        }

        private async Task EnrichFromRoleMasterAsync(ProviderDetailDto detail, string role, string userId)
        {
            if (role == AppRoles.Mentor)
            {
                var m = await _context.SetupMentorMaster.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == userId);
                if (m == null)
                {
                    return;
                }
                ApplyCommon(detail, m.DisplayName, m.Tagline, m.PrimaryCategory, m.PrimaryDomain,m.AverageRating, m.ReviewCount, m.ProfileImageUrl, m.CoverImageUrl,m.City, m.Country, m.ProfileSlug, m.VerificationStatus, m.About);
                detail.HourlyRate = m.HourlyRate;
                detail.SessionDurationMin = m.SessionDurationMin;
                detail.ExpertiseAreas = m.ExpertiseAreas;
                detail.IndustriesServed = m.IndustriesServed;
                detail.Languages = m.Languages;
                detail.AvailabilityNotes = m.AvailabilityNotes;
                detail.LinkedInUrl = m.LinkedInUrl;
                return;
            }

            if (role == AppRoles.Vendor)
            {
                var m = await _context.SetupVendorMaster.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == userId);
                if (m == null)
                {
                    return;
                }
                ApplyCommon(detail, m.BusinessName, m.Tagline, m.PrimaryCategory, m.PrimaryDomain,m.AverageRating, m.ReviewCount, m.ProfileImageUrl, m.CoverImageUrl,m.City, m.Country, m.ProfileSlug, m.VerificationStatus, m.About);
                detail.NtnNumber = m.NtnNumber ?? detail.NtnNumber;
                detail.MinOrderValue = m.MinOrderValue;
                detail.ProductTypes = m.ProductTypes;
                detail.DeliveryAreas = m.DeliveryAreas;
                detail.ReturnPolicy = m.ReturnPolicy;
                detail.WebsiteUrl = m.WebsiteUrl;
                detail.PortfolioUrl = m.PortfolioUrl;
                return;
            }

            if (role == AppRoles.Marketing)
            {
                var m = await _context.SetupMarketingMaster.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == userId);
                if (m == null)
                {
                    return;
                }
                ApplyCommon(detail, m.AgencyName, m.Tagline, m.PrimaryCategory, m.PrimaryDomain,m.AverageRating, m.ReviewCount, m.ProfileImageUrl, m.CoverImageUrl,m.City, m.Country, m.ProfileSlug, m.VerificationStatus, m.About);
                detail.StartingPrice = m.StartingPrice;
                detail.MarketingChannels = m.MarketingChannels;
                detail.CampaignTypes = m.CampaignTypes;
                detail.TargetIndustries = m.TargetIndustries;
                detail.WebsiteUrl = m.WebsiteUrl;
                detail.PortfolioUrl = m.PortfolioUrl;
                return;
            }

            if (role == AppRoles.Courier)
            {
                var m = await _context.SetupCouriorMaster.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == userId);
                if (m == null)
                {
                    return;
                }
                ApplyCommon(detail, m.BusinessName, m.Tagline, m.PrimaryCategory, m.PrimaryDomain,m.AverageRating, m.ReviewCount, m.ProfileImageUrl, m.CoverImageUrl,m.City, m.Country, m.ProfileSlug, m.VerificationStatus, m.About);
                detail.BaseDeliveryFee = m.BaseDeliveryFee;
                detail.CoverageCities = m.CoverageCities;
                detail.CoverageAreas = m.CoverageAreas;
                detail.VehicleType = m.VehicleType;
                detail.MaxWeightKg = m.MaxWeightKg;
                detail.SameDayAvailable = m.SameDayAvailable;
            }
        }

        private static void ApplyCommon(ProviderDetailDto detail,string displayName,string? tagline,string primaryCategory,string? primaryDomain,decimal averageRating,int reviewCount,string? profileImageUrl,string? coverImageUrl,string? city,string? country,string? profileSlug,string verificationStatus,string? about)
        {
            if (!string.IsNullOrWhiteSpace(displayName))
            {
                detail.DisplayName = displayName;
            }
            detail.Tagline = tagline ?? detail.Tagline;
            if (!string.IsNullOrWhiteSpace(primaryCategory))
            {
                detail.Category = primaryCategory;
            }
            detail.Domain = primaryDomain ?? detail.Domain;
            if (averageRating > 0)
            {
                detail.AverageRating = averageRating;
            }
            if (reviewCount > 0)
            {
                detail.ReviewCount = reviewCount;
            }
            detail.ProfileImageUrl = profileImageUrl ?? detail.ProfileImageUrl;
            detail.CoverImageUrl = coverImageUrl ?? detail.CoverImageUrl;
            detail.City = city;
            detail.Country = country;
            detail.ProfileSlug = profileSlug;
            detail.About = about ?? detail.About;
            if (!string.IsNullOrWhiteSpace(verificationStatus))
            {
                detail.VerificationStatus = verificationStatus;
                detail.IsVerified = verificationStatus == Constants.VerificationStatus.Verified;
            }
        }

        private static ProviderListingDto ToDto(ProviderListingItem l) => new()
        {
            Id = l.Id,
            Title = l.Title,
            Description = l.Description,
            Category = l.Category,
            Domain = l.Domain,
            Price = l.BasePrice,
            PriceUnit = l.PriceUnit,
            DeliveryDays = l.DeliveryDays > 0 ? l.DeliveryDays : null,
            SessionMinutes = l.SessionMinutes > 0 ? l.SessionMinutes : null,
            EstimatedHours = l.EstimatedHours > 0 ? l.EstimatedHours : null,
            SearchTags = l.SearchTags
        };

        private static string FullName(ApplicationUser user)
        {
            var name = string.Join(' ', new[] { user.FirstName, user.LastName }.Where(part => !string.IsNullOrWhiteSpace(part)));
            return name.Length == 0 ? user.UserName ?? user.Email ?? string.Empty : name;
        }
    }
}
