using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Helpers;
using Upstart.Models.Platform;
using Upstart.Services.Auth;
using Upstart.Services.Search;
using Upstart.Services.Search.Providers;

namespace Upstart.Services.Platform
{
    public class MarketplaceService : IMarketplaceService
    {
        private static readonly string[] AllowedImageExtensions = [".jpg", ".jpeg", ".png", ".webp"];
        private static readonly string[] AllowedImageMimeTypes =
        [
            "image/jpeg", "image/jpg", "image/png", "image/webp"
        ];
        private const long MaxImageBytes = 5 * 1024 * 1024;
        private const int MaxImagesPerProduct = 8;
        private const int SmartSearchCandidateCap = 500;

        private readonly AppDbContext _context;
        private readonly IRoleService _roleService;
        private readonly IStockAlertService _stockAlerts;
        private readonly IUniversalSearchEngine _searchEngine;
        private readonly string? _publicApiBaseUrl;

        public MarketplaceService(
            AppDbContext context,
            IRoleService roleService,
            IStockAlertService stockAlerts,
            IUniversalSearchEngine searchEngine,
            IConfiguration configuration)
        {
            _context = context;
            _roleService = roleService;
            _stockAlerts = stockAlerts;
            _searchEngine = searchEngine;
            _publicApiBaseUrl = configuration["ApiSettings:BaseUrl"];
        }

        public async Task<List<MarketplaceItemDto>> ListItemsAsync(string? search, string? sort, bool lowStockOnly = false)
        {
            var result = await BrowseAsync(new MarketplaceBrowseQuery
            {
                Search = search,
                Sort = sort,
                LowStockOnly = lowStockOnly,
                PageSize = 200
            });
            return result.Items;
        }

        public async Task<MarketplaceBrowseResultDto> BrowseAsync(MarketplaceBrowseQuery request)
        {
            var page = Math.Max(1, request.Page);

            var pageSize = Math.Clamp(request.PageSize <= 0 ? 200 : request.PageSize, 1, 200);

            IQueryable<MarketplaceItem> query = PublicCatalogQuery()
                .Include(i => i.Category)
                .Include(i => i.Subcategory)
                .Include(i => i.Brand)
                .Include(i => i.Images);
            query = await ApplyCategoryFilterAsync(query, request.CategoryId);
            query = ApplySearchAndStock(query, request.Search, request.LowStockOnly);

            var normalized = _searchEngine.Normalize(request.Search);
            var sortKey = NormalizeSort(request.Sort, defaultSort: SortRelevant);

            // Smart Search path: fuzzy + weighted scoring when a query is present and sort is relevance-oriented.
            if (normalized.HasQuery && sortKey is SortRelevant or SortBestSellers or SortName)
            {
                var candidates = await query
                    .OrderByDescending(i => i.IsBestSeller)
                    .ThenByDescending(i => i.UpdatedAt)
                    .Take(SmartSearchCandidateCap)
                    .ToListAsync();

                var docs = candidates.Select(ProductSearchEntityProvider.Map).ToList();
                var ranked = _searchEngine.RankDocuments(docs, request.Search);
                var totalSmart = ranked.Count;
                var pageHits = ranked.Skip((page - 1) * pageSize).Take(pageSize).ToList();
                var orderedIds = pageHits.Select(h => int.Parse(h.Document.Id)).ToList();
                var itemsSmart = await LoadInOrderAsync(
                    orderedIds.Select(id =>
                    {
                        var item = candidates.First(c => c.Id == id);
                        return new RankedRow
                        {
                            Id = item.Id,
                            IsBestSeller = item.IsBestSeller,
                            Sold = 0,
                            Relevance = pageHits.First(h => h.Document.Id == id.ToString()).Score,
                            EffectivePrice = item.EffectivePrice,
                            CreatedAt = item.CreatedAt,
                            Name = item.Name
                        };
                    }).ToList());

                return new MarketplaceBrowseResultDto
                {
                    Count = itemsSmart.Count,
                    TotalCount = totalSmart,
                    Page = page,
                    PageSize = pageSize,
                    Items = itemsSmart
                };
            }

            var total = await query.CountAsync();
            var rows = await OrderRanked(
                    RankRows(query, request.Search),
                    sortKey)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var items = await LoadInOrderAsync(rows);
            return new MarketplaceBrowseResultDto
            {
                Count = items.Count,
                TotalCount = total,
                Page = page,
                PageSize = pageSize,
                Items = items
            };
        }

        public async Task<List<MarketplaceCategoryDto>> GetCategoriesAsync()
        {
            var categories = await _context.MarketplaceProductCategories
                .AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.SortOrder)
                .ThenBy(c => c.Name)
                .ToListAsync();
            if (categories.Count == 0)
            {
                return [];
            }

