using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Entities.Providers;
using Upstart.Helpers;
using Upstart.Models;
using Upstart.Models.Platform;
using Upstart.Services.Auth;
using Upstart.Services.Search;

namespace Upstart.Services.Platform
{
    /// <summary>
    /// Provider discovery + façade over the Universal Smart Search Engine.
    /// Entrepreneurs use this to VIEW provider pricing — they never appear as providers themselves.
    /// </summary>
    public class SearchService : ISearchService
    {
        private const int MaxCandidates = 500;
        private const int MaxResults = 100;
        private const int MaxSuggestions = 10;

        private readonly AppDbContext _context;
        private readonly IRoleService _roleService;
        private readonly IUniversalSearchEngine _engine;

        public SearchService(AppDbContext context, IRoleService roleService, IUniversalSearchEngine engine)
        {
            _context = context;
            _roleService = roleService;
            _engine = engine;
        }

        public Task<SmartSearchResult> UniversalSearchAsync(SmartSearchRequest request, CancellationToken cancellationToken = default) =>
            _engine.SearchAsync(request, cancellationToken);

        public Task<IReadOnlyList<SmartSearchSuggestionDto>> UniversalSuggestAsync(
            SmartSearchRequest request,
            CancellationToken cancellationToken = default) =>
            _engine.SuggestAsync(request, cancellationToken);

        public async Task<List<SearchSuggestionDto>> AutocompleteAsync(string q, string? role, string? category, string? domain)
        {
            var term = (q ?? string.Empty).Trim();
            var entityTypes = string.IsNullOrWhiteSpace(role)
                ? new[]
                {
                    SearchEntityTypes.Vendor,
                    SearchEntityTypes.Mentor,
                    SearchEntityTypes.Marketing,
                    SearchEntityTypes.Courier,
                    SearchEntityTypes.Service,
                    SearchEntityTypes.Category
                }
                : new[] { RoleToEntityType(role), SearchEntityTypes.Service, SearchEntityTypes.Category };

            var smart = await _engine.SuggestAsync(new SmartSearchRequest
            {
                Query = term,
                Role = role,
                Category = category,
                Domain = domain,
                EntityTypes = entityTypes
            });

            var suggestions = smart
                .Where(s => s.EntityType != SearchEntityTypes.Product)
                .Take(MaxSuggestions)
                .Select(s => new SearchSuggestionDto
                {
                    UserId = s.EntityType is SearchEntityTypes.Service or SearchEntityTypes.Category
                        ? string.Empty
                        : s.Id,
                    UserName = s.Label,
                    Role = s.EntityType,
                    Category = s.Category,
                    Label = s.Label,
                    MatchType = s.EntityType
                })
                .ToList();

            if (term.Length > 0 && suggestions.Count < MaxSuggestions)
            {
                var filters = await GetSearchFiltersAsync(role);
                suggestions.AddRange(filters.Categories
                    .Where(c => c.Contains(term, StringComparison.OrdinalIgnoreCase)
                                || FuzzyMatcher.IsFuzzyMatch(c, term, 2))
                    .Take(MaxSuggestions - suggestions.Count)
                    .Select(c => new SearchSuggestionDto
                    {
                        Role = RoleNormalizer.Normalize(role ?? string.Empty),
                        Category = c,
                        Label = c,
                        MatchType = "category"
                    }));
            }

            return suggestions.Take(MaxSuggestions).ToList();
        }

        private static string RoleToEntityType(string? role)
        {
            var n = RoleNormalizer.Normalize(role ?? string.Empty);
            if (n.Equals(AppRoles.Vendor, StringComparison.OrdinalIgnoreCase)) return SearchEntityTypes.Vendor;
            if (n.Equals(AppRoles.Mentor, StringComparison.OrdinalIgnoreCase)) return SearchEntityTypes.Mentor;
            if (n.Equals(AppRoles.Marketing, StringComparison.OrdinalIgnoreCase)) return SearchEntityTypes.Marketing;
            if (n.Equals(AppRoles.Courier, StringComparison.OrdinalIgnoreCase)) return SearchEntityTypes.Courier;
            return SearchEntityTypes.Provider;
        }

