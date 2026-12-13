using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Entities;

namespace Upstart.Services.Search.Providers
{
    public sealed class ProductSearchEntityProvider : ISearchEntityProvider
    {
        private readonly AppDbContext _context;

        public ProductSearchEntityProvider(AppDbContext context) => _context = context;

        public IReadOnlyCollection<string> EntityTypes { get; } = new[] { SearchEntityTypes.Product };

        public async Task<IReadOnlyList<SearchableDocument>> LoadCandidatesAsync(
            SmartSearchRequest request,
            NormalizedSearchQuery query,
            int maxCandidates,
            CancellationToken cancellationToken = default)
        {
            var q = _context.MarketplaceItems
                .AsNoTracking()
                .Include(i => i.Category)
                .Include(i => i.Subcategory)
                .Include(i => i.Brand)
                .Include(i => i.Images)
                .AsQueryable();

            if (!request.IncludeInactive && !request.AdminScope)
            {
                q = q.Where(i =>
                    i.IsActive
                    && i.Status == ProductStatuses.Published
                    && i.AdminHiddenAt == null);
            }
            else
            {
                q = q.Where(i => i.Status != ProductStatuses.Deleted);
            }

            if (!string.IsNullOrWhiteSpace(request.VendorIdScope))
            {
                q = q.Where(i => i.VendorId == request.VendorIdScope);
            }

            if (request.CategoryId is int catId)
            {
                var childIds = await _context.MarketplaceProductCategories.AsNoTracking()
                    .Where(c => c.ParentId == catId)
                    .Select(c => c.Id)
                    .ToListAsync(cancellationToken);
                childIds.Add(catId);
                q = q.Where(i =>
                    (i.CategoryId != null && childIds.Contains(i.CategoryId.Value))
                    || (i.SubcategoryId != null && childIds.Contains(i.SubcategoryId.Value)));
            }

            if (query.HasQuery)
            {
                q = ApplyBroadCandidateFilter(q, query);
            }

            var items = await q
                .OrderByDescending(i => i.IsBestSeller)
                .ThenByDescending(i => i.UpdatedAt)
                .Take(maxCandidates)
                .ToListAsync(cancellationToken);

            return items.Select(Map).ToList();
        }

        /// <summary>
        /// SQL-side candidate gate: Contains + short prefixes so fuzzy scoring has room to recover typos.
        /// </summary>
        public static IQueryable<MarketplaceItem> ApplyBroadCandidateFilter(
            IQueryable<MarketplaceItem> query,
            NormalizedSearchQuery normalized)
        {
            foreach (var token in normalized.Tokens)
            {
                var t = token;
                var prefix = t.Length >= 3 ? t[..Math.Min(3, t.Length)] : t;
                // Prefer catalog fields (name/sku/tags/category/unit). Long free-text Description
                // is intentionally excluded from the SQL gate so unrelated ads do not leak in.
                query = query.Where(i =>
                    i.Name.ToLower().Contains(t)
                    || i.Name.ToLower().Contains(prefix)
                    || (i.ShortDescription != null && i.ShortDescription.ToLower().Contains(t))
                    || (i.Description != null && i.Description.ToLower().Contains(t))
                    || (i.Sku != null && i.Sku.ToLower().Contains(t))
                    || (i.Tags != null && i.Tags.ToLower().Contains(t))
                    || (i.SearchKeywords != null && i.SearchKeywords.ToLower().Contains(t))
                    || (i.SeoKeywords != null && i.SeoKeywords.ToLower().Contains(t))
                    || (i.SeoTitle != null && i.SeoTitle.ToLower().Contains(t))
                    || (i.UnitOfMeasure != null && i.UnitOfMeasure.ToLower().Contains(t))
                    || (i.Category != null && i.Category.Name.ToLower().Contains(t))
                    || (i.Category != null && i.Category.Name.ToLower().Contains(prefix))
                    || (i.Subcategory != null && i.Subcategory.Name.ToLower().Contains(t))
                    || (i.Subcategory != null && i.Subcategory.Name.ToLower().Contains(prefix))
                    || (i.Brand != null && i.Brand.Name.ToLower().Contains(t))
                    || (i.Brand != null && i.Brand.Name.ToLower().Contains(prefix)));
            }

            return query;
        }

        public static SearchableDocument Map(MarketplaceItem item)
        {
            var image = item.Images?
                .OrderByDescending(i => i.IsFeatured)
                .ThenBy(i => i.SortOrder)
                .Select(i => i.ImageUrl)
                .FirstOrDefault();

            var available = !item.ManageStock || item.AllowBackorders || item.AvailableQuantity > 0;

            return new SearchableDocument
            {
                EntityType = SearchEntityTypes.Product,
                Id = item.Id.ToString(),
                Title = item.Name,
                Subtitle = item.Sku,
                Description = string.Join(' ', new[] { item.ShortDescription, item.Description }.Where(s => !string.IsNullOrWhiteSpace(s))),
                Category = item.Category?.Name ?? item.Subcategory?.Name,
                Keywords = string.Join(' ', new[]
                {
                    item.SearchKeywords,
                    item.SeoKeywords,
                    item.SeoTitle,
                    item.Category?.Name,
                    item.Subcategory?.Name,
                    item.Brand?.Name
                }.Where(s => !string.IsNullOrWhiteSpace(s))),
                Tags = item.Tags,
                Sku = item.Sku,
                Brand = item.Brand?.Name,
                Attributes = string.Join(' ', new[] { item.UnitOfMeasure, item.Sku, item.VendorId }
                    .Where(s => !string.IsNullOrWhiteSpace(s))),
                IsBestSeller = item.IsBestSeller,
                IsAvailable = available,
                ImageUrl = image,
                NavigateHint = $"/marketplace?productId={item.Id}",
                Payload = item
            };
        }
    }
}
