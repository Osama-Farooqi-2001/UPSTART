using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Entities.Providers;
using Upstart.Helpers;
using Upstart.Models.Platform;
using Upstart.Services.Search;

namespace Upstart.Services.Platform
{
    /// <summary>
    /// Marketing &amp; Courier package discovery and side-by-side comparison (max 3, same category).
    /// Vendors/products and mentors are intentionally excluded.
    /// </summary>
    public class ServiceDiscoveryService : IServiceDiscoveryService
    {
        private const int MaxCompare = 3;
        private const int MaxDiscover = 100;

        private readonly AppDbContext _context;
        private readonly IUniversalSearchEngine _search;

        public ServiceDiscoveryService(AppDbContext context, IUniversalSearchEngine search)
        {
            _context = context;
            _search = search;
        }

        public async Task<ServiceDiscoveryResultDto> DiscoverAsync(
            ServiceDiscoveryQuery query,
            CancellationToken cancellationToken = default)
        {
            query ??= new ServiceDiscoveryQuery();
            var take = Math.Clamp(query.Take <= 0 ? 60 : query.Take, 1, MaxDiscover);
            var skip = Math.Max(0, query.Skip);

            var typeFilter = string.IsNullOrWhiteSpace(query.ServiceType)
                             || query.ServiceType.Equals("all", StringComparison.OrdinalIgnoreCase)
                ? null
                : ServiceCompareCategories.Normalize(query.ServiceType);

            if (typeFilter != null && !ServiceCompareCategories.IsEligible(typeFilter))
            {
                throw new InvalidOperationException(
                    "Only Marketing and Courier services are available for discovery and price comparison.");
            }

            var packages = await LoadPublicPackagesAsync(typeFilter, cancellationToken);

            // Facets from the full category catalog so city dropdown stays useful while filtering.
            var cities = packages
                .SelectMany(p => SplitCsv(p.City).Concat(SplitCsv(GetSpec(p, "City"))))
                .Where(c => !string.IsNullOrWhiteSpace(c)
                            && !c.Equals("Not Specified", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(c => c)
                .Take(60)
                .ToList();

            packages = ApplyFilters(packages, query);
            packages = ApplySmartSearch(packages, query.Search);

            var categories = packages
                .Select(p => p.Category)
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c!.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(c => c)
                .ToList();

            var channels = packages
                .SelectMany(p => SplitCsv(GetSpec(p, "Channels") ?? GetSpec(p, "Marketing Channels")))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(c => c)
                .ToList();

            var coverage = packages
                .SelectMany(p => SplitCsv(GetSpec(p, "Coverage") ?? GetSpec(p, "Delivery Coverage") ?? p.City))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(c => c)
                .Take(40)
                .ToList();

            var page = packages.Skip(skip).Take(take).ToList();
            return new ServiceDiscoveryResultDto
            {
                ServiceType = typeFilter ?? "All",
                Total = packages.Count,
                Items = page,
                Categories = categories,
                Channels = channels,
                CoverageAreas = coverage,
                Cities = cities,
                NoResultsMessage = packages.Count == 0
                    ? "No matching results found. Try a city name, provider, or package keyword."
                    : null
            };
        }

        public async Task<ServicePackageCardDto?> GetPackageAsync(
            string packageKey,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(packageKey))
            {
                return null;
            }

            var all = await LoadPublicPackagesAsync(serviceType: null, cancellationToken);
            return all.FirstOrDefault(p =>
                string.Equals(p.PackageKey, packageKey.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public async Task<ServiceCompareResultDto> CompareAsync(
            ComparePackagesRequest request,
            CancellationToken cancellationToken = default)
        {
            request ??= new ComparePackagesRequest();
            var serviceType = ServiceCompareCategories.Normalize(request.ServiceType);
            if (!ServiceCompareCategories.IsEligible(serviceType))
            {
                throw new InvalidOperationException(
                    "Comparison is limited to Marketing or Courier packages. Mentors and marketplace products cannot be compared by price.");
            }

            var keys = (request.PackageKeys ?? [])
                .Where(k => !string.IsNullOrWhiteSpace(k))
                .Select(k => k.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (keys.Count == 0)
            {
                throw new InvalidOperationException("Select at least one package to compare.");
            }

            if (keys.Count > MaxCompare)
            {
                throw new InvalidOperationException(
                    $"You can compare at most {MaxCompare} packages at a time.");
            }

            var catalog = await LoadPublicPackagesAsync(serviceType, cancellationToken);
            var byKey = catalog.ToDictionary(p => p.PackageKey, StringComparer.OrdinalIgnoreCase);

            var selected = new List<ServicePackageCardDto>();
            foreach (var key in keys)
            {
                if (!byKey.TryGetValue(key, out var pkg))
                {
                    throw new InvalidOperationException(
                        $"Package '{key}' was not found, is inactive, or is not available for {serviceType} comparison.");
                }

                if (!string.Equals(pkg.ServiceType, serviceType, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        "Marketing and Courier packages cannot be mixed in one comparison.");
                }

                selected.Add(pkg);
            }

            var attributeKeys = BuildAttributeUnion(selected, serviceType);
            decimal? lowest = selected.Where(p => p.Price > 0).Select(p => (decimal?)p.Price).DefaultIfEmpty(null).Min();
            string? lowestKey = lowest == null
                ? null
                : selected.Where(p => p.Price == lowest.Value).Select(p => p.PackageKey).FirstOrDefault();

            var compared = selected.Select(pkg => new ComparedPackageDto
            {
                Package = pkg,
                Attributes = attributeKeys.Select(attr =>
                    MapAttribute(pkg, attr.Key, attr.Label, lowest, lowestKey)).ToList()
            }).ToList();

            var summaryParts = new List<string>();
            if (lowestKey != null)
            {
                var cheap = selected.First(p => p.PackageKey == lowestKey);
                summaryParts.Add(
                    $"Lowest listed price: {cheap.PackageName} at {cheap.Price:0.##} {cheap.Currency}.");
            }

            summaryParts.Add(
                "Price and inclusions are shown separately — the lowest price is not automatically the best fit.");

            return new ServiceCompareResultDto
            {
                ServiceType = serviceType,
                Packages = compared,
                AttributeLabels = attributeKeys.Select(a => a.Label).ToList(),
                LowestPricePackageKey = lowestKey,
                Summary = string.Join(" ", summaryParts)
            };
        }

        private async Task<List<ServicePackageCardDto>> LoadPublicPackagesAsync(
            string? serviceType,
            CancellationToken cancellationToken)
        {
            var roles = new List<string>();
            if (serviceType == null
                || serviceType.Equals(ServiceCompareCategories.Marketing, StringComparison.OrdinalIgnoreCase))
            {
                roles.Add(AppRoles.Marketing);
            }

            if (serviceType == null
                || serviceType.Equals(ServiceCompareCategories.Courier, StringComparison.OrdinalIgnoreCase))
            {
                roles.Add(AppRoles.Courier);
            }

            var offerings = await _context.ServiceOfferings.AsNoTracking()
                .Include(o => o.PricingTiers)
                .Where(o =>
                    o.IsActive
                    && !o.SavedAsDraft
                    && roles.Contains(o.Role)
                    && (o.BasePrice > 0 || o.PricingTiers.Any()))
                .ToListAsync(cancellationToken);

            var offeringUserIds = offerings.Select(o => o.UserId).Distinct().ToList();

            var marketing = await _context.SetupMarketingMaster.AsNoTracking()
                .Where(m => m.IsActive && m.IsSearchable)
                .ToListAsync(cancellationToken);

            var couriers = await _context.SetupCouriorMaster.AsNoTracking()
                .Where(c => c.IsActive && c.IsSearchable)
                .ToListAsync(cancellationToken);

            var marketingById = marketing.ToDictionary(m => m.UserId, StringComparer.OrdinalIgnoreCase);
            var courierById = couriers.ToDictionary(c => c.UserId, StringComparer.OrdinalIgnoreCase);

            // Prefer verified masters when present for a role; still include searchable actives.
            var userIds = offeringUserIds
                .Concat(marketing.Select(m => m.UserId))
                .Concat(couriers.Select(c => c.UserId))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var users = await _context.Users.AsNoTracking()
                .Where(u => userIds.Contains(u.Id) && u.IsActive)
                .ToDictionaryAsync(u => u.Id, cancellationToken);

            var profiles = await _context.UserProfiles.AsNoTracking()
                .Where(p => userIds.Contains(p.UserId))
                .ToDictionaryAsync(p => p.UserId, cancellationToken);

            var packages = new List<ServicePackageCardDto>();

            foreach (var offering in offerings)
            {
                if (!users.ContainsKey(offering.UserId))
                {
                    continue;
                }

                var role = RoleNormalizer.Normalize(offering.Role);
                var service = role.Equals(AppRoles.Marketing, StringComparison.OrdinalIgnoreCase)
                    ? ServiceCompareCategories.Marketing
                    : role.Equals(AppRoles.Courier, StringComparison.OrdinalIgnoreCase)
                        ? ServiceCompareCategories.Courier
                        : null;
                if (service == null)
                {
                    continue;
                }

                marketingById.TryGetValue(offering.UserId, out var m);
                courierById.TryGetValue(offering.UserId, out var c);
                profiles.TryGetValue(offering.UserId, out var profile);
                var providerName = ResolveProviderName(users[offering.UserId], m, c);
                var image = profile?.ProfileImageUrl ?? m?.ProfileImageUrl ?? c?.ProfileImageUrl;

                var tiers = offering.PricingTiers.OrderBy(t => t.Price).ToList();
                if (tiers.Count == 0)
                {
                    packages.Add(MapOfferingPackage(
                        offering,
                        tier: null,
                        service,
                        providerName,
                        image,
                        m,
                        c));
                }
                else
                {
                    foreach (var tier in tiers)
                    {
                        packages.Add(MapOfferingPackage(
                            offering,
                            tier,
                            service,
                            providerName,
                            image,
                            m,
                            c));
                    }
                }
            }

            // Listings JSON fallback for providers without published PLATFORM_SERVICE_OFFERINGS rows.
            var offeringProviderIds = offerings.Select(o => o.UserId).ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (serviceType == null
                || serviceType.Equals(ServiceCompareCategories.Marketing, StringComparison.OrdinalIgnoreCase))
            {
                foreach (var m in marketing)
                {
                    if (!users.ContainsKey(m.UserId) || offeringProviderIds.Contains(m.UserId))
                    {
                        continue;
                    }

                    profiles.TryGetValue(m.UserId, out var profile);
                    var name = string.IsNullOrWhiteSpace(m.AgencyName)
                        ? ResolveUserDisplay(users[m.UserId])
                        : m.AgencyName;
                    foreach (var listing in ProviderListingsJson.Parse(m.ListingsJson).Where(l => l.IsActive))
                    {
                        packages.Add(MapListingPackage(
                            ServiceCompareCategories.Marketing,
                            m.UserId,
                            name,
                            profile?.ProfileImageUrl ?? m.ProfileImageUrl,
                            listing,
                            m,
                            courier: null));
                    }
                }
            }

            if (serviceType == null
                || serviceType.Equals(ServiceCompareCategories.Courier, StringComparison.OrdinalIgnoreCase))
            {
                foreach (var c in couriers)
                {
                    if (!users.ContainsKey(c.UserId) || offeringProviderIds.Contains(c.UserId))
                    {
                        continue;
                    }

                    profiles.TryGetValue(c.UserId, out var profile);
                    var name = string.IsNullOrWhiteSpace(c.BusinessName)
                        ? ResolveUserDisplay(users[c.UserId])
                        : c.BusinessName;
                    foreach (var listing in ProviderListingsJson.Parse(c.ListingsJson).Where(l => l.IsActive))
                    {
                        packages.Add(MapListingPackage(
                            ServiceCompareCategories.Courier,
                            c.UserId,
                            name,
                            profile?.ProfileImageUrl ?? c.ProfileImageUrl,
                            listing,
                            marketing: null,
                            c));
                    }
                }
            }

            return packages
                .GroupBy(p => p.PackageKey, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .OrderBy(p => p.Price <= 0 ? decimal.MaxValue : p.Price)
                .ThenBy(p => p.PackageName)
                .ToList();
        }

        private static ServicePackageCardDto MapOfferingPackage(
            ServiceOffering offering,
            ServicePricingTier? tier,
            string serviceType,
            string providerName,
            string? image,
            SetupMarketingMaster? marketing,
            SetupCouriorMaster? courier)
        {
            var price = tier?.Price > 0 ? tier.Price : offering.BasePrice;
            var features = DeserializeFeatures(tier?.FeaturesJson);
            if (features.Count == 0 && !string.IsNullOrWhiteSpace(tier?.Description))
            {
                features.Add(tier.Description.Trim());
            }

            if (features.Count == 0 && !string.IsNullOrWhiteSpace(offering.Description))
            {
                features.Add(Truncate(offering.Description, 120)!);
            }

            var deliveryDays = tier?.DeliveryDays > 0
                ? tier.DeliveryDays
                : (int?)null;

            var key = tier != null ? $"tier:{tier.Id}" : $"offering:{offering.Id}";
            var packageName = tier != null && !string.IsNullOrWhiteSpace(tier.TierName)
                ? $"{offering.Title} — {tier.TierName}"
                : offering.Title;

            var specs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Package Name"] = packageName,
                ["Price"] = price > 0 ? $"{price:0.##} PKR" : "Not Specified",
                ["Price Unit"] = string.IsNullOrWhiteSpace(offering.PriceUnit) ? "Not Specified" : offering.PriceUnit,
                ["Category"] = string.IsNullOrWhiteSpace(offering.Category) ? "Not Specified" : offering.Category,
                ["Domain"] = string.IsNullOrWhiteSpace(offering.Domain) ? "Not Specified" : offering.Domain
            };

            if (deliveryDays.HasValue)
            {
                specs[serviceType == ServiceCompareCategories.Courier ? "Estimated Delivery Time" : "Campaign Duration"] =
                    deliveryDays.Value == 1 ? "1 day" : $"{deliveryDays.Value} days";
            }
            else
            {
                specs[serviceType == ServiceCompareCategories.Courier ? "Estimated Delivery Time" : "Campaign Duration"] =
                    "Not Specified";
            }

            if (features.Count > 0)
            {
                specs["Deliverables"] = string.Join("; ", features.Take(8));
                specs["Number of Deliverables"] = features.Count.ToString();
            }
            else
            {
                specs["Deliverables"] = "Not Specified";
                specs["Number of Deliverables"] = "Not Specified";
            }

            EnrichMarketingSpecs(specs, marketing, features);
            EnrichCourierSpecs(specs, courier);
            var city = ResolveCity(marketing, courier);
            if (!string.IsNullOrWhiteSpace(city))
            {
                specs["City"] = city;
            }

            return new ServicePackageCardDto
            {
                PackageKey = key,
                ServiceType = serviceType,
                ProviderUserId = offering.UserId,
                ProviderName = providerName,
                ProviderImageUrl = image,
                PackageName = packageName,
                ShortDescription = Truncate(
                    string.IsNullOrWhiteSpace(tier?.Description) ? offering.Description : tier!.Description,
                    180),
                Price = price,
                PriceUnit = offering.PriceUnit,
                Category = offering.Category,
                City = city,
                Highlights = features.Take(5).ToList(),
                Specs = specs,
                AverageRating = marketing?.AverageRating ?? courier?.AverageRating,
                ReviewCount = marketing?.ReviewCount ?? courier?.ReviewCount
            };
        }

        private static ServicePackageCardDto MapListingPackage(
            string serviceType,
            string providerUserId,
            string providerName,
            string? image,
            ProviderListingItem listing,
            SetupMarketingMaster? marketing,
            SetupCouriorMaster? courier)
        {
            var features = SplitCsv(listing.SearchTags).ToList();
            if (features.Count == 0 && !string.IsNullOrWhiteSpace(listing.Description))
            {
                features.Add(Truncate(listing.Description, 100)!);
            }

            var specs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Package Name"] = listing.Title,
                ["Price"] = listing.BasePrice > 0 ? $"{listing.BasePrice:0.##} PKR" : "Not Specified",
                ["Price Unit"] = string.IsNullOrWhiteSpace(listing.PriceUnit) ? "Not Specified" : listing.PriceUnit,
                ["Category"] = string.IsNullOrWhiteSpace(listing.Category) ? "Not Specified" : listing.Category,
                ["Domain"] = string.IsNullOrWhiteSpace(listing.Domain) ? "Not Specified" : listing.Domain
            };

            if (listing.DeliveryDays > 0)
            {
                specs[serviceType == ServiceCompareCategories.Courier ? "Estimated Delivery Time" : "Campaign Duration"] =
                    listing.DeliveryDays == 1 ? "1 day" : $"{listing.DeliveryDays} days";
            }
            else
            {
                specs[serviceType == ServiceCompareCategories.Courier ? "Estimated Delivery Time" : "Campaign Duration"] =
                    "Not Specified";
            }

            specs["Deliverables"] = features.Count > 0 ? string.Join("; ", features.Take(8)) : "Not Specified";
            specs["Number of Deliverables"] = features.Count > 0 ? features.Count.ToString() : "Not Specified";

            EnrichMarketingSpecs(specs, marketing, features);
            EnrichCourierSpecs(specs, courier);
            var city = ResolveCity(marketing, courier);
            if (!string.IsNullOrWhiteSpace(city))
            {
                specs["City"] = city;
            }

            return new ServicePackageCardDto
            {
                PackageKey = $"listing:{providerUserId}:{listing.Id}",
                ServiceType = serviceType,
                ProviderUserId = providerUserId,
                ProviderName = providerName,
                ProviderImageUrl = image,
                PackageName = listing.Title,
                ShortDescription = Truncate(listing.Description, 180),
                Price = listing.BasePrice,
                PriceUnit = listing.PriceUnit,
                Category = listing.Category,
                City = city,
                Highlights = features.Take(5).ToList(),
                Specs = specs,
                AverageRating = marketing?.AverageRating ?? courier?.AverageRating,
                ReviewCount = marketing?.ReviewCount ?? courier?.ReviewCount
            };
        }

        private static void EnrichMarketingSpecs(
            Dictionary<string, string> specs,
            SetupMarketingMaster? marketing,
            List<string> features)
        {
            if (marketing == null)
            {
                return;
            }

            specs["Marketing Channels"] = string.IsNullOrWhiteSpace(marketing.MarketingChannels)
                ? "Not Specified"
                : marketing.MarketingChannels!;
            specs["Channels"] = specs["Marketing Channels"];
            specs["Campaign Types"] = string.IsNullOrWhiteSpace(marketing.CampaignTypes)
                ? "Not Specified"
                : marketing.CampaignTypes!;
            specs["Target Industries"] = string.IsNullOrWhiteSpace(marketing.TargetIndustries)
                ? "Not Specified"
                : marketing.TargetIndustries!;
            specs["City"] = string.IsNullOrWhiteSpace(marketing.City) ? "Not Specified" : marketing.City!;

            InferFeatureFlags(specs, features, new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                ["SEO Services"] = ["seo", "search engine"],
                ["Social Media Management"] = ["social media", "smm", "instagram", "facebook", "linkedin"],
                ["Content Creation"] = ["content", "copywriting", "blog", "creative"],
                ["Advertising Management"] = ["ads", "advertising", "ppc", "paid media", "campaign"],
                ["Reporting and Analytics"] = ["report", "analytics", "dashboard", "insights"]
            });
        }

        private static void EnrichCourierSpecs(Dictionary<string, string> specs, SetupCouriorMaster? courier)
        {
            if (courier == null)
            {
                return;
            }

            var coverage = string.Join(", ", new[] { courier.CoverageCities, courier.CoverageAreas, courier.City }
                .Where(s => !string.IsNullOrWhiteSpace(s)));
            specs["Delivery Coverage"] = string.IsNullOrWhiteSpace(coverage) ? "Not Specified" : coverage;
            specs["Coverage"] = specs["Delivery Coverage"];
            specs["City"] = string.IsNullOrWhiteSpace(courier.City) ? "Not Specified" : courier.City!;
            specs["Vehicle Type"] = string.IsNullOrWhiteSpace(courier.VehicleType)
                ? "Not Specified"
                : courier.VehicleType!;
            specs["Max Weight (kg)"] = courier.MaxWeightKg.HasValue
                ? courier.MaxWeightKg.Value.ToString("0.##")
                : "Not Specified";
            specs["Express / Same-Day Delivery"] = courier.SameDayAvailable ? "Included" : "Not Available";
            specs["Domestic Delivery"] = string.IsNullOrWhiteSpace(courier.Country)
                                         || courier.Country.Contains("Pakistan", StringComparison.OrdinalIgnoreCase)
                ? "Included"
                : "Not Specified";
            specs["International Delivery"] =
                (!string.IsNullOrWhiteSpace(courier.CoverageCities)
                 && courier.CoverageCities.Contains("international", StringComparison.OrdinalIgnoreCase))
                || (!string.IsNullOrWhiteSpace(courier.SearchKeywords)
                    && courier.SearchKeywords.Contains("international", StringComparison.OrdinalIgnoreCase))
                    ? "Included"
                    : "Not Specified";
            specs["Cash on Delivery Support"] =
                (!string.IsNullOrWhiteSpace(courier.SearchKeywords)
                 && (courier.SearchKeywords.Contains("cod", StringComparison.OrdinalIgnoreCase)
                     || courier.SearchKeywords.Contains("cash on delivery", StringComparison.OrdinalIgnoreCase)))
                    ? "Included"
                    : "Not Specified";
            specs["Tracking Availability"] =
                (!string.IsNullOrWhiteSpace(courier.SearchKeywords)
                 && courier.SearchKeywords.Contains("track", StringComparison.OrdinalIgnoreCase))
                    ? "Included"
                    : "Not Specified";
            specs["Pickup Availability"] =
                (!string.IsNullOrWhiteSpace(courier.SearchKeywords)
                 && courier.SearchKeywords.Contains("pickup", StringComparison.OrdinalIgnoreCase))
                    ? "Included"
                    : "Not Specified";
        }

        private static void InferFeatureFlags(
            Dictionary<string, string> specs,
            List<string> features,
            Dictionary<string, string[]> rules)
        {
            var blob = string.Join(' ', features).ToLowerInvariant();
            foreach (var (label, needles) in rules)
            {
                if (needles.Any(n => blob.Contains(n, StringComparison.Ordinal)))
                {
                    specs[label] = "Included";
                }
                else if (!specs.ContainsKey(label))
                {
                    specs[label] = "Not Specified";
                }
            }
        }

        private List<ServicePackageCardDto> ApplySmartSearch(List<ServicePackageCardDto> packages, string? search)
        {
            var normalized = _search.Normalize(search);
            if (!normalized.HasQuery)
            {
                return packages;
            }

            var docs = packages.Select(p =>
            {
                var location = string.Join(' ', new[]
                    {
                        p.City,
                        GetSpec(p, "City"),
                        GetSpec(p, "Coverage"),
                        GetSpec(p, "Delivery Coverage")
                    }.Where(s => !string.IsNullOrWhiteSpace(s)
                                 && !s.Equals("Not Specified", StringComparison.OrdinalIgnoreCase)));

                return new SearchableDocument
                {
                    EntityType = SearchEntityTypes.Service,
                    Id = p.PackageKey,
                    Title = p.PackageName,
                    Subtitle = p.ProviderName,
                    Description = string.Join(' ', new[] { p.ShortDescription, string.Join(' ', p.Highlights) }
                        .Where(s => !string.IsNullOrWhiteSpace(s))),
                    Category = p.Category,
                    Location = location,
                    Keywords = string.Join(' ', new[]
                        {
                            p.ProviderName,
                            p.Category,
                            p.ServiceType,
                            location,
                            string.Join(' ', p.Specs.Select(kv => $"{kv.Key} {kv.Value}"))
                        }.Where(s => !string.IsNullOrWhiteSpace(s))),
                    Tags = location,
                    Attributes = $"{p.ServiceType} {p.ProviderName} {location}"
                };
            }).ToList();

            var ranked = _search.RankDocuments(docs, search);
            var order = ranked.Select((h, i) => (h.Document.Id, i))
                .ToDictionary(x => x.Id, x => x.i, StringComparer.OrdinalIgnoreCase);
            return packages
                .Where(p => order.ContainsKey(p.PackageKey))
                .OrderBy(p => order[p.PackageKey])
                .ToList();
        }

        private static List<ServicePackageCardDto> ApplyFilters(
            List<ServicePackageCardDto> packages,
            ServiceDiscoveryQuery query)
        {
            IEnumerable<ServicePackageCardDto> q = packages;

            if (query.MinPrice is decimal min)
            {
                q = q.Where(p => p.Price >= min);
            }

            if (query.MaxPrice is decimal max && max > 0)
            {
                q = q.Where(p => p.Price > 0 && p.Price <= max);
            }

            if (!string.IsNullOrWhiteSpace(query.Category))
            {
                var cat = query.Category.Trim();
                q = q.Where(p =>
                    Contains(p.Category, cat)
                    || Contains(GetSpec(p, "Category"), cat)
                    || Contains(GetSpec(p, "Campaign Types"), cat));
            }

            if (!string.IsNullOrWhiteSpace(query.Channel))
            {
                var ch = query.Channel.Trim();
                q = q.Where(p =>
                    Contains(GetSpec(p, "Channels"), ch)
                    || Contains(GetSpec(p, "Marketing Channels"), ch)
                    || Contains(GetSpec(p, "Domain"), ch));
            }

            if (!string.IsNullOrWhiteSpace(query.City))
            {
                var city = query.City.Trim();
                q = q.Where(p =>
                    Contains(p.City, city)
                    || Contains(GetSpec(p, "City"), city)
                    || Contains(GetSpec(p, "Coverage"), city)
                    || Contains(GetSpec(p, "Delivery Coverage"), city));
            }

            if (!string.IsNullOrWhiteSpace(query.Coverage))
            {
                var cov = query.Coverage.Trim();
                q = q.Where(p =>
                    Contains(p.City, cov)
                    || Contains(GetSpec(p, "City"), cov)
                    || Contains(GetSpec(p, "Coverage"), cov)
                    || Contains(GetSpec(p, "Delivery Coverage"), cov));
            }

            if (!string.IsNullOrWhiteSpace(query.DeliveryType))
            {
                var dt = query.DeliveryType.Trim();
                q = q.Where(p =>
                    Contains(GetSpec(p, "Express / Same-Day Delivery"), dt)
                    || Contains(GetSpec(p, "Vehicle Type"), dt)
                    || Contains(GetSpec(p, "Estimated Delivery Time"), dt));
            }

            if (query.SameDayOnly == true)
            {
                q = q.Where(p =>
                    string.Equals(GetSpec(p, "Express / Same-Day Delivery"), "Included", StringComparison.OrdinalIgnoreCase));
            }

            if (query.MaxDeliveryDays is int days and > 0)
            {
                q = q.Where(p =>
                {
                    var raw = GetSpec(p, "Estimated Delivery Time") ?? GetSpec(p, "Campaign Duration");
                    if (string.IsNullOrWhiteSpace(raw) || raw.Equals("Not Specified", StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }

                    var digits = new string(raw.Where(char.IsDigit).ToArray());
                    return int.TryParse(digits, out var n) && n > 0 && n <= days;
                });
            }

            return q.ToList();
        }

        private static List<(string Key, string Label)> BuildAttributeUnion(
            List<ServicePackageCardDto> packages,
            string serviceType)
        {
            var preferred = serviceType.Equals(ServiceCompareCategories.Courier, StringComparison.OrdinalIgnoreCase)
                ? new[]
                {
                    "Provider Name", "Package Name", "Price", "City", "Estimated Delivery Time", "Delivery Coverage",
                    "Domestic Delivery", "International Delivery", "Express / Same-Day Delivery",
                    "Cash on Delivery Support", "Tracking Availability", "Pickup Availability",
                    "Vehicle Type", "Max Weight (kg)", "Deliverables"
                }
                : new[]
                {
                    "Provider Name", "Package Name", "Price", "City", "Campaign Duration", "Marketing Channels",
                    "Campaign Types", "SEO Services", "Social Media Management", "Content Creation",
                    "Advertising Management", "Number of Deliverables", "Reporting and Analytics",
                    "Category", "Deliverables"
                };

            var keys = new List<(string Key, string Label)>();
            foreach (var label in preferred)
            {
                keys.Add((label, label));
            }

            foreach (var pkg in packages)
            {
                foreach (var key in pkg.Specs.Keys)
                {
                    if (keys.All(k => !k.Key.Equals(key, StringComparison.OrdinalIgnoreCase)))
                    {
                        keys.Add((key, key));
                    }
                }
            }

            return keys;
        }

        private static ComparisonAttributeDto MapAttribute(
            ServicePackageCardDto pkg,
            string key,
            string label,
            decimal? lowestPrice,
            string? lowestKey)
        {
            if (key.Equals("Provider Name", StringComparison.OrdinalIgnoreCase))
            {
                return new ComparisonAttributeDto
                {
                    Key = key,
                    Label = label,
                    Status = "Value",
                    DisplayValue = pkg.ProviderName
                };
            }

            if (key.Equals("Price", StringComparison.OrdinalIgnoreCase))
            {
                var isLowest = lowestKey != null
                               && string.Equals(pkg.PackageKey, lowestKey, StringComparison.OrdinalIgnoreCase);
                return new ComparisonAttributeDto
                {
                    Key = key,
                    Label = label,
                    Status = pkg.Price > 0 ? "Value" : "NotSpecified",
                    DisplayValue = pkg.Price > 0 ? $"{pkg.Price:0.##} {pkg.Currency}" : "Not Specified",
                    IsPrice = true,
                    IsLowestPrice = isLowest
                };
            }

            if (!pkg.Specs.TryGetValue(key, out var value) || string.IsNullOrWhiteSpace(value))
            {
                return new ComparisonAttributeDto
                {
                    Key = key,
                    Label = label,
                    Status = "NotSpecified",
                    DisplayValue = "Not Specified"
                };
            }

            var status = value switch
            {
                var v when v.Equals("Included", StringComparison.OrdinalIgnoreCase) => "Included",
                var v when v.Equals("Not Included", StringComparison.OrdinalIgnoreCase)
                           || v.Equals("NotIncluded", StringComparison.OrdinalIgnoreCase) => "NotIncluded",
                var v when v.Equals("Not Available", StringComparison.OrdinalIgnoreCase)
                           || v.Equals("NotAvailable", StringComparison.OrdinalIgnoreCase) => "NotAvailable",
                var v when v.Equals("Not Specified", StringComparison.OrdinalIgnoreCase)
                           || v.Equals("NotSpecified", StringComparison.OrdinalIgnoreCase) => "NotSpecified",
                _ => "Value"
            };

            return new ComparisonAttributeDto
            {
                Key = key,
                Label = label,
                Status = status,
                DisplayValue = value
            };
        }

        private static string? ResolveCity(SetupMarketingMaster? marketing, SetupCouriorMaster? courier)
        {
            if (!string.IsNullOrWhiteSpace(marketing?.City))
            {
                return marketing.City.Trim();
            }

            if (!string.IsNullOrWhiteSpace(courier?.City))
            {
                return courier.City.Trim();
            }

            // Fall back to first coverage city when base city is empty.
            var coverage = SplitCsv(courier?.CoverageCities).FirstOrDefault();
            return string.IsNullOrWhiteSpace(coverage) ? null : coverage;
        }

        private static string ResolveProviderName(
            ApplicationUser user,
            SetupMarketingMaster? marketing,
            SetupCouriorMaster? courier)
        {
            if (!string.IsNullOrWhiteSpace(marketing?.AgencyName))
            {
                return marketing.AgencyName;
            }

            if (!string.IsNullOrWhiteSpace(courier?.BusinessName))
            {
                return courier.BusinessName;
            }

            return ResolveUserDisplay(user);
        }

        private static string ResolveUserDisplay(ApplicationUser user)
        {
            var name = string.Join(' ', new[] { user.FirstName, user.MiddleName, user.LastName }
                .Where(p => !string.IsNullOrWhiteSpace(p))).Trim();
            return name.Length > 0 ? name : (user.UserName ?? user.Email ?? user.Id);
        }

        private static string? GetSpec(ServicePackageCardDto pkg, string key) =>
            pkg.Specs.TryGetValue(key, out var v) ? v : null;

        private static bool Contains(string? hay, string needle) =>
            !string.IsNullOrWhiteSpace(hay)
            && hay.Contains(needle, StringComparison.OrdinalIgnoreCase);

        private static IEnumerable<string> SplitCsv(string? raw) =>
            string.IsNullOrWhiteSpace(raw)
                ? Array.Empty<string>()
                : raw.Split([',', ';', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        private static List<string> DeserializeFeatures(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return [];
            }

            try
            {
                return JsonSerializer.Deserialize<List<string>>(json)
                       ?.Where(s => !string.IsNullOrWhiteSpace(s))
                       .Select(s => s.Trim())
                       .ToList()
                       ?? [];
            }
            catch
            {
                return [];
            }
        }

        private static string? Truncate(string? value, int max)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            value = value.Trim();
            return value.Length <= max ? value : value[..(max - 1)] + "…";
        }
    }
}