        public async Task<List<SearchProviderResultDto>> SearchProvidersAsync(string q, string? role, string? category, string? domain, string? viewerUserId)
        {
            var term = (q ?? string.Empty).Trim();

            var rows = await LoadProviderRowsAsync(role);

            var offeringsByUser = await LoadProviderServicesAsync(rows);
            var masters = await LoadProviderMastersAsync(rows);

            var candidates = new List<(SearchProviderResultDto Dto, SearchableDocument Doc)>();

            foreach (var row in rows)
            {
                var offerings = offeringsByUser.TryGetValue(row.Platform.UserId, out var list) ? list : new List<SearchServiceItemDto>();
                var roleName = RoleNormalizer.Normalize(row.Platform.RoleName);
                masters.TryGetValue(row.Platform.UserId, out var master);
                master ??= SearchDocumentFactory.FromMentor(null);

                var categoryValues = offerings.Select(o => o.Category)
                    .Append(row.Profile?.Category)
                    .Append(master.PrimaryCategory);
                var domainValues = offerings.Select(o => o.Domain)
                    .Append(row.Profile?.Domain)
                    .Append(master.PrimaryDomain);

                if (!MatchesSoftFilter(category, categoryValues) || !MatchesSoftFilter(domain, domainValues))
                {
                    continue;
                }

                var personName = SearchDocumentFactory.PersonName(
                    row.User.FirstName,
                    row.User.MiddleName,
                    row.User.LastName,
                    row.User.UserName,
                    row.Platform.UserId);
                var displayName = SearchDocumentFactory.PreferredDisplayName(master, personName);
                var location = SearchDocumentFactory.BuildLocation(master, row.User.Address, row.User.Address2);
                var serviceBlob = string.Join(' ', offerings.Select(o =>
                    $"{o.Title} {o.Description} {o.Category} {o.Domain}"));
                var resolvedCategory = FirstNonEmpty(row.Profile?.Category, master.PrimaryCategory);
                var resolvedDomain = FirstNonEmpty(row.Profile?.Domain, master.PrimaryDomain);

                var doc = new SearchableDocument
                {
                    EntityType = RoleToEntityType(row.Platform.RoleName),
                    Id = row.Platform.UserId,
                    Title = displayName,
                    Subtitle = SearchDocumentFactory.Join(row.User.UserName, personName),
                    Description = SearchDocumentFactory.Join(row.Profile?.Bio, master.About, serviceBlob),
                    Category = resolvedCategory,
                    Keywords = SearchDocumentFactory.BuildKeywords(
                        master,
                        resolvedDomain,
                        row.User.UserName,
                        null,
                        roleName,
                        row.User.MiddleName,
                        row.User.Address,
                        row.User.Address2),
                    Tags = master.ProductTypes,
                    Location = location,
                    Attributes = SearchDocumentFactory.Join(
                        roleName,
                        personName,
                        row.User.FirstName,
                        row.User.LastName,
                        master.Coverage,
                        master.City),
                    IsAvailable = true,
                    ImageUrl = row.Profile?.ProfileImageUrl ?? master.ImageUrl
                };

                var matched = term.Length == 0
                    ? []
                    : offerings.Where(o =>
                        Contains(o.Title, term)
                        || Contains(o.Description, term)
                        || Contains(o.Category, term)
                        || Contains(o.Domain, term)
                        || Contains(displayName, term)
                        || Contains(location, term)
                        || FuzzyMatcher.IsFuzzyMatch(o.Title, term, 2)).ToList();

                var accountRejected = row.Platform.IsRejected;
                var accountVerified = row.User.IsVerified && !accountRejected;
                candidates.Add((new SearchProviderResultDto
                {
                    UserId = row.Platform.UserId,
                    UserName = row.User.UserName,
                    FirstName = row.User.FirstName,
                    LastName = row.User.LastName,
                    Role = roleName,
                    Bio = row.Profile?.Bio ?? master.About,
                    Category = resolvedCategory,
                    Domain = resolvedDomain,
                    IsVerified = accountVerified,
                    VerificationStatus = accountRejected
                        ? EffectiveVerificationStatus.Rejected
                        : accountVerified
                            ? EffectiveVerificationStatus.Verified
                            : EffectiveVerificationStatus.Unverified,
                    HourlyRate = row.Profile?.HourlyRate ?? 0m,
                    AverageRating = row.Profile?.AverageRating ?? 0m,
                    ReviewCount = row.Profile?.ReviewCount ?? 0,
                    ProfileImageUrl = row.Profile?.ProfileImageUrl ?? master.ImageUrl,
                    MinPrice = offerings.Count > 0 ? offerings.Min(o => o.BasePrice) : row.Profile?.HourlyRate ?? 0m,
                    Services = offerings,
                    MatchedServices = matched
                }, doc));
            }

            if (term.Length == 0)
            {
                return candidates
                    .Select(c => c.Dto)
                    .OrderByDescending(r => r.AverageRating)
                    .ThenByDescending(r => r.ReviewCount)
                    .Take(MaxResults)
                    .ToList();
            }

            var ranked = _engine.RankDocuments(candidates.Select(c => c.Doc), term);
            var byId = candidates.ToDictionary(c => c.Dto.UserId, c => c.Dto, StringComparer.OrdinalIgnoreCase);
            var results = new List<SearchProviderResultDto>();
            foreach (var hit in ranked)
            {
                if (!byId.TryGetValue(hit.Document.Id, out var dto))
                {
                    continue;
                }

                dto.MatchReasons = hit.MatchReasons.ToList();
                results.Add(dto);
            }

            return results
                .OrderByDescending(r => ranked.First(h => h.Document.Id == r.UserId).Score)
                .ThenByDescending(r => r.AverageRating)
                .ThenByDescending(r => r.ReviewCount)
                .Take(MaxResults)
                .ToList();
        }

