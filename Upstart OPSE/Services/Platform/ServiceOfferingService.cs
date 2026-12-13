using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Helpers;
using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public class ServiceOfferingService : IServiceOfferingService
    {
        private readonly AppDbContext _context;

        public ServiceOfferingService(AppDbContext context) => _context = context;

        public static bool IsServiceProviderRole(string? role)
        {
            var normalized = RoleNormalizer.Normalize(role ?? string.Empty);
            return ServiceProviderRoles.All.Any(r => string.Equals(r, normalized, StringComparison.OrdinalIgnoreCase));
        }

        public async Task<List<object>> GetMyOfferingsAsync(string userId)
        {
            var offerings = await _context.ServiceOfferings
                .AsNoTracking()
                .Include(o => o.PricingTiers)
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.UpdatedAt)
                .ToListAsync();

            return offerings.Select(Project).ToList();
        }

        public async Task<object> CreateOrUpdateOfferingAsync(string userId, string role, CreateServiceOfferingRequest request)
        {
            if (!IsServiceProviderRole(role))
                throw new InvalidOperationException("Service offerings are only available for Mentors, Vendors, Marketing, and Couriers. Entrepreneurs cannot create offerings.");

            var title = request.ResolvedTitle;
            if (title.Length == 0)
                throw new InvalidOperationException("A service title is required.");

            var normalizedRole = RoleNormalizer.Normalize(role);
            var isMentor = string.Equals(normalizedRole, AppRoles.Mentor, StringComparison.OrdinalIgnoreCase);

            if (!request.SavedAsDraft && !isMentor)
            {
                var tierCount = request.PricingTiers?.Count(t => !string.IsNullOrWhiteSpace(t.TierName)) ?? 0;
                if (tierCount < 2 || tierCount > 4)
                    throw new InvalidOperationException("Published services must have between 2 and 4 service tiers.");

                if (string.IsNullOrWhiteSpace(request.Description) || string.IsNullOrWhiteSpace(request.Category))
                    throw new InvalidOperationException("Description and category are required to publish.");
            }

            var price = request.ResolvedPrice;
            if (price < 0)
                throw new InvalidOperationException("Base price cannot be negative.");

            var offering = await _context.ServiceOfferings
                .Include(o => o.PricingTiers)
                .FirstOrDefaultAsync(o => o.UserId == userId && o.Title == title);

            var isNew = offering == null;

            if (!request.SavedAsDraft && !isMentor)
            {
                var activeQuery = _context.ServiceOfferings
                    .Where(o => o.UserId == userId && o.IsActive && !o.SavedAsDraft);

                if (offering != null)
                    activeQuery = activeQuery.Where(o => o.Id != offering.Id);

                var activeCount = await activeQuery.CountAsync();
                var alreadyActive = offering != null && offering.IsActive && !offering.SavedAsDraft;
                if (!alreadyActive && activeCount >= 2)
                    throw new InvalidOperationException("You can have at most 2 active service packages.");
            }

            if (offering == null)
            {
                offering = new ServiceOffering
                {
                    UserId = userId,
                    Title = title,
                    CreatedAt = DateTime.UtcNow
                };
                _context.ServiceOfferings.Add(offering);
            }

            offering.Role = normalizedRole;
            offering.Description = (request.Description ?? string.Empty).Trim();
            offering.Category = (request.Category ?? string.Empty).Trim();
            offering.Domain = string.IsNullOrWhiteSpace(request.Domain) ? null : request.Domain.Trim();
            offering.BasePrice = price;
            offering.PriceUnit = string.IsNullOrWhiteSpace(request.PriceUnit)
                ? (string.IsNullOrWhiteSpace(request.Unit) ? "project" : request.Unit.Trim())
                : request.PriceUnit.Trim();
            offering.SavedAsDraft = request.SavedAsDraft;
            // Priced packages are always bookable publicly.
            offering.IsActive = price > 0 || !request.SavedAsDraft;
            offering.UpdatedAt = DateTime.UtcNow;

            if (request.PricingTiers is { Count: > 0 })
            {
                ReplacePricingTiers(offering, request.PricingTiers);
            }
            else if (isMentor || request.ResolvedSessions > 0 || price > 0)
            {
                ReplacePricingTiers(offering, new List<PricingTierRequest>
                {
                    new()
                    {
                        TierName = title,
                        Description = offering.Description,
                        Price = price,
                        DeliveryDays = request.ResolvedSessions,
                        Sessions = request.ResolvedSessions,
                        Features = request.Features
                    }
                });
            }

            await _context.SaveChangesAsync();

            return new
            {
                created = isNew,
                savedAsDraft = offering.SavedAsDraft,
                offering = Project(offering)
            };
        }

        /// <summary>
        /// Profile “Package Plans” sync: each UI package becomes one offering.
        /// Mentors: 1–3 (title, price, sessions, description).
        /// Couriers: 1–3 (title, price, parcel weight kg, description).
        /// Marketing: 1–3 (title, price, campaign duration days, description).
        /// </summary>
        public async Task<List<object>> SyncMyPricingPackagesAsync(
            string userId,
            string role,
            IReadOnlyList<CreateServiceOfferingRequest> packages,
            bool savedAsDraft)
        {
            if (!IsServiceProviderRole(role))
                throw new InvalidOperationException("Entrepreneurs cannot manage service offerings or pricing.");

            var normalizedRole = RoleNormalizer.Normalize(role);
            var isMentor = string.Equals(normalizedRole, AppRoles.Mentor, StringComparison.OrdinalIgnoreCase);
            var isCourier = string.Equals(normalizedRole, AppRoles.Courier, StringComparison.OrdinalIgnoreCase);
            var isMarketing = string.Equals(normalizedRole, AppRoles.Marketing, StringComparison.OrdinalIgnoreCase);
            // Mentors, couriers, marketing: up to 3 packages; other providers: up to 4.
            var maxPackages = (isMentor || isCourier || isMarketing) ? 3 : 4;

            var cleaned = packages
                .Select(p =>
                {
                    var sessions = p.ResolvedSessions;
                    return new
                    {
                        Title = p.ResolvedTitle,
                        Price = p.ResolvedPrice,
                        Sessions = sessions < 0 ? 0 : sessions,
                        Description = ResolvePackageDescription(p),
                        Category = string.IsNullOrWhiteSpace(p.Category)
                            ? (isMentor ? "Mentorship" : isCourier ? "Courier" : isMarketing ? "Marketing" : "Services")
                            : p.Category.Trim(),
                        PriceUnit = string.IsNullOrWhiteSpace(p.PriceUnit)
                            ? (string.IsNullOrWhiteSpace(p.Unit)
                                ? (isMentor ? "package" : isCourier ? "delivery" : isMarketing ? "campaign" : "project")
                                : p.Unit.Trim())
                            : p.PriceUnit.Trim(),
                        Features = p.Features
                    };
                })
                .Where(p => p.Title.Length > 0)
                .Take(maxPackages)
                .ToList();

            if (cleaned.Count == 0)
                throw new InvalidOperationException("At least one pricing package with a title is required.");

            if (!savedAsDraft)
            {
                foreach (var pkg in cleaned)
                {
                    if (pkg.Price <= 0)
                        throw new InvalidOperationException($"Set a valid price for “{pkg.Title}”.");
                    if (string.IsNullOrWhiteSpace(pkg.Description))
                        throw new InvalidOperationException($"Add a description for “{pkg.Title}”.");
                    if (isMentor && pkg.Sessions < 1)
                        throw new InvalidOperationException($"Set sessions for “{pkg.Title}”.");
                    if (isCourier && pkg.Sessions < 1)
                        throw new InvalidOperationException($"Set parcel weight (kg) for “{pkg.Title}”.");
                    if (isMarketing && pkg.Sessions < 1)
                        throw new InvalidOperationException($"Set campaign duration (days) for “{pkg.Title}”.");
                }
            }

            var existing = await _context.ServiceOfferings
                .Include(o => o.PricingTiers)
                .Where(o => o.UserId == userId)
                .ToListAsync();

            if (existing.Count > 0)
            {
                foreach (var offering in existing)
                {
                    if (offering.PricingTiers.Count > 0)
                        _context.ServicePricingTiers.RemoveRange(offering.PricingTiers);
                }
                _context.ServiceOfferings.RemoveRange(existing);
                await _context.SaveChangesAsync();
            }

            foreach (var pkg in cleaned)
            {
                var price = pkg.Price < 0 ? 0 : pkg.Price;
                // Priced packages are always publicly bookable (draft flag is UI-only).
                var publiclyVisible = price > 0 && pkg.Title.Length > 0;

                var offering = new ServiceOffering
                {
                    UserId = userId,
                    Role = normalizedRole,
                    Title = pkg.Title,
                    Description = pkg.Description,
                    Category = pkg.Category,
                    BasePrice = price,
                    PriceUnit = pkg.PriceUnit,
                    SavedAsDraft = savedAsDraft && !publiclyVisible,
                    IsActive = publiclyVisible || !savedAsDraft,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    PricingTiers =
                    {
                        new ServicePricingTier
                        {
                            TierName = pkg.Title,
                            Description = pkg.Description.Length > 1000
                                ? pkg.Description[..1000]
                                : pkg.Description,
                            Price = price,
                            // Mentor "sessions" are persisted in DeliveryDays (existing column).
                            DeliveryDays = pkg.Sessions,
                            FeaturesJson = SerializeFeatures(pkg.Features, pkg.Description)
                        }
                    }
                };

                _context.ServiceOfferings.Add(offering);
            }

            await _context.SaveChangesAsync();
            return await GetMyOfferingsAsync(userId);
        }

        private void ReplacePricingTiers(ServiceOffering offering, List<PricingTierRequest>? tiers)
        {
            if (tiers == null)
                return;

            var existing = offering.PricingTiers.ToList();
            if (existing.Count > 0)
                _context.ServicePricingTiers.RemoveRange(existing);

            offering.PricingTiers = tiers
                .Where(t => !string.IsNullOrWhiteSpace(t.TierName))
                .Take(4)
                .Select(t => new ServicePricingTier
                {
                    TierName = t.TierName.Trim(),
                    Description = (t.Description ?? string.Empty).Trim(),
                    Price = t.Price < 0 ? 0 : t.Price,
                    DeliveryDays = t.DeliveryDays > 0 ? t.DeliveryDays : (t.Sessions < 0 ? 0 : t.Sessions),
                    FeaturesJson = t.Features is { Count: > 0 }
                        ? JsonSerializer.Serialize(t.Features.Where(f => !string.IsNullOrWhiteSpace(f)).Select(f => f.Trim()).ToList())
                        : null
                })
                .ToList();
        }

        private static string ResolvePackageDescription(CreateServiceOfferingRequest request)
        {
            var direct = (request.Description ?? string.Empty).Trim();
            if (direct.Length > 0)
                return direct;

            if (request.Features is { Count: > 0 })
            {
                return string.Join(
                    "\n",
                    request.Features.Where(f => !string.IsNullOrWhiteSpace(f)).Select(f => f.Trim()));
            }

            return string.Empty;
        }

        private static string? SerializeFeatures(List<string>? features, string description)
        {
            var list = features is { Count: > 0 }
                ? features.Where(f => !string.IsNullOrWhiteSpace(f)).Select(f => f.Trim()).ToList()
                : string.IsNullOrWhiteSpace(description)
                    ? new List<string>()
                    : new List<string> { description.Trim() };

            return list.Count > 0 ? JsonSerializer.Serialize(list) : null;
        }

        private static object Project(ServiceOffering offering)
        {
            var primaryTier = offering.PricingTiers
                .OrderBy(t => t.Price)
                .FirstOrDefault();
            var sessions = primaryTier?.DeliveryDays ?? 0;
            var features = DeserializeFeatures(primaryTier?.FeaturesJson);
            if (features.Count == 0 && !string.IsNullOrWhiteSpace(offering.Description))
                features = new List<string> { offering.Description };

            return new
            {
                id = offering.Id,
                userId = offering.UserId,
                role = offering.Role,
                title = offering.Title,
                name = offering.Title,
                description = offering.Description,
                category = offering.Category,
                domain = offering.Domain,
                price = offering.BasePrice,
                basePrice = offering.BasePrice,
                priceUnit = offering.PriceUnit,
                unit = offering.PriceUnit,
                sessions,
                deliveryDays = sessions,
                features,
                isActive = offering.IsActive,
                savedAsDraft = offering.SavedAsDraft,
                createdAt = offering.CreatedAt,
                updatedAt = offering.UpdatedAt,
                pricingTiers = offering.PricingTiers
                    .OrderBy(t => t.Price)
                    .Select(t => new
                    {
                        id = t.Id,
                        tierName = t.TierName,
                        description = t.Description,
                        price = t.Price,
                        deliveryDays = t.DeliveryDays,
                        sessions = t.DeliveryDays,
                        features = DeserializeFeatures(t.FeaturesJson)
                    })
                    .ToList()
            };
        }

        public async Task ArchiveOfferingAsync(int offeringId, string actorUserId, bool isAdmin)
        {
            var offering = await _context.ServiceOfferings.FirstOrDefaultAsync(o => o.Id == offeringId)
                ?? throw new InvalidOperationException("Service offering not found.");

            if (!isAdmin && !string.Equals(offering.UserId, actorUserId, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("You can only archive your own offerings.");
            }

            offering.IsActive = false;
            offering.SavedAsDraft = true;
            offering.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        public async Task<List<AdminServiceOfferingDto>> ListAdminOfferingsAsync()
        {
            var rows = await (
                from o in _context.ServiceOfferings.AsNoTracking()
                join u in _context.Users.AsNoTracking() on o.UserId equals u.Id into users
                from u in users.DefaultIfEmpty()
                join p in _context.SetupPlatformMaster.AsNoTracking() on o.UserId equals p.UserId into platforms
                from p in platforms.DefaultIfEmpty()
                orderby o.UpdatedAt descending
                select new { Offering = o, User = u, Platform = p })
                .Take(200)
                .ToListAsync();

            return rows.Select(r =>
            {
                var name = r.User == null
                    ? r.Offering.UserId
                    : string.Join(' ', new[] { r.User.FirstName, r.User.LastName }.Where(x => !string.IsNullOrWhiteSpace(x)));
                if (string.IsNullOrWhiteSpace(name))
                {
                    name = r.User?.UserName ?? r.Offering.UserId;
                }

                return new AdminServiceOfferingDto
                {
                    Id = r.Offering.Id,
                    UserId = r.Offering.UserId,
                    OwnerName = name,
                    Role = RoleNormalizer.Normalize(r.Platform?.RoleName ?? r.Offering.Role ?? string.Empty),
                    Title = r.Offering.Title,
                    Price = r.Offering.BasePrice,
                    IsActive = r.Offering.IsActive,
                    SavedAsDraft = r.Offering.SavedAsDraft,
                    UpdatedAt = r.Offering.UpdatedAt
                };
            }).ToList();
        }

        private static List<string> DeserializeFeatures(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return new List<string>();

            try
            {
                return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
            }
            catch
            {
                return new List<string>();
            }
        }
    }
}
