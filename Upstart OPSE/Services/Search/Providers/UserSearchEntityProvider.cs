using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Helpers;
using Upstart.Services.Auth;

namespace Upstart.Services.Search.Providers
{
    /// <summary>
    /// Directory user search: first/middle/last name, username, email (admin),
    /// role, category, domain, city, business/agency/display names.
    /// </summary>
    public sealed class UserSearchEntityProvider : ISearchEntityProvider
    {
        private readonly AppDbContext _context;
        private readonly IRoleService _roleService;

        public UserSearchEntityProvider(AppDbContext context, IRoleService roleService)
        {
            _context = context;
            _roleService = roleService;
        }

        public IReadOnlyCollection<string> EntityTypes { get; } = new[] { SearchEntityTypes.User };

        public async Task<IReadOnlyList<SearchableDocument>> LoadCandidatesAsync(
            SmartSearchRequest request,
            NormalizedSearchQuery query,
            int maxCandidates,
            CancellationToken cancellationToken = default)
        {
            // User directory is restricted: admin scope or authenticated viewer for connections.
            if (!request.AdminScope && string.IsNullOrWhiteSpace(request.ViewerUserId))
            {
                return Array.Empty<SearchableDocument>();
            }

            // Load a broad candidate set first, then gate in memory after enriching with
            // profile + role-master fields (city, business name, category, domain).
            var rows = await (
                from u in _context.Users.AsNoTracking()
                where u.IsActive
                join p in _context.SetupPlatformMaster.AsNoTracking() on u.Id equals p.UserId into platforms
                from p in platforms.DefaultIfEmpty()
                join prof in _context.UserProfiles.AsNoTracking() on u.Id equals prof.UserId into profiles
                from prof in profiles.DefaultIfEmpty()
                select new { User = u, Platform = p, Profile = prof })
                .Take(maxCandidates * 4)
                .ToListAsync(cancellationToken);

            var userIds = rows.Select(r => r.User.Id).ToList();
            var mentors = await _context.SetupMentorMaster.AsNoTracking()
                .Where(m => userIds.Contains(m.UserId))
                .ToDictionaryAsync(m => m.UserId, cancellationToken);
            var vendors = await _context.SetupVendorMaster.AsNoTracking()
                .Where(m => userIds.Contains(m.UserId))
                .ToDictionaryAsync(m => m.UserId, cancellationToken);
            var marketing = await _context.SetupMarketingMaster.AsNoTracking()
                .Where(m => userIds.Contains(m.UserId))
                .ToDictionaryAsync(m => m.UserId, cancellationToken);
            var couriers = await _context.SetupCouriorMaster.AsNoTracking()
                .Where(m => userIds.Contains(m.UserId))
                .ToDictionaryAsync(m => m.UserId, cancellationToken);

            var docs = new List<SearchableDocument>();
            foreach (var row in rows)
            {
                if (_roleService.IsConfiguredSuperAdmin(row.User.UserName)
                    || _roleService.IsConfiguredSuperAdmin(row.User.Email)
                    || _roleService.IsConfiguredSuperAdmin(row.User.Id))
                {
                    continue;
                }

                var role = RoleNormalizer.Normalize(row.Platform?.RoleName ?? string.Empty);
                var master = ResolveMaster(role, row.User.Id, mentors, vendors, marketing, couriers);
                var email = request.AdminScope ? row.User.Email : null;
                var personName = SearchDocumentFactory.PersonName(
                    row.User.FirstName,
                    row.User.MiddleName,
                    row.User.LastName,
                    row.User.UserName,
                    row.User.Id);
                var display = SearchDocumentFactory.PreferredDisplayName(master, personName);
                var location = SearchDocumentFactory.BuildLocation(master, row.User.Address, row.User.Address2);
                var category = FirstNonEmpty(row.Profile?.Category, master.PrimaryCategory, role);
                var keywords = SearchDocumentFactory.BuildKeywords(
                    master,
                    row.Profile?.Domain,
                    row.User.UserName,
                    email,
                    role,
                    row.User.MiddleName,
                    row.User.Address,
                    row.User.Address2);

                var doc = new SearchableDocument
                {
                    EntityType = SearchEntityTypes.User,
                    Id = row.User.Id,
                    Title = display,
                    Subtitle = SearchDocumentFactory.Join(row.User.UserName, personName),
                    Description = request.AdminScope
                        ? SearchDocumentFactory.Join(email, row.Profile?.Bio, master.About)
                        : SearchDocumentFactory.Join(row.Profile?.Bio, master.About),
                    Category = category,
                    Keywords = keywords,
                    Tags = master.ProductTypes,
                    Location = location,
                    Attributes = SearchDocumentFactory.Join(
                        role,
                        row.User.FirstName,
                        row.User.LastName,
                        master.PrimaryDomain,
                        row.Profile?.Domain),
                    IsAvailable = row.User.IsActive,
                    ImageUrl = row.Profile?.ProfileImageUrl ?? master.ImageUrl,
                    NavigateHint = request.AdminScope
                        ? $"/users?userId={row.User.Id}"
                        : $"/connections?userId={row.User.Id}",
                    Payload = new { row.User.Id, Role = role }
                };

                if (!SearchDocumentFactory.MatchesTokenGate(
                        query,
                        doc.Title,
                        doc.Subtitle,
                        doc.Description,
                        doc.Category,
                        doc.Keywords,
                        doc.Tags,
                        doc.Location,
                        doc.Attributes))
                {
                    continue;
                }

                docs.Add(doc);
            }

            return docs.Take(maxCandidates).ToList();
        }

        private static SearchDocumentFactory.MasterSearchFields ResolveMaster(
            string role,
            string userId,
            IReadOnlyDictionary<string, Entities.Providers.SetupMentorMaster> mentors,
            IReadOnlyDictionary<string, Entities.Providers.SetupVendorMaster> vendors,
            IReadOnlyDictionary<string, Entities.Providers.SetupMarketingMaster> marketing,
            IReadOnlyDictionary<string, Entities.Providers.SetupCouriorMaster> couriers)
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

        private static string? FirstNonEmpty(params string?[] values) =>
            values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
    }
}