        public async Task<SearchFiltersDto> GetSearchFiltersAsync(string? role)
        {
            var roles = ResolveRoles(role);

            var rows = await LoadProviderRowsAsync(role);

            var offeringsByUser = await LoadProviderServicesAsync(rows);

            var offerings = offeringsByUser.Values.SelectMany(o => o).ToList();

            var categories = rows
                .Select(r => r.Profile?.Category)
                .Concat(offerings.Select(o => o.Category))
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value!.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var domains = rows
                .Select(r => r.Profile?.Domain)
                .Concat(offerings.Select(o => o.Domain))
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value!.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
                .ToList();

            return new SearchFiltersDto
            {
                Roles = roles.ToList(),
                Categories = categories,
                Domains = domains
            };
        }

        private async Task<List<ProviderRow>> LoadProviderRowsAsync(string? role)
        {
            var roles = ResolveRoles(role).ToList();

            var rows = await (
                from p in _context.SetupPlatformMaster.AsNoTracking()
                where roles.Contains(p.RoleName)
                join u in _context.Users.AsNoTracking() on p.UserId equals u.Id
                where u.IsActive
                join prof in _context.UserProfiles.AsNoTracking() on p.UserId equals prof.UserId into profiles
                from prof in profiles.DefaultIfEmpty()
                select new ProviderRow { Platform = p, User = u, Profile = prof })
                .Take(MaxCandidates)
                .ToListAsync();

            return rows .Where(r => !_roleService.IsConfiguredSuperAdmin(r.User.UserName) && !_roleService.IsConfiguredSuperAdmin(r.User.Email) && !_roleService.IsConfiguredSuperAdmin(r.User.Id) && ServiceOfferingService.IsServiceProviderRole(r.Platform.RoleName)) .ToList();
        }