            var pairs = await PublicCatalogQuery()
                .GroupBy(i => new { i.CategoryId, i.SubcategoryId })
                .Select(g => new { g.Key.CategoryId, g.Key.SubcategoryId, Count = g.Count() })
                .ToListAsync();

            var result = new List<MarketplaceCategoryDto>();
            foreach (var category in categories)
            {
                var family = categories.Where(c => c.ParentId == category.Id).Select(c => c.Id).ToHashSet();
                family.Add(category.Id);
                var count = pairs
                    .Where(p =>
                        (p.CategoryId.HasValue && family.Contains(p.CategoryId.Value))
                        || (p.SubcategoryId.HasValue && family.Contains(p.SubcategoryId.Value)))
                    .Sum(p => p.Count);
                if (count > 0)
                {
                    result.Add(new MarketplaceCategoryDto
                    {
                        Id = category.Id,
                        Name = category.Name,
                        ParentId = category.ParentId,
                        ProductCount = count
                    });
                }
            }

            return result;
        }

        public async Task<List<MarketplaceItemDto>> ListManagedItemsAsync(string actorUserId,string? search,string? sort,bool lowStockOnly = false)
        {
            var actor = await RequireManagerAsync(actorUserId);
            var query = _context.MarketplaceItems
                .AsNoTracking()
                .Where(i => i.Status != "Deleted")
                .AsQueryable();

            if (!actor.IsAdmin)
            {
                query = query.Where(i => i.VendorId == actor.UserId);
            }

            query = ApplySearchAndStock(query, search, lowStockOnly);
            var normalized = _searchEngine.Normalize(search);
            if (normalized.HasQuery)
            {
                var candidates = await query
                    .Include(i => i.Category)
                    .Include(i => i.Subcategory)
                    .Include(i => i.Brand)
                    .Include(i => i.Images)
                    .OrderByDescending(i => i.IsBestSeller)
                    .ThenByDescending(i => i.UpdatedAt)
                    .Take(SmartSearchCandidateCap)
                    .ToListAsync();
                var ranked = _searchEngine.RankDocuments(
                    candidates.Select(ProductSearchEntityProvider.Map),
                    search);
                var rowsSmart = ranked.Select(h =>
                {
                    var item = candidates.First(c => c.Id.ToString() == h.Document.Id);
                    return new RankedRow
                    {
                        Id = item.Id,
                        IsBestSeller = item.IsBestSeller,
                        Sold = 0,
                        Relevance = h.Score,
                        EffectivePrice = item.EffectivePrice,
                        CreatedAt = item.CreatedAt,
                        Name = item.Name
                    };
                }).ToList();
                return await LoadInOrderAsync(rowsSmart);
            }

            var rows = await OrderRanked(
                    RankRows(query, search),
                    NormalizeSort(sort, defaultSort: SortNewest))
                .Take(500)
                .ToListAsync();

            return await LoadInOrderAsync(rows);
        }

        public async Task<List<MarketplaceItemDto>> GetLowStockItemsAsync(string actorUserId)
        {
            var actor = await RequireManagerAsync(actorUserId);
            var query = _context.MarketplaceItems
                .AsNoTracking()
                .Include(i => i.Images)
                .Where(item =>
                    item.IsActive
                    && item.Status != ProductStatuses.Deleted
                    && item.ManageStock
                    && (item.CurrentQuantity - item.ReservedQuantity)
                        <= (item.StockThreshold > 0 ? item.StockThreshold : InventoryDefaults.LowStockThreshold));

            if (!actor.IsAdmin)
            {
                query = query.Where(i => i.VendorId == actor.UserId);
            }

            var lowStockItems = await query.OrderBy(item => item.CurrentQuantity).ToListAsync();
            return await MapManyAsync(lowStockItems);
        }

        public async Task<List<RunningTotalRowDto>> GetRunningTotalsAsync(string actorUserId,int? productId = null,int take = 100)
        {
            var actor = await RequireManagerAsync(actorUserId);
            take = Math.Clamp(take, 1, 500);

            if (productId.HasValue)
            {
                await EnsureCanAccessProductAsync(actor, productId.Value);
            }

            var query = _context.InventoryTransactions.AsNoTracking().AsQueryable();
            if (productId.HasValue)
            {
                query = query.Where(t => t.ProductId == productId.Value);
            }
            else if (!actor.IsAdmin)
            {
                query = query.Where(t => t.VendorId == actor.UserId);
            }

            var rows = await query
                .OrderBy(t => t.CreatedAt)
                .ThenBy(t => t.Id)
                .Take(take)
                .ToListAsync();

            decimal running = 0;
            return rows.Select(t =>
            {
                var line = t.LineValue ?? 0;
                running += line;
                return new RunningTotalRowDto
                {
                    TransactionId = t.Id,
                    ProductId = t.ProductId,
                    CreatedAt = t.CreatedAt,
                    LineValue = line,
                    RunningTotal = running
                };
            }).ToList();
        }

