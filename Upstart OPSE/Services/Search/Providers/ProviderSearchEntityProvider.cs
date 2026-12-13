using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Entities.Providers;
using Upstart.Helpers;
using Upstart.Models;
using Upstart.Services.Auth;

namespace Upstart.Services.Search.Providers
{
    public sealed class ProviderSearchEntityProvider : ISearchEntityProvider
    {
        private readonly AppDbContext _context;
        private readonly IRoleService _roleService;

        public ProviderSearchEntityProvider(AppDbContext context, IRoleService roleService)
        {
            _context = context;
            _roleService = roleService;
        }

        public IReadOnlyCollection<string> EntityTypes { get; } =
        [
            SearchEntityTypes.Provider,
            SearchEntityTypes.Vendor,
            SearchEntityTypes.Mentor,
            SearchEntityTypes.Marketing,
            SearchEntityTypes.Courier,
            SearchEntityTypes.Service
        ];

        public async Task<IReadOnlyList<SearchableDocument>> LoadCandidatesAsync(
            SmartSearchRequest request,
            NormalizedSearchQuery query,
            int maxCandidates,
            CancellationToken cancellationToken = default)
        {
            var roles = ResolveRoles(request);
            if (roles.Count == 0)
            {
                return Array.Empty<SearchableDocument>();
            }

            var rows = await (
                from p in _context.SetupPlatformMaster.AsNoTracking()
                where roles.Contains(p.RoleName)
                join u in _context.Users.AsNoTracking() on p.UserId equals u.Id
                where u.IsActive
                join prof in _context.UserProfiles.AsNoTracking() on p.UserId equals prof.UserId into profiles
                from prof in profiles.DefaultIfEmpty()
                select new { Platform = p, User = u, Profile = prof })
                .Take(maxCandidates * 2)
                .ToListAsync(cancellationToken);

            rows = rows
                .Where(r =>
                    !_roleService.IsConfiguredSuperAdmin(r.User.UserName)
                    && !_roleService.IsConfiguredSuperAdmin(r.User.Email)
                    && !_roleService.IsConfiguredSuperAdmin(r.User.Id)
                    && ServiceProviderRoles.All.Contains(
                        RoleNormalizer.Normalize(r.Platform.RoleName),
                        StringComparer.OrdinalIgnoreCase))
                .ToList();

            var userIds = rows.Select(r => r.Platform.UserId).Distinct().ToList();
            if (userIds.Count == 0)
            {
                return Array.Empty<SearchableDocument>();
            }

            var offerings = await _context.ServiceOfferings.AsNoTracking()
                .Where(o => userIds.Contains(o.UserId) && (o.IsActive || o.BasePrice > 0))
                .ToListAsync(cancellationToken);
            var offeringsByUser = offerings.GroupBy(o => o.UserId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var mentorMeta = await _context.SetupMentorMaster.AsNoTracking()
                .Where(m => userIds.Contains(m.UserId) && m.IsActive)
                .ToDictionaryAsync(m => m.UserId, cancellationToken);
            var vendorMeta = await _context.SetupVendorMaster.AsNoTracking()
                .Where(m => userIds.Contains(m.UserId) && m.IsActive)
                .ToDictionaryAsync(m => m.UserId, cancellationToken);
            var marketingMeta = await _context.SetupMarketingMaster.AsNoTracking()
                .Where(m => userIds.Contains(m.UserId) && m.IsActive)
                .ToDictionaryAsync(m => m.UserId, cancellationToken);
            var courierMeta = await _context.SetupCouriorMaster.AsNoTracking()
                .Where(m => userIds.Contains(m.UserId) && m.IsActive)
                .ToDictionaryAsync(m => m.UserId, cancellationToken);

            var docs = new List<SearchableDocument>();

            foreach (var row in rows)
            {
                var role = RoleNormalizer.Normalize(row.Platform.RoleName);
                var searchable = IsSearchable(role, row.Platform.UserId, mentorMeta, vendorMeta, marketingMeta, courierMeta);
                if (!request.IncludeInactive && !searchable)
                {
                    continue;
                }

                offeringsByUser.TryGetValue(row.Platform.UserId, out var services);
                services ??= [];

                var master = ResolveMaster(role, row.Platform.UserId, mentorMeta, vendorMeta, marketingMeta, courierMeta);

                var categoryValues = services.Select(s => s.Category)
                    .Append(master.PrimaryCategory)
                    .Append(row.Profile?.Category);
                var domainValues = services.Select(s => s.Domain)
                    .Append(master.PrimaryDomain)
                    .Append(row.Profile?.Domain);

                if (!MatchesFilter(request.Category, categoryValues))
                {
                    continue;
                }

                if (!MatchesFilter(request.Domain, domainValues))
                {
                    continue;
                }

                var personName = SearchDocumentFactory.PersonName(
                    row.User.FirstName,
                    row.User.MiddleName,
                    row.User.LastName,
                    row.User.UserName,
                    row.User.Email,
                    row.Platform.UserId);
                var displayName = SearchDocumentFactory.PreferredDisplayName(master, personName);

                var serviceBlob = string.Join(' ', services.Select(s =>
                    $"{s.Title} {s.Description} {s.Category} {s.Domain}"));
                var location = SearchDocumentFactory.BuildLocation(master, row.User.Address, row.User.Address2);
                var keywords = SearchDocumentFactory.BuildKeywords(
                    master,
                    row.Profile?.Domain,
                    row.User.UserName,
                    null,
                    role,
                    row.User.MiddleName,
                    row.User.Address,
                    row.User.Address2);
                var category = FirstNonEmpty(
                    row.Profile?.Category,
                    master.PrimaryCategory,
                    services.Select(s => s.Category).FirstOrDefault(c => !string.IsNullOrWhiteSpace(c)));

                var entityType = RoleToEntityType(role);
                var providerDoc = new SearchableDocument
                {
                    EntityType = entityType,
                    Id = row.Platform.UserId,
                    Title = displayName,
                    Subtitle = SearchDocumentFactory.Join(row.User.UserName, personName),
                    Description = SearchDocumentFactory.Join(row.Profile?.Bio, master.About, serviceBlob),
                    Category = category,
                    Keywords = keywords,
                    Tags = master.ProductTypes,
                    Location = location,
                    Attributes = SearchDocumentFactory.Join(
                        role,
                        personName,
                        row.User.FirstName,
                        row.User.LastName,
                        master.PrimaryDomain,
                        master.Coverage,
                        master.City),
                    IsAvailable = true,
                    ImageUrl = row.Profile?.ProfileImageUrl ?? master.ImageUrl,
                    NavigateHint = $"/providers/{row.Platform.UserId}",
                    Payload = new { UserId = row.Platform.UserId, Role = role }
                };

                if (query.HasQuery
                    && !SearchDocumentFactory.MatchesTokenGate(
                        query,
                        providerDoc.Title,
                        providerDoc.Subtitle,
                        providerDoc.Description,
                        providerDoc.Category,
                        providerDoc.Keywords,
                        providerDoc.Tags,
                        providerDoc.Location,
                        providerDoc.Attributes))
                {
                    // Still allow services under this provider to match independently below.
                }
                else
                {
                    docs.Add(providerDoc);
                }

                foreach (var svc in services.Take(15))
                {
                    var svcDoc = new SearchableDocument
                    {
                        EntityType = SearchEntityTypes.Service,
                        Id = $"svc-{svc.Id}",
                        Title = svc.Title,
                        Subtitle = displayName,
                        Description = svc.Description,
                        Category = FirstNonEmpty(svc.Category, category),
                        Keywords = SearchDocumentFactory.Join(
                            svc.Domain,
                            master.PrimaryDomain,
                            master.City,
                            master.DisplayOrBusinessName,
                            personName),
                        Location = location,
                        Attributes = SearchDocumentFactory.Join(role, master.City, personName),
                        IsAvailable = svc.IsActive,
                        ImageUrl = row.Profile?.ProfileImageUrl ?? master.ImageUrl,
                        NavigateHint = $"/providers/{row.Platform.UserId}?serviceId={svc.Id}",
                        Payload = svc
                    };

                    if (!query.HasQuery
                        || SearchDocumentFactory.MatchesTokenGate(
                            query,
                            svcDoc.Title,
                            svcDoc.Subtitle,
                            svcDoc.Description,
                            svcDoc.Category,
                            svcDoc.Keywords,
                            svcDoc.Location,
                            svcDoc.Attributes))
                    {
                        docs.Add(svcDoc);
                    }
                }
            }

            return docs.Take(maxCandidates).ToList();
        }

        private static SearchDocumentFactory.MasterSearchFields ResolveMaster(
            string role,
            string userId,
            IReadOnlyDictionary<string, SetupMentorMaster> mentors,
            IReadOnlyDictionary<string, SetupVendorMaster> vendors,
            IReadOnlyDictionary<string, SetupMarketingMaster> marketing,
            IReadOnlyDictionary<string, SetupCouriorMaster> couriers)
        {
            if (role.Equals(AppRoles.Mentor, StringComparison.OrdinalIgnoreCase)
                && mentors.TryGetValue(userId, out var mentor))
            {
                return SearchDocumentFactory.FromMentor(mentor);
            }

            if (role.Equals(AppRoles.Vendor, StringComparison.OrdinalIgnoreCase)
                && vendors.TryGetValue(userId, out var vendor))
            {
                return SearchDocumentFactory.FromVendor(vendor);
            }

            if (role.Equals(AppRoles.Marketing, StringComparison.OrdinalIgnoreCase)
                && marketing.TryGetValue(userId, out var agency))
            {
                return SearchDocumentFactory.FromMarketing(agency);
            }

            if (role.Equals(AppRoles.Courier, StringComparison.OrdinalIgnoreCase)
                && couriers.TryGetValue(userId, out var courier))
            {
                return SearchDocumentFactory.FromCourier(courier);
            }

            return SearchDocumentFactory.FromMentor(null);
        }

        private static bool IsSearchable(
            string role,
            string userId,
            IReadOnlyDictionary<string, SetupMentorMaster> mentors,
            IReadOnlyDictionary<string, SetupVendorMaster> vendors,
            IReadOnlyDictionary<string, SetupMarketingMaster> marketing,
            IReadOnlyDictionary<string, SetupCouriorMaster> couriers)
        {
            if (role.Equals(AppRoles.Mentor, StringComparison.OrdinalIgnoreCase))
            {
                return mentors.TryGetValue(userId, out var m) && m.IsSearchable;
            }

            if (role.Equals(AppRoles.Vendor, StringComparison.OrdinalIgnoreCase))
            {
                return vendors.TryGetValue(userId, out var m) && m.IsSearchable;
            }

            if (role.Equals(AppRoles.Marketing, StringComparison.OrdinalIgnoreCase))
            {
                return marketing.TryGetValue(userId, out var m) && m.IsSearchable;
            }

            if (role.Equals(AppRoles.Courier, StringComparison.OrdinalIgnoreCase))
            {
                return couriers.TryGetValue(userId, out var m) && m.IsSearchable;
            }

            return true;
        }

        private static List<string> ResolveRoles(SmartSearchRequest request)
        {
            var types = (request.EntityTypes ?? Array.Empty<string>())
                .Select(t => t.Trim().ToLowerInvariant())
                .Where(t => t.Length > 0)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrWhiteSpace(request.Role))
            {
                var n = RoleNormalizer.Normalize(request.Role);
                return ServiceProviderRoles.All.Contains(n, StringComparer.OrdinalIgnoreCase)
                    ? [n]
                    : ServiceProviderRoles.All.ToList();
            }

            if (types.Count == 0
                || types.Contains(SearchEntityTypes.Provider)
                || types.Contains("all"))
            {
                return ServiceProviderRoles.All.ToList();
            }

            var roles = new List<string>();
            if (types.Contains(SearchEntityTypes.Vendor)) roles.Add(AppRoles.Vendor);
            if (types.Contains(SearchEntityTypes.Mentor)) roles.Add(AppRoles.Mentor);
            if (types.Contains(SearchEntityTypes.Marketing)) roles.Add(AppRoles.Marketing);
            if (types.Contains(SearchEntityTypes.Courier)) roles.Add(AppRoles.Courier);
            if (types.Contains(SearchEntityTypes.Service)) roles.AddRange(ServiceProviderRoles.All);
            return roles.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static string RoleToEntityType(string role) =>
            RoleNormalizer.Normalize(role) switch
            {
                var r when r.Equals(AppRoles.Vendor, StringComparison.OrdinalIgnoreCase) => SearchEntityTypes.Vendor,
                var r when r.Equals(AppRoles.Mentor, StringComparison.OrdinalIgnoreCase) => SearchEntityTypes.Mentor,
                var r when r.Equals(AppRoles.Marketing, StringComparison.OrdinalIgnoreCase) => SearchEntityTypes.Marketing,
                var r when r.Equals(AppRoles.Courier, StringComparison.OrdinalIgnoreCase) => SearchEntityTypes.Courier,
                _ => SearchEntityTypes.Provider
            };

        private static bool MatchesFilter(string? requested, IEnumerable<string?> values)
        {
            if (string.IsNullOrWhiteSpace(requested))
            {
                return true;
            }

            var wanted = requested.Trim();
            return values.Any(v =>
                !string.IsNullOrWhiteSpace(v)
                && (string.Equals(v.Trim(), wanted, StringComparison.OrdinalIgnoreCase)
                    || v.Contains(wanted, StringComparison.OrdinalIgnoreCase)));
        }

        private static string? FirstNonEmpty(params string?[] values) =>
            values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
    }
}