        /// <summary>
        /// Published pricing for browse/search: active PLATFORM_SERVICE_OFFERINGS first,
        /// otherwise LISTINGS_JSON from the role master table.
        /// </summary>
        private async Task<Dictionary<string, List<SearchServiceItemDto>>> LoadProviderServicesAsync(List<ProviderRow> rows)
        {
            var result = new Dictionary<string, List<SearchServiceItemDto>>(StringComparer.OrdinalIgnoreCase);
            if (rows.Count == 0)
            {
                return result;
            }

            var userIds = rows.Select(r => r.Platform.UserId).Distinct().ToList();
            var offerings = await _context.ServiceOfferings
                .AsNoTracking()
                .Include(o => o.PricingTiers)
                .Where(o => userIds.Contains(o.UserId) && (o.IsActive || o.BasePrice > 0))
                .ToListAsync();

            foreach (var group in offerings.GroupBy(o => o.UserId))
            {
                result[group.Key] = group.Select(ToServiceItem).ToList();
            }

            var missing = rows.Where(r => !result.ContainsKey(r.Platform.UserId)).ToList();

            if (missing.Count == 0)
            {
                return result;
            }

            var mentorIds = missing.Where(r => RoleNormalizer.Normalize(r.Platform.RoleName) == AppRoles.Mentor).Select(r => r.Platform.UserId).ToList();

            if (mentorIds.Count > 0)
            {
                var mentors = await _context.SetupMentorMaster.AsNoTracking().Where(m => mentorIds.Contains(m.UserId)).Select(m => new { m.UserId, m.ListingsJson }).ToListAsync();

                foreach (var m in mentors)
                {
                    result[m.UserId] = ProviderListingsJson.Parse(m.ListingsJson).Where(l => l.IsActive).Select(ToServiceItem).ToList();
                }
            }

            var vendorIds = missing.Where(r => RoleNormalizer.Normalize(r.Platform.RoleName) == AppRoles.Vendor).Select(r => r.Platform.UserId).ToList();

            if (vendorIds.Count > 0)
            {
                var vendors = await _context.SetupVendorMaster.AsNoTracking().Where(m => vendorIds.Contains(m.UserId)).Select(m => new { m.UserId, m.ListingsJson }).ToListAsync();

                foreach (var m in vendors)
                {
                    result[m.UserId] = ProviderListingsJson.Parse(m.ListingsJson).Where(l => l.IsActive).Select(ToServiceItem).ToList();
                }
            }

            var marketingIds = missing.Where(r => RoleNormalizer.Normalize(r.Platform.RoleName) == AppRoles.Marketing).Select(r => r.Platform.UserId).ToList();

            if (marketingIds.Count > 0)
            {
                var agencies = await _context.SetupMarketingMaster.AsNoTracking().Where(m => marketingIds.Contains(m.UserId)).Select(m => new { m.UserId, m.ListingsJson }).ToListAsync();

                foreach (var m in agencies)
                {
                    result[m.UserId] = ProviderListingsJson.Parse(m.ListingsJson).Where(l => l.IsActive).Select(ToServiceItem).ToList();
                }
            }

            var courierIds = missing.Where(r => RoleNormalizer.Normalize(r.Platform.RoleName) == AppRoles.Courier).Select(r => r.Platform.UserId).ToList();

            if (courierIds.Count > 0)
            {
                var couriers = await _context.SetupCouriorMaster.AsNoTracking().Where(m => courierIds.Contains(m.UserId)).Select(m => new { m.UserId, m.ListingsJson }).ToListAsync();

                foreach (var m in couriers)
                {
                    result[m.UserId] = ProviderListingsJson.Parse(m.ListingsJson).Where(l => l.IsActive).Select(ToServiceItem).ToList();
                }
            }

            return result;
        }

        private static IReadOnlyList<string> ResolveRoles(string? role)
        {
            if (string.IsNullOrWhiteSpace(role))
            {
                return ServiceProviderRoles.All;
            }

            var normalized = RoleNormalizer.Normalize(role);

            return ServiceProviderRoles.All.Contains(normalized) ? new[] { normalized }: ServiceProviderRoles.All;
        }