        public async Task<MarketplaceItemDto> CreateItemAsync(string actorUserId, CreateMarketplaceItemRequest request)
        {
            var actor = await RequireManagerAsync(actorUserId);
            ValidateCreateOrUpdate(request.Name, request.Price, request.WholesalePrice);

            if (request.InitialQuantity <= 0)
            {
                throw new InvalidOperationException("Initial quantity must be greater than zero.");
            }

            if (request.CurrentQuantity < 0)
            {
                throw new InvalidOperationException("Current quantity cannot be negative.");
            }

            var initial = request.InitialQuantity;
            var current = request.CurrentQuantity >= 0 ? request.CurrentQuantity : initial;
            if (current > initial)
            {
                initial = current;
            }

            var item = new MarketplaceItem
            {
                StockThreshold = InventoryDefaults.LowStockThreshold,
                VendorId = actor.UserId,
                Name = request.Name.Trim(),
                Sku = NormalizeOptional(request.Sku),
                CategoryId = request.CategoryId,
                Description = NormalizeOptional(request.Description),
                Price = request.Price,
                WholesalePrice = request.WholesalePrice,
                InitialQuantity = initial,
                CurrentQuantity = current,
                Status = ProductStatuses.Draft,
                ApprovalStatus = ProductStatuses.Draft,
                UnitOfMeasure = ProductUnits.NormalizeOrThrow(request.UnitOfMeasure),
                IsActive = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await BestSellerRules.ApplyAppointmentAsync(_context, item, request.IsBestSeller);
            AttachImageUrls(item, request.ImageUrls);

            _context.MarketplaceItems.Add(item);
            await _context.SaveChangesAsync();

            _context.InventoryTransactions.Add(new InventoryTransaction
            {
                ProductId = item.Id,
                VendorId = actor.UserId,
                TransactionType = "Seed",
                PreviousQuantity = 0,
                NewQuantity = current,
                QuantityChanged = current,
                UnitValue = item.Price,
                LineValue = item.Price * current,
                Notes = "Initial stock",
                CreatedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();

            return (await MapManyAsync([item])).First();
        }

        public async Task<MarketplaceItemDto> UpdateItemAsync(string actorUserId,int itemId,UpdateMarketplaceItemRequest request)
        {
            var actor = await RequireManagerAsync(actorUserId);
            ValidateCreateOrUpdate(request.Name, request.Price, request.WholesalePrice);

            var item = await LoadManagedItemAsync(actor, itemId);

            item.Name = request.Name.Trim();

            item.Sku = NormalizeOptional(request.Sku);

            item.CategoryId = request.CategoryId;

            item.Description = NormalizeOptional(request.Description);

            item.Price = request.Price;

            item.WholesalePrice = request.WholesalePrice;

            item.UnitOfMeasure = ProductUnits.NormalizeOrThrow(request.UnitOfMeasure);

            if (request.IsBestSeller.HasValue)
            {
                await BestSellerRules.ApplyAppointmentAsync(_context, item, request.IsBestSeller.Value);
            }

            item.UpdatedAt = DateTime.UtcNow;

            // Map legacy Active/Inactive UI values onto ProductStatuses (Published / Inactive).
            // Draft and PendingApproval products must not be force-published from this form —
            // they go through the vendor submit + admin approval flow.
            if (!string.IsNullOrWhiteSpace(request.Status) || request.IsActive.HasValue)
            {
                var requested = (request.Status ?? string.Empty).Trim();
                if (string.Equals(requested, "Active", StringComparison.OrdinalIgnoreCase))
                {
                    requested = ProductStatuses.Published;
                }

                var wantActive = request.IsActive == true || string.Equals(requested, ProductStatuses.Published, StringComparison.OrdinalIgnoreCase);

                var wantInactive = request.IsActive == false || string.Equals(requested, ProductStatuses.Inactive, StringComparison.OrdinalIgnoreCase) || string.Equals(requested, "Inactive", StringComparison.OrdinalIgnoreCase);

                var isApprovedOrPublished =
                    string.Equals(item.ApprovalStatus, ProductStatuses.Approved, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(item.ApprovalStatus, ProductStatuses.Published, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(item.Status, ProductStatuses.Published, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(item.Status, ProductStatuses.Approved, StringComparison.OrdinalIgnoreCase);

                if (wantActive)
                {
                    if (isApprovedOrPublished)
                    {
                        item.Status = ProductStatuses.Published;
                        item.ApprovalStatus = ProductStatuses.Approved;
                        item.IsActive = true;
                        item.PublishedAt ??= DateTime.UtcNow;
                    }
                    else
                    {
                        // Keep the product visible in the vendor inventory as pending, not public.
                        item.Status = ProductStatuses.PendingApproval;
                        item.ApprovalStatus = ProductStatuses.PendingApproval;
                        item.IsActive = false;
                    }
                }
                else if (wantInactive)
                {
                    item.IsActive = false;
                    if (string.Equals(item.Status, ProductStatuses.Published, StringComparison.OrdinalIgnoreCase) || string.Equals(item.Status, "Active", StringComparison.OrdinalIgnoreCase))
                    {
                        item.Status = ProductStatuses.Inactive;
                    }
                }
                else if (string.Equals(requested, ProductStatuses.Draft, StringComparison.OrdinalIgnoreCase))
                {
                    item.Status = ProductStatuses.Draft;
                    item.ApprovalStatus = ProductStatuses.Draft;
                    item.IsActive = false;
                }
            }

            if (request.ImageUrls != null)
            {
                _context.InventoryImages.RemoveRange(item.Images);
                item.Images.Clear();
                AttachImageUrls(item, request.ImageUrls);
            }

            await _context.SaveChangesAsync();
            return (await MapManyAsync([item])).First();
        }

        public async Task<MarketplaceItemDto> AdjustStockAsync(string actorUserId,int itemId,AdjustInventoryRequest request)
        {
            var actor = await RequireManagerAsync(actorUserId);
            var item = await LoadManagedItemAsync(actor, itemId);

            if (request.QuantityDelta == 0)
            {
                throw new InvalidOperationException("Quantity change cannot be zero.");
            }

            var previous = item.CurrentQuantity;
            var next = previous + request.QuantityDelta;
            if (next < 0)
            {
                throw new InvalidOperationException("Stock cannot go below zero.");
            }

            if (next > item.InitialQuantity)
            {
                item.InitialQuantity = next;
            }

            item.CurrentQuantity = next;
            item.UpdatedAt = DateTime.UtcNow;

            var lineValue = item.Price * Math.Abs(request.QuantityDelta);
            _context.InventoryTransactions.Add(new InventoryTransaction
            {
                ProductId = item.Id,
                VendorId = item.VendorId,
                TransactionType = string.IsNullOrWhiteSpace(request.TransactionType)
                    ? "Adjust"
                    : request.TransactionType.Trim(),
                PreviousQuantity = previous,
                NewQuantity = next,
                QuantityChanged = request.QuantityDelta,
                UnitValue = item.Price,
                LineValue = request.QuantityDelta < 0 ? -lineValue : lineValue,
                Notes = request.Notes,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            await _stockAlerts.EvaluateAfterStockChangeAsync(item);
            return (await MapManyAsync([item])).First();
        }

        public async Task DeactivateItemAsync(string actorUserId, int itemId)
        {
            var actor = await RequireManagerAsync(actorUserId);
            var item = await LoadManagedItemAsync(actor, itemId);

            item.IsActive = false;
            item.Status = "Deleted";
            item.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        public async Task<MarketplaceItemDto> AddImagesAsync(string actorUserId,int itemId,IFormFileCollection files,IWebHostEnvironment env)
        {
            var actor = await RequireManagerAsync(actorUserId);

            var item = await LoadManagedItemAsync(actor, itemId);

            if (files == null || files.Count == 0)
            {
                throw new InvalidOperationException("At least one image file is required.");
            }

            var incoming = files.Where(f => f != null && f.Length > 0).ToList();

            if (incoming.Count == 0)
            {
                throw new InvalidOperationException("At least one image file is required.");
            }

            var existing = item.Images.Count;

            if (existing + incoming.Count > MaxImagesPerProduct)
            {
                throw new InvalidOperationException($"A product can have at most {MaxImagesPerProduct} images.");
            }

            var sort = item.Images.Count == 0 ? 0 : item.Images.Max(i => i.SortOrder) + 1;
            
            foreach (var file in incoming)
            {
                var url = await SaveMarketplaceImageAsync(file, env, item.VendorId);
                item.Images.Add(new InventoryImage
                {
                    ImageUrl = url,
                    SortOrder = sort++,
                    CreatedAt = DateTime.UtcNow
                });
            }

            item.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return (await MapManyAsync([item])).First();
        }

        public async Task<MarketplaceItemDto?> GetByIdAsync(int id, string? actorUserId = null)
        {
            var item = await _context.MarketplaceItems
                .AsNoTracking()
                .Include(i => i.Images)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (item == null || item.Status == ProductStatuses.Deleted)
            {
                return null;
            }

            var isPubliclyVisible = item.IsActive && string.Equals(item.Status, ProductStatuses.Published, StringComparison.OrdinalIgnoreCase) && item.AdminHiddenAt == null;

            if (!isPubliclyVisible)
            {
                if (string.IsNullOrWhiteSpace(actorUserId))
                {
                    return null;
                }

                var actor = await ResolveActorAsync(actorUserId);
                if (actor == null || (!actor.IsAdmin && actor.UserId != item.VendorId))
                {
                    return null;
                }
            }

            return (await MapManyAsync([item])).FirstOrDefault();
        }

        private async Task<MarketplaceItem> LoadManagedItemAsync(ActorContext actor, int itemId)
        {
            var item = await _context.MarketplaceItems
                .Include(i => i.Images)
                .FirstOrDefaultAsync(i => i.Id == itemId && i.Status != "Deleted")
                ?? throw new InvalidOperationException("Marketplace item not found.");

            if (!actor.IsAdmin && item.VendorId != actor.UserId)
            {
                throw new UnauthorizedAccessException("You can only manage your own products.");
            }

            return item;
        }

        private async Task EnsureCanAccessProductAsync(ActorContext actor, int productId)
        {
            var exists = await _context.MarketplaceItems.AsNoTracking()
                .AnyAsync(i =>
                    i.Id == productId
                    && i.Status != "Deleted"
                    && (actor.IsAdmin || i.VendorId == actor.UserId));

            if (!exists)
            {
                throw new InvalidOperationException("Marketplace item not found.");
            }
        }

        private async Task<ActorContext> RequireManagerAsync(string actorUserId)
        {
            var actor = await ResolveActorAsync(actorUserId) ?? throw new UnauthorizedAccessException("Please sign in to manage marketplace products.");

            if (!actor.IsAdmin && !actor.IsVendor)
            {
                throw new UnauthorizedAccessException( "Only vendors and admins can manage marketplace products. Entrepreneurs can browse only.");
            }

            return actor;
        }

        private async Task<ActorContext?> ResolveActorAsync(string actorUserId)
        {
            var id = (actorUserId ?? string.Empty).Trim();

            if (id.Length == 0)
            {
                return null;
            }

            var role = RoleNormalizer.Normalize(await _roleService.GetUserRoleAsync(id));

            var isSuperAdmin = await _roleService.IsSuperAdminAsync(id);
            
            return new ActorContext(id,IsAdmin: isSuperAdmin || role == AppRoles.Admin,IsVendor: role == AppRoles.Vendor);
        }

        private static void ValidateCreateOrUpdate(string? name, decimal price, decimal? wholesale)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new InvalidOperationException("Product name is required.");
            }

            if (name.Trim().Length > 200)
            {
                throw new InvalidOperationException("Product name must be 200 characters or fewer.");
            }

            if (price < 0)
            {
                throw new InvalidOperationException("Price cannot be negative.");
            }

            if (wholesale.HasValue && wholesale.Value < 0)
            {
                throw new InvalidOperationException("Wholesale price cannot be negative.");
            }

            if (wholesale.HasValue && wholesale.Value > price)
            {
                throw new InvalidOperationException("Wholesale price cannot exceed the retail price.");
            }
        }

        private static void AttachImageUrls(MarketplaceItem item, List<string>? imageUrls)
        {
            if (imageUrls is not { Count: > 0 })
            {
                return;
            }

            var urls = imageUrls
                .Where(u => !string.IsNullOrWhiteSpace(u))
                .Select(u => u.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(MaxImagesPerProduct)
                .ToList();

            for (var idx = 0; idx < urls.Count; idx++)
            {
                item.Images.Add(new InventoryImage
                {
                    ImageUrl = urls[idx],
                    SortOrder = idx,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        private static async Task<string> SaveMarketplaceImageAsync(IFormFile file,IWebHostEnvironment env,string vendorId)
        {
            if (file == null || file.Length == 0)
            {
                throw new InvalidOperationException("The uploaded image is empty.");
            }

            if (file.Length > MaxImageBytes)
            {
                throw new InvalidOperationException("Each image must be 5 MB or smaller.");
            }

            var extension = Path.GetExtension(file.FileName ?? string.Empty).ToLowerInvariant();

            if (!AllowedImageExtensions.Contains(extension))
            {
                throw new InvalidOperationException("Images must be JPG, PNG, or WebP.");
            }

            var contentType = (file.ContentType ?? string.Empty).Trim().ToLowerInvariant();

            if (contentType.Length > 0 && !AllowedImageMimeTypes.Contains(contentType))
            {
                throw new InvalidOperationException("Unsupported image content type.");
            }

            var webRoot = string.IsNullOrWhiteSpace(env.WebRootPath) ? Path.Combine(env.ContentRootPath, "wwwroot") : env.WebRootPath;

            var uploadsRoot = Path.GetFullPath(Path.Combine(webRoot, "uploads", "marketplace"));

            Directory.CreateDirectory(uploadsRoot);

            var safeVendor = new string((vendorId ?? "vendor").Where(c => char.IsLetterOrDigit(c) || c == '-').Take(36).ToArray());

            if (safeVendor.Length == 0)
            {
                safeVendor = "vendor";
            }

            var fileName = $"{safeVendor}-{Guid.NewGuid():N}{extension}";

            var absolutePath = Path.GetFullPath(Path.Combine(uploadsRoot, fileName));

            if (!absolutePath.StartsWith(uploadsRoot, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Invalid upload path.");
            }

            await using (var stream = File.Create(absolutePath))
            {
                await file.CopyToAsync(stream);
            }

            return $"/uploads/marketplace/{fileName}";
        }

        private async Task<List<MarketplaceItemDto>> MapManyAsync(List<MarketplaceItem> items)
        {
            if (items.Count == 0)
            {
                return [];
            }

            var soldMap = await GetSoldQuantitiesAsync(items.Select(i => i.Id).ToList());

            return await MapManyAsync(items, soldMap);
        }

        private async Task<List<MarketplaceItemDto>> MapManyAsync(List<MarketplaceItem> items,Dictionary<int, int> soldMap)
        {
            if (items.Count == 0)
            {
                return [];
            }

            var vendorIds = items.Select(i => i.VendorId).Distinct().ToList();

            var names = await _context.Users.AsNoTracking()
                .Where(u => vendorIds.Contains(u.Id))
                .Select(u => new { u.Id, u.UserName })
                .ToDictionaryAsync(u => u.Id, u => u.UserName ?? string.Empty);

            var categoryIds = items
                .SelectMany(i => new[] { i.CategoryId, i.SubcategoryId })
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .Distinct()
                .ToList();

            var categoryNames = categoryIds.Count == 0
                ? new Dictionary<int, string>()
                : await _context.MarketplaceProductCategories.AsNoTracking()
                    .Where(c => categoryIds.Contains(c.Id))
                    .ToDictionaryAsync(c => c.Id, c => c.Name);

            var brandIds = items.Where(i => i.BrandId.HasValue).Select(i => i.BrandId!.Value).Distinct().ToList();

            var brandNames = brandIds.Count == 0
                ? new Dictionary<int, string>()
                : await _context.MarketplaceBrands.AsNoTracking()
                    .Where(b => brandIds.Contains(b.Id))
                    .ToDictionaryAsync(b => b.Id, b => b.Name);

            return items.Select(item => Map(
                item,
                names.GetValueOrDefault(item.VendorId),
                item.CategoryId.HasValue ? categoryNames.GetValueOrDefault(item.CategoryId.Value) : null,
                item.SubcategoryId.HasValue ? categoryNames.GetValueOrDefault(item.SubcategoryId.Value) : null,
                item.BrandId.HasValue ? brandNames.GetValueOrDefault(item.BrandId.Value) : null,
                soldMap.GetValueOrDefault(item.Id))).ToList();
        }

        private MarketplaceItemDto Map(MarketplaceItem item,string? vendorName,string? categoryName,string? subcategoryName,string? brandName,int soldQuantity)
        {
            var orderedImages = item.Images
                .OrderByDescending(i => i.IsFeatured)
                .ThenBy(i => i.SortOrder)
                .ThenBy(i => i.Id)
                .ToList();
            var limitedStock = item.ManageStock && !item.AllowBackorders;

            return new MarketplaceItemDto
            {
                Id = item.Id,
                VendorId = item.VendorId,
                VendorName = string.IsNullOrWhiteSpace(vendorName) ? null : vendorName,
                Name = item.Name,
                Sku = item.Sku,
                ShortDescription = item.ShortDescription,
                Description = item.Description,
                CategoryId = item.CategoryId,
                CategoryName = categoryName,
                SubcategoryId = item.SubcategoryId,
                SubcategoryName = subcategoryName,
                BrandName = brandName,
                Price = item.Price,
                SalePrice = item.SalePrice,
                EffectivePrice = item.EffectivePrice,
                DiscountPercent = item.DiscountPercent,
                WholesalePrice = item.WholesalePrice,
                Currency = string.IsNullOrWhiteSpace(item.Currency) ? "PKR" : item.Currency,
                UnitOfMeasure = item.UnitOfMeasure,
                InitialQuantity = item.InitialQuantity,
                CurrentQuantity = item.CurrentQuantity,
                AvailableQuantity = limitedStock ? item.AvailableQuantity : null,
                ManageStock = item.ManageStock,
                AllowBackorders = item.AllowBackorders,
                InStock = !limitedStock || item.AvailableQuantity > 0,
                IsLowStock = item.IsLowStock,
                IsOutOfStock = item.IsOutOfStock,
                InventoryStatus = item.InventoryStatusLabel,
                IsBestSeller = item.IsBestSeller,
                SoldQuantity = soldQuantity,
                IsActive = item.IsActive,
                Status = item.Status,
                ApprovalStatus = item.ApprovalStatus ?? string.Empty,
                ImageUrls = orderedImages
                    .Select(i => MediaUrlHelper.ToAbsolute(i.ImageUrl, _publicApiBaseUrl) ?? i.ImageUrl)
                    .ToList(),
                Images = orderedImages.Select(i => new MarketplaceItemImageDto
                {
                    Id = i.Id,
                    ImageUrl = MediaUrlHelper.ToAbsolute(i.ImageUrl, _publicApiBaseUrl) ?? i.ImageUrl,
                    IsFeatured = i.IsFeatured,
                    SortOrder = i.SortOrder,
                    AltText = i.AltText
                }).ToList(),
                CreatedAt = item.CreatedAt,
                UpdatedAt = item.UpdatedAt
            };
        }

        // ---- Catalog query helpers -------------------------------------------------------------

        private const string SortNewest = "newest";
        private const string SortOldest = "oldest";
        private const string SortPriceAsc = "price_asc";
        private const string SortPriceDesc = "price_desc";
        private const string SortRelevant = "relevant";
        private const string SortBestSellers = "bestsellers";
        private const string SortName = "name";

        private IQueryable<MarketplaceItem> PublicCatalogQuery() =>
            _context.MarketplaceItems
                .AsNoTracking()
                .Where(i =>
                    i.IsActive
                    && i.Status == ProductStatuses.Published
                    && i.AdminHiddenAt == null);

        /// <summary>Row used to rank listings without materializing entities.</summary>
        private sealed class RankedRow
        {
            public int Id { get; set; }
            public bool IsBestSeller { get; set; }
            public int Sold { get; set; }
            public int Relevance { get; set; }
            public decimal EffectivePrice { get; set; }
            public DateTime CreatedAt { get; set; }
            public string Name { get; set; } = string.Empty;
        }

        private IQueryable<RankedRow> RankRows(IQueryable<MarketplaceItem> query, string? search)
        {
            var now = DateTime.UtcNow;
            var terms = SplitSearchTerms(search);
            var phrase = terms.Count == 0 ? string.Empty : string.Join(' ', terms);
            var hasSearch = phrase.Length > 0;

            return query.Select(i => new RankedRow
            {
                Id = i.Id,
                IsBestSeller = i.IsBestSeller,
                Sold = _context.OrderLineItems
                    .Where(l =>
                        l.ProductId == i.Id
                        && l.Order != null
                        && (l.Order.PaymentStatus == "Paid" || l.Order.Status == "Paid"))
                    .Sum(l => (int?)l.Quantity) ?? 0,
                Relevance = !hasSearch
                    ? 0
                    : (i.Name.ToLower() == phrase ? 8 : 0)
                      + (i.Name.ToLower().StartsWith(phrase) ? 4 : 0)
                      + (i.Name.ToLower().Contains(phrase) ? 4 : 0)
                      + ((i.SearchKeywords != null && i.SearchKeywords.ToLower().Contains(phrase))
                         || (i.Tags != null && i.Tags.ToLower().Contains(phrase)) ? 2 : 0)
                      + (i.Category != null && i.Category.Name.ToLower().Contains(phrase) ? 1 : 0),
                EffectivePrice = i.SalePrice != null
                                 && i.SalePrice > 0
                                 && (i.SaleStartAt == null || i.SaleStartAt <= now)
                                 && (i.SaleEndAt == null || i.SaleEndAt >= now)
                    ? i.SalePrice.Value
                    : i.Price,
                CreatedAt = i.CreatedAt,
                Name = i.Name
            });
        }

        /// <summary>
        /// Best sellers always lead the "default" orderings (relevant, bestsellers, name) and are ranked by
        /// units sold; alphabetical sorting never overrides that priority. Newest / Oldest / price sorts are
        /// explicit buyer choices and sort strictly by their own key.
        /// </summary>
        private static IQueryable<RankedRow> OrderRanked(IQueryable<RankedRow> rows, string sort) => sort switch
        {
            SortNewest => rows.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id),
            SortOldest => rows.OrderBy(r => r.CreatedAt).ThenBy(r => r.Id),
            SortPriceAsc => rows.OrderBy(r => r.EffectivePrice).ThenByDescending(r => r.Id),
            SortPriceDesc => rows.OrderByDescending(r => r.EffectivePrice).ThenByDescending(r => r.Id),
            SortBestSellers => rows
                .OrderByDescending(r => r.IsBestSeller)
                .ThenByDescending(r => r.Sold)
                .ThenByDescending(r => r.CreatedAt)
                .ThenBy(r => r.Id),
            SortName => rows
                .OrderByDescending(r => r.IsBestSeller)
                .ThenByDescending(r => r.Sold)
                .ThenBy(r => r.Name)
                .ThenBy(r => r.Id),
            _ => rows
                .OrderByDescending(r => r.IsBestSeller)
                .ThenByDescending(r => r.Sold)
                .ThenByDescending(r => r.Relevance)
                .ThenByDescending(r => r.CreatedAt)
                .ThenBy(r => r.Id)
        };

        private static string NormalizeSort(string? sort, string defaultSort)
        {
            var key = new string((sort ?? string.Empty)
                .Where(char.IsLetterOrDigit)
                .ToArray())
                .ToLowerInvariant();

            return key switch
            {
                "" => defaultSort,
                "newest" or "new" or "latest" or "created" => SortNewest,
                "oldest" => SortOldest,
                "pricelowhigh" or "priceasc" or "pricelow" or "lowtohigh" => SortPriceAsc,
                "pricehighlow" or "pricedesc" or "pricehigh" or "hightolow" => SortPriceDesc,
                "mostrelevant" or "relevant" or "relevance" => SortRelevant,
                "bestsellers" or "bestseller" or "bestselling" => SortBestSellers,
                "name" or "alphabetical" or "az" => SortName,
                _ => defaultSort
            };
        }

        private async Task<List<MarketplaceItemDto>> LoadInOrderAsync(List<RankedRow> rows)
        {
            if (rows.Count == 0)
            {
                return [];
            }

            var ids = rows.Select(r => r.Id).ToList();
            
            var items = await _context.MarketplaceItems.AsNoTracking().Include(i => i.Images).Where(i => ids.Contains(i.Id)).ToListAsync();
            
            var byId = items.ToDictionary(i => i.Id);
            
            var ordered = ids.Where(byId.ContainsKey).Select(id => byId[id]).ToList();
            
            var soldMap = rows.ToDictionary(r => r.Id, r => r.Sold);
            
            return await MapManyAsync(ordered, soldMap);
        }

        private async Task<Dictionary<int, int>> GetSoldQuantitiesAsync(List<int> productIds)
        {
            if (productIds.Count == 0)
            {
                return new Dictionary<int, int>();
            }

            var rows = await _context.OrderLineItems
                .AsNoTracking()
                .Where(l =>
                    l.ProductId != null
                    && productIds.Contains(l.ProductId.Value)
                    && l.Order != null
                    && (l.Order.PaymentStatus == "Paid" || l.Order.Status == "Paid"))
                .GroupBy(l => l.ProductId!.Value)
                .Select(g => new { ProductId = g.Key, Qty = g.Sum(l => l.Quantity) })
                .ToListAsync();
            return rows.ToDictionary(r => r.ProductId, r => r.Qty);
        }

        private async Task<IQueryable<MarketplaceItem>> ApplyCategoryFilterAsync(IQueryable<MarketplaceItem> query,int? categoryId)
        {
            if (!categoryId.HasValue)
            {
                return query;
            }

            var id = categoryId.Value;

            var childIds = await _context.MarketplaceProductCategories.AsNoTracking()
                .Where(c => c.ParentId == id)
                .Select(c => c.Id)
                .ToListAsync();
            childIds.Add(id);

            return query.Where(i => (i.CategoryId != null && childIds.Contains(i.CategoryId.Value)) || (i.SubcategoryId != null && childIds.Contains(i.SubcategoryId.Value)));
        }

        private static List<string> SplitSearchTerms(string? search)
        {
            if (string.IsNullOrWhiteSpace(search))
            {
                return [];
            }

            return search
                .Trim()
                .ToLowerInvariant()
                .Split([' ', '\t', ',', ';'], StringSplitOptions.RemoveEmptyEntries)
                .Select(t => t.Length > 60 ? t[..60] : t)
                .Distinct()
                .Take(6)
                .ToList();
        }

        /// <summary>
        /// Broad SQL candidate gate via Universal Search Engine helpers (Contains + prefixes),
        /// then fuzzy/weighted scoring is applied in <see cref="BrowseAsync"/> when needed.
        /// </summary>
        private IQueryable<MarketplaceItem> ApplySearchAndStock(IQueryable<MarketplaceItem> query,string? search,bool lowStockOnly)
        {
            var normalized = _searchEngine.Normalize(search);
            if (normalized.HasQuery)
            {
                query = ProductSearchEntityProvider.ApplyBroadCandidateFilter(query, normalized);
            }

            if (lowStockOnly)
            {
                query = query.Where(item =>
                    item.ManageStock
                    && (item.CurrentQuantity - item.ReservedQuantity)
                        <= (item.StockThreshold > 0 ? item.StockThreshold : InventoryDefaults.LowStockThreshold));
            }

            return query;
        }

        private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private sealed record ActorContext(string UserId, bool IsAdmin, bool IsVendor);
    }
}
