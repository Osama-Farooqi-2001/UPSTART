using Microsoft.EntityFrameworkCore;
using Upstart.Constants;

namespace Upstart.Services.Search.Providers
{
    public sealed class CategorySearchEntityProvider : ISearchEntityProvider
    {
        private readonly AppDbContext _context;

        public CategorySearchEntityProvider(AppDbContext context) => _context = context;

        public IReadOnlyCollection<string> EntityTypes { get; } = new[] { SearchEntityTypes.Category };

        public async Task<IReadOnlyList<SearchableDocument>> LoadCandidatesAsync(
            SmartSearchRequest request,
            NormalizedSearchQuery query,
            int maxCandidates,
            CancellationToken cancellationToken = default)
        {
            var q = _context.MarketplaceProductCategories.AsNoTracking()
                .Where(c => c.IsActive);

            if (query.HasQuery)
            {
                foreach (var token in query.Tokens)
                {
                    var t = token;
                    var prefix = t.Length >= 3 ? t[..3] : t;
                    q = q.Where(c =>
                        c.Name.ToLower().Contains(t)
                        || c.Name.ToLower().Contains(prefix)
                        || (c.Slug != null && c.Slug.ToLower().Contains(t)));
                }
            }

            var rows = await q.OrderBy(c => c.Name).Take(maxCandidates).ToListAsync(cancellationToken);
            return rows.Select(c => new SearchableDocument
            {
                EntityType = SearchEntityTypes.Category,
                Id = c.Id.ToString(),
                Title = c.Name,
                Subtitle = c.ParentId == null ? "Category" : "Subcategory",
                Category = c.Name,
                Keywords = c.Slug,
                IsAvailable = true,
                NavigateHint = $"/marketplace?categoryId={c.Id}",
                Payload = c
            }).ToList();
        }
    }
}