        private async Task<Dictionary<string, SearchDocumentFactory.MasterSearchFields>> LoadProviderMastersAsync(List<ProviderRow> rows)
        {
            var result = new Dictionary<string, SearchDocumentFactory.MasterSearchFields>(StringComparer.OrdinalIgnoreCase);
            if (rows.Count == 0)
            {
                return result;
            }

            var mentorIds = rows
                .Where(r => RoleNormalizer.Normalize(r.Platform.RoleName) == AppRoles.Mentor)
                .Select(r => r.Platform.UserId)
                .ToList();
            if (mentorIds.Count > 0)
            {
                var mentors = await _context.SetupMentorMaster.AsNoTracking()
                    .Where(m => mentorIds.Contains(m.UserId))
                    .ToListAsync();
                foreach (var m in mentors)
                {
                    result[m.UserId] = SearchDocumentFactory.FromMentor(m);
                }
            }

            var vendorIds = rows
                .Where(r => RoleNormalizer.Normalize(r.Platform.RoleName) == AppRoles.Vendor)
                .Select(r => r.Platform.UserId)
                .ToList();
            if (vendorIds.Count > 0)
            {
                var vendors = await _context.SetupVendorMaster.AsNoTracking()
                    .Where(m => vendorIds.Contains(m.UserId))
                    .ToListAsync();
                foreach (var m in vendors)
                {
                    result[m.UserId] = SearchDocumentFactory.FromVendor(m);
                }
            }

            var marketingIds = rows
                .Where(r => RoleNormalizer.Normalize(r.Platform.RoleName) == AppRoles.Marketing)
                .Select(r => r.Platform.UserId)
                .ToList();
            if (marketingIds.Count > 0)
            {
                var agencies = await _context.SetupMarketingMaster.AsNoTracking()
                    .Where(m => marketingIds.Contains(m.UserId))
                    .ToListAsync();
                foreach (var m in agencies)
                {
                    result[m.UserId] = SearchDocumentFactory.FromMarketing(m);
                }
            }

            var courierIds = rows
                .Where(r => RoleNormalizer.Normalize(r.Platform.RoleName) == AppRoles.Courier)
                .Select(r => r.Platform.UserId)
                .ToList();
            if (courierIds.Count > 0)
            {
                var couriers = await _context.SetupCouriorMaster.AsNoTracking()
                    .Where(m => courierIds.Contains(m.UserId))
                    .ToListAsync();
                foreach (var m in couriers)
                {
                    result[m.UserId] = SearchDocumentFactory.FromCourier(m);
                }
            }

            return result;
        }

        private static bool MatchesSoftFilter(string? requested, IEnumerable<string?> values)
        {
            if (string.IsNullOrWhiteSpace(requested))
            {
                return true;
            }

            var wanted = requested.Trim();
            return values.Any(value =>
                !string.IsNullOrWhiteSpace(value)
                && (string.Equals(value.Trim(), wanted, StringComparison.OrdinalIgnoreCase)
                    || value.Contains(wanted, StringComparison.OrdinalIgnoreCase)));
        }

        private static string? FirstNonEmpty(params string?[] values) =>
            values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));

        private static bool Contains(string? value, string term) => !string.IsNullOrWhiteSpace(value) && value.Contains(term, StringComparison.OrdinalIgnoreCase);

        private static SearchServiceItemDto ToServiceItem(ServiceOffering offering) => new()
        {
            Id = offering.Id,
            Title = offering.Title,
            Description = offering.Description,
            Category = offering.Category,
            Domain = offering.Domain,
            BasePrice = offering.BasePrice,
            PriceUnit = offering.PriceUnit,
            DeliveryDays = offering.PricingTiers.Count > 0
                ? offering.PricingTiers.Min(t => t.DeliveryDays)
                : null,
            PricingTiers = offering.PricingTiers
                .OrderBy(t => t.Price)
                .Select(t => new SearchPricingTierDto
                {
                    TierName = t.TierName,
                    Price = t.Price,
                    DeliveryDays = t.DeliveryDays,
                    Features = DeserializeTierFeatures(t.FeaturesJson)
                })
                .ToList()
        };

        private static List<string> DeserializeTierFeatures(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<string>();
            }

            try
            {
                return System.Text.Json.JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
            }
            catch
            {
                return new List<string>();
            }
        }

        private static SearchServiceItemDto ToServiceItem(ProviderListingItem listing) => new()
        {
            Id = listing.Id,
            Title = listing.Title,
            Description = listing.Description,
            Category = listing.Category,
            Domain = listing.Domain,
            BasePrice = listing.BasePrice,
            PriceUnit = listing.PriceUnit,
            DeliveryDays = listing.DeliveryDays > 0 ? listing.DeliveryDays : null
        };

        private static string BuildLabel(SearchProviderResultDto provider)
        {
            var name = string.Join(' ', new[] { provider.FirstName, provider.LastName }.Where(part => !string.IsNullOrWhiteSpace(part)));

            if (name.Length == 0)
            {
                name = provider.UserName ?? provider.UserId;
            }

            return string.IsNullOrWhiteSpace(provider.Category) ? $"{name} ({provider.Role})" : $"{name} — {provider.Category}";
        }

        private sealed class ProviderRow
        {
            public SetupPlatformMaster Platform { get; set; } = null!;
            public ApplicationUser User { get; set; } = null!;
            public UserProfile? Profile { get; set; }
        }
    }
}
