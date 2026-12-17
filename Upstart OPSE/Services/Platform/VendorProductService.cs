using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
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
    public class VendorProductService : IVendorProductService
    {
        private static readonly string[] AllowedImageExtensions = [".jpg", ".jpeg", ".png", ".webp"];
        private static readonly string[] AllowedImageMimeTypes =
        [
            "image/jpeg", "image/jpg", "image/png", "image/webp"
        ];
        private const long MaxImageBytes = 5 * 1024 * 1024;
        private const int MaxImagesPerProduct = 8;

        private readonly AppDbContext _context;
        private readonly IRoleService _roleService;
        private readonly IStockAlertService _stockAlerts;
        private readonly IUniversalSearchEngine _searchEngine;
        private readonly string? _publicApiBaseUrl;

        public VendorProductService(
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

        public async Task<PagedResultDto<VendorProductDto>> ListAsync(string actorUserId, VendorProductListQuery query)
        {
            var actor = await RequireManagerAsync(actorUserId);

            return await QueryPagedAsync(actor, query, includeDeleted: false);
        }

        public async Task<VendorProductDto?> GetAsync(string actorUserId, int productId, bool includeHistory = true)
        {
            var actor = await RequireManagerAsync(actorUserId);

            var item = await LoadManagedItemAsync(actor, productId, tracking: false, includeNav: true);

            if (item == null)
            {
                return null;
            }

            return await MapOneAsync(item, includeSensitive: true, includeHistory);
        }

        public async Task<VendorProductDto> CreateAsync(string actorUserId, UpsertVendorProductRequest request)
        {
            var actor = await RequireManagerAsync(actorUserId);

            ValidateUpsertBasics(request, requirePricePositive: false);

            var qty = request.InitialQuantity ?? request.CurrentQuantity ?? 0;

            if (qty < 0)
            {
                throw new InvalidOperationException("Quantity cannot be negative.");
            }

            var current = request.CurrentQuantity ?? qty;

            var initial = request.InitialQuantity ?? Math.Max(qty, current);

            if (current > initial)
            {
                initial = current;
            }

            var slug = await EnsureUniqueSlugAsync(actor.UserId, request.Slug, request.Name, excludeId: null);

            var sku = await EnsureUniqueSkuAsync(actor.UserId, request.Sku, excludeId: null);

            var item = new MarketplaceItem
            {
                VendorId = actor.UserId,
                Name = request.Name.Trim(),
                Slug = slug,
                Sku = sku,
                Status = ProductStatuses.Draft,
                ApprovalStatus = ProductStatuses.Draft,
                IsActive = false,
                InitialQuantity = initial,
                CurrentQuantity = current,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            ApplyUpsertFields(item, request);
            await BestSellerRules.ApplyAppointmentAsync(_context, item, request.IsBestSeller);

            if (request.Images is { Count: > 0 })
            {
                AttachImageInputs(item, request.Images);
            }

            if (request.Variants is { Count: > 0 })
            {
                foreach (var v in request.Variants)
                {
                    item.Variants.Add(MapVariantEntity(v));
                }
            }

            _context.MarketplaceItems.Add(item);

            await _context.SaveChangesAsync();

            if (current > 0)
            {
                _context.InventoryTransactions.Add(new InventoryTransaction
                {
                    ProductId = item.Id,
                    VendorId = actor.UserId,
                    TransactionType = InventoryMovementTypes.Seed,
                    PreviousQuantity = 0,
                    NewQuantity = current,
                    QuantityChanged = current,
                    UnitValue = item.Price,
                    LineValue = item.Price * current,
                    Reason = "Initial stock",
                    Notes = "Initial stock",
                    CreatedBy = actor.UserId,
                    CreatedAt = DateTime.UtcNow
                });
            }

            AddActivity(item, actor.UserId, "Created", "Product created as draft.");

            await _context.SaveChangesAsync();

            return await ReloadAndMapAsync(actor, item.Id);
        }

        public async Task<VendorProductDto> UpdateAsync(string actorUserId, int productId, UpsertVendorProductRequest request)
        {
            var actor = await RequireManagerAsync(actorUserId);

            ValidateUpsertBasics(request, requirePricePositive: false);

            var item = await LoadManagedItemAsync(actor, productId, tracking: true, includeNav: true) ?? throw new InvalidOperationException("Product not found.");

            var wasApprovedOrPublished = string.Equals(item.ApprovalStatus, ProductStatuses.Approved, StringComparison.OrdinalIgnoreCase) || string.Equals(item.Status, ProductStatuses.Published, StringComparison.OrdinalIgnoreCase) || string.Equals(item.ApprovalStatus, ProductStatuses.Published, StringComparison.OrdinalIgnoreCase) || string.Equals(item.Status, ProductStatuses.Approved, StringComparison.OrdinalIgnoreCase);

            var materialChanged = IsMaterialChange(item, request);

            item.Name = request.Name.Trim();

            item.Slug = await EnsureUniqueSlugAsync(actor.UserId, request.Slug, request.Name, item.Id);

            item.Sku = await EnsureUniqueSkuAsync(actor.UserId, request.Sku, item.Id);

            ApplyUpsertFields(item, request);
            await BestSellerRules.ApplyAppointmentAsync(_context, item, request.IsBestSeller);

            if (request.Images != null)
            {
                _context.InventoryImages.RemoveRange(item.Images);
                item.Images.Clear();
                AttachImageInputs(item, request.Images);
            }

            if (request.Variants != null)
            {
                _context.ProductVariants.RemoveRange(item.Variants);

                item.Variants.Clear();

                foreach (var v in request.Variants)
                {
                    item.Variants.Add(MapVariantEntity(v));
                }
            }

            if (wasApprovedOrPublished && materialChanged)
            {
                var from = item.ApprovalStatus;

                item.ApprovalStatus = ProductStatuses.PendingApproval;

                item.Status = ProductStatuses.PendingApproval;

                item.IsActive = false;

                item.RejectionReason = null;

                AddApprovalHistory(item, actor.UserId, from, ProductStatuses.PendingApproval, "Material edit requires re-approval.");
                
                AddActivity(item, actor.UserId, "ReapprovalRequired", "Material changes reset product to pending approval.");
            }
            else
            {
                AddActivity(item, actor.UserId, "Updated", "Product details updated.");
            }

            item.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return await ReloadAndMapAsync(actor, item.Id);
        }

        public async Task<VendorProductDto> DuplicateAsync(string actorUserId, int productId)
        {
            var actor = await RequireManagerAsync(actorUserId);

            var source = await LoadManagedItemAsync(actor, productId, tracking: false, includeNav: true) ?? throw new InvalidOperationException("Product not found.");

            var baseName = source.Name.Trim();

            if (!baseName.EndsWith("(Copy)", StringComparison.OrdinalIgnoreCase))
            {
                baseName = $"{baseName} (Copy)";
            }

            var suffix = $"-copy-{Guid.NewGuid():N}"[..12];
            
            var slugSeed = string.IsNullOrWhiteSpace(source.Slug) ? baseName : $"{source.Slug}{suffix}";
            
            var skuSeed = string.IsNullOrWhiteSpace(source.Sku) ? null : $"{source.Sku}{suffix}";

            var copy = new MarketplaceItem
            {
                VendorId = actor.UserId,
                Name = baseName.Length > 200 ? baseName[..200] : baseName,
                Slug = await EnsureUniqueSlugAsync(actor.UserId, slugSeed, baseName, null),
                Sku = await EnsureUniqueSkuAsync(actor.UserId, skuSeed, null),
                ShortDescription = source.ShortDescription,
                Description = source.Description,
                ProductType = source.ProductType,
                CategoryId = source.CategoryId,
                SubcategoryId = source.SubcategoryId,
                BrandId = source.BrandId,
                Barcode = source.Barcode,
                Tags = source.Tags,
                SearchKeywords = source.SearchKeywords,
                Price = source.Price,
                SalePrice = source.SalePrice,
                CostPrice = source.CostPrice,
                WholesalePrice = source.WholesalePrice,
                Currency = source.Currency,
                TaxRate = source.TaxRate,
                SaleStartAt = source.SaleStartAt,
                SaleEndAt = source.SaleEndAt,
                InitialQuantity = source.InitialQuantity,
                CurrentQuantity = source.CurrentQuantity,
                ReservedQuantity = 0,
                StockThreshold = source.StockThreshold,
                AllowBackorders = source.AllowBackorders,
                ManageStock = source.ManageStock,
                UnitOfMeasure = source.UnitOfMeasure,
                Weight = source.Weight,
                WeightUnit = source.WeightUnit,
                Length = source.Length,
                Width = source.Width,
                Height = source.Height,
                DimensionUnit = source.DimensionUnit,
                ShippingRequired = source.ShippingRequired,
                FreeShipping = source.FreeShipping,
                ShippingClass = source.ShippingClass,
                ProcessingTimeDays = source.ProcessingTimeDays,
                SeoTitle = source.SeoTitle,
                SeoDescription = source.SeoDescription,
                SeoKeywords = source.SeoKeywords,
                CanonicalUrl = source.CanonicalUrl,
                SpecificationsJson = source.SpecificationsJson,
                Status = ProductStatuses.Draft,
                ApprovalStatus = ProductStatuses.Draft,
                IsActive = false,
                PublishedAt = null,
                RejectionReason = null,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            foreach (var img in source.Images.OrderBy(i => i.SortOrder))
            {
                copy.Images.Add(new InventoryImage
                {
                    ImageUrl = img.ImageUrl,
                    SortOrder = img.SortOrder,
                    IsFeatured = img.IsFeatured,
                    AltText = img.AltText,
                    CreatedAt = DateTime.UtcNow
                });
            }

            foreach (var v in source.Variants)
            {
                copy.Variants.Add(new ProductVariant
                {
                    Name = v.Name,
                    Sku = string.IsNullOrWhiteSpace(v.Sku) ? null : $"{v.Sku}{suffix}",
                    Price = v.Price,
                    SalePrice = v.SalePrice,
                    Quantity = v.Quantity,
                    IsActive = v.IsActive,
                    ImageUrl = v.ImageUrl,
                    AttributesJson = v.AttributesJson,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
            }

            _context.MarketplaceItems.Add(copy);

            await _context.SaveChangesAsync();

            AddActivity(copy, actor.UserId, "Duplicated", $"Duplicated from product #{source.Id}.");

            await _context.SaveChangesAsync();

            return await ReloadAndMapAsync(actor, copy.Id);
        }

        public async Task ArchiveAsync(string actorUserId, int productId)
        {
            var actor = await RequireManagerAsync(actorUserId);
            
            var item = await LoadManagedItemAsync(actor, productId, tracking: true, includeNav: false) ?? throw new InvalidOperationException("Product not found.");

            var from = item.Status;
            item.Status = ProductStatuses.Archived;
            item.IsActive = false;
            item.UpdatedAt = DateTime.UtcNow;
            AddActivity(item, actor.UserId, "Archived", $"Status changed from {from} to Archived.");
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(string actorUserId, int productId)
        {
            var actor = await RequireManagerAsync(actorUserId);
            var item = await LoadManagedItemAsync(actor, productId, tracking: true, includeNav: false) ?? throw new InvalidOperationException("Product not found.");

            var from = item.Status;
            item.Status = ProductStatuses.Deleted;
            item.IsActive = false;
            item.UpdatedAt = DateTime.UtcNow;
            AddActivity(item, actor.UserId, "Deleted", $"Status changed from {from} to Deleted.");
            await _context.SaveChangesAsync();
        }

        public async Task<VendorProductDto> SubmitForApprovalAsync(string actorUserId, int productId)
        {
            var actor = await RequireManagerAsync(actorUserId);
            var item = await LoadManagedItemAsync(actor, productId, tracking: true, includeNav: true) ?? throw new InvalidOperationException("Product not found.");

            if (string.IsNullOrWhiteSpace(item.Name))
            {
                throw new InvalidOperationException("Product name is required before submit.");
            }

            if (item.Price <= 0)
            {
                throw new InvalidOperationException("Price must be greater than zero to submit.");
            }

            if (!item.CategoryId.HasValue)
            {
                throw new InvalidOperationException("Category is required before submit.");
            }

            if (item.Images.Count == 0)
            {
                throw new InvalidOperationException("At least one image is required before submit.");
            }

            if (item.SalePrice.HasValue && item.SalePrice.Value > item.Price)
            {
                throw new InvalidOperationException("Sale price cannot exceed price.");
            }

            var from = item.ApprovalStatus;

            item.ApprovalStatus = ProductStatuses.PendingApproval;

            item.Status = ProductStatuses.PendingApproval;

            item.RejectionReason = null;

            item.IsActive = false;

            item.UpdatedAt = DateTime.UtcNow;

            AddApprovalHistory(item, actor.UserId, from, ProductStatuses.PendingApproval, null);

            AddActivity(item, actor.UserId, "Submitted", "Submitted for approval.");

            await _context.SaveChangesAsync();

            return await ReloadAndMapAsync(actor, item.Id);
        }

        public async Task<VendorProductDto> PublishAsync(string actorUserId, int productId)
        {
            var actor = await RequireManagerAsync(actorUserId);

            var item = await LoadManagedItemAsync(actor, productId, tracking: true, includeNav: true) ?? throw new InvalidOperationException("Product not found.");

            var approved = string.Equals(item.ApprovalStatus, ProductStatuses.Approved, StringComparison.OrdinalIgnoreCase) || string.Equals(item.Status, ProductStatuses.Approved, StringComparison.OrdinalIgnoreCase) || string.Equals(item.ApprovalStatus, ProductStatuses.Published, StringComparison.OrdinalIgnoreCase);

            if (!approved && !actor.IsAdmin)
            {
                throw new InvalidOperationException("Only approved products can be published.");
            }

            var from = item.Status;

            item.Status = ProductStatuses.Published;

            item.ApprovalStatus = ProductStatuses.Approved;

            item.IsActive = true;

            item.PublishedAt ??= DateTime.UtcNow;

            item.UpdatedAt = DateTime.UtcNow;

            AddApprovalHistory(item, actor.UserId, from, ProductStatuses.Published, null);

            AddActivity(item, actor.UserId, "Published", "Product published.");

            await _context.SaveChangesAsync();

            return await ReloadAndMapAsync(actor, item.Id);
        }

        public async Task ActivateAsync(string actorUserId, int productId, bool active)
        {
            var actor = await RequireManagerAsync(actorUserId);

            var item = await LoadManagedItemAsync(actor, productId, tracking: true, includeNav: false) ?? throw new InvalidOperationException("Product not found.");

            ApplyActiveState(item, actor.UserId, active, bulk: false);

            item.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        public async Task BulkSetActiveAsync(string actorUserId, IEnumerable<int> productIds, bool active)
        {
            var actor = await RequireManagerAsync(actorUserId);

            var ids = productIds?.Distinct().ToList() ?? [];

            if (ids.Count == 0)
            {
                return;
            }

            var items = await _context.MarketplaceItems.Where(i => ids.Contains(i.Id) && i.Status != ProductStatuses.Deleted).ToListAsync();

            foreach (var item in items)
            {
                if (!actor.IsAdmin && item.VendorId != actor.UserId)
                {
                    continue;
                }

                try
                {
                    ApplyActiveState(item, actor.UserId, active, bulk: true);
                    item.UpdatedAt = DateTime.UtcNow;
                }
                catch (InvalidOperationException)
                {
                    // Skip products that are not eligible in bulk mode.
                }
            }

            await _context.SaveChangesAsync();
        }

        public async Task BulkArchiveAsync(string actorUserId, IEnumerable<int> productIds)
        {
            var actor = await RequireManagerAsync(actorUserId);

            var ids = productIds?.Distinct().ToList() ?? [];

            if (ids.Count == 0)
            {
                return;
            }

            var items = await _context.MarketplaceItems.Where(i => ids.Contains(i.Id) && i.Status != ProductStatuses.Deleted).ToListAsync();

            foreach (var item in items)
            {
                if (!actor.IsAdmin && item.VendorId != actor.UserId)
                {
                    continue;
                }

                item.Status = ProductStatuses.Archived;
                item.IsActive = false;
                item.UpdatedAt = DateTime.UtcNow;
                AddActivity(item, actor.UserId, "Archived", "Bulk archived.");
            }

            await _context.SaveChangesAsync();
        }

        public async Task<VendorProductDto> AddImagesAsync(string actorUserId,int productId,IFormFileCollection files,IWebHostEnvironment env)
        {
            var actor = await RequireManagerAsync(actorUserId);

            var item = await LoadManagedItemAsync(actor, productId, tracking: true, includeNav: true) ?? throw new InvalidOperationException("Product not found.");

            if (files == null || files.Count == 0)
            {
                throw new InvalidOperationException("At least one image file is required.");
            }

            var incoming = files.Where(f => f != null && f.Length > 0).ToList();

            if (incoming.Count == 0)
            {
                throw new InvalidOperationException("At least one valid image file is required.");
            }

            if (item.Images.Count + incoming.Count > MaxImagesPerProduct)
            {
                throw new InvalidOperationException($"A product can have at most {MaxImagesPerProduct} images.");
            }

            var wasLive = string.Equals(item.ApprovalStatus, ProductStatuses.Approved, StringComparison.OrdinalIgnoreCase) || string.Equals(item.Status, ProductStatuses.Published, StringComparison.OrdinalIgnoreCase);

            var uploaded = 0;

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
                uploaded++;
            }

            if (wasLive)
            {
                var from = item.ApprovalStatus;
                item.ApprovalStatus = ProductStatuses.PendingApproval;
                item.Status = ProductStatuses.PendingApproval;
                item.IsActive = false;
                AddApprovalHistory(item, actor.UserId, from, ProductStatuses.PendingApproval, "Image changes require re-approval.");
            }

            item.UpdatedAt = DateTime.UtcNow;

            AddActivity(item, actor.UserId, "ImagesAdded", $"{uploaded} image(s) added.");

            await _context.SaveChangesAsync();

            return await ReloadAndMapAsync(actor, item.Id);
        }

        public async Task DeleteImageAsync(string actorUserId, int productId, int imageId)
        {
            var actor = await RequireManagerAsync(actorUserId);
            var item = await LoadManagedItemAsync(actor, productId, tracking: true, includeNav: true) ?? throw new InvalidOperationException("Product not found.");

            var image = item.Images.FirstOrDefault(i => i.Id == imageId) ?? throw new InvalidOperationException("Image not found.");

            var wasLive = string.Equals(item.ApprovalStatus, ProductStatuses.Approved, StringComparison.OrdinalIgnoreCase) || string.Equals(item.Status, ProductStatuses.Published, StringComparison.OrdinalIgnoreCase);

            _context.InventoryImages.Remove(image);

            item.Images.Remove(image);

            if (wasLive)
            {
                var from = item.ApprovalStatus;
                item.ApprovalStatus = ProductStatuses.PendingApproval;
                item.Status = ProductStatuses.PendingApproval;
                item.IsActive = false;
                AddApprovalHistory(item, actor.UserId, from, ProductStatuses.PendingApproval, "Image changes require re-approval.");
            }

            item.UpdatedAt = DateTime.UtcNow;

            AddActivity(item, actor.UserId, "ImageDeleted", $"Image #{imageId} deleted.");

            await _context.SaveChangesAsync();
        }

        public async Task UpdateImageMetaAsync(string actorUserId,int productId,int imageId,UpdateImageMetaRequest request)
        {
            var actor = await RequireManagerAsync(actorUserId);

            var item = await LoadManagedItemAsync(actor, productId, tracking: true, includeNav: true) ?? throw new InvalidOperationException("Product not found.");

            var image = item.Images.FirstOrDefault(i => i.Id == imageId) ?? throw new InvalidOperationException("Image not found.");

            if (request.IsFeatured.HasValue)
            {
                if (request.IsFeatured.Value)
                {
                    foreach (var img in item.Images)
                    {
                        img.IsFeatured = img.Id == imageId;
                    }
                }
                else
                {
                    image.IsFeatured = false;
                }
            }

            if (request.AltText != null)
            {
                image.AltText = NormalizeOptional(request.AltText);
            }

            if (request.SortOrder.HasValue)
            {
                image.SortOrder = request.SortOrder.Value;
            }

            item.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        public async Task ReorderImagesAsync(string actorUserId, int productId, ReorderImagesRequest request)
        {
            var actor = await RequireManagerAsync(actorUserId);
            var item = await LoadManagedItemAsync(actor, productId, tracking: true, includeNav: true) ?? throw new InvalidOperationException("Product not found.");

            var order = request.ImageIdsInOrder ?? [];

            for (var i = 0; i < order.Count; i++)
            {
                var img = item.Images.FirstOrDefault(x => x.Id == order[i]);
            
                if (img != null)
                {
                    img.SortOrder = i;
                }
            }

            item.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
        }

        public async Task<PagedResultDto<VendorProductDto>> ListInventoryAsync(string actorUserId,VendorProductListQuery query)
        {
            var actor = await RequireManagerAsync(actorUserId);

            query.SortBy ??= "stock";
            
            return await QueryPagedAsync(actor, query, includeDeleted: false);
        }

        public async Task<VendorProductDto> AdjustInventoryAsync(string actorUserId,TypedInventoryAdjustRequest request)
        {
            var actor = await RequireManagerAsync(actorUserId);

            var item = await LoadManagedItemAsync(actor, request.ProductId, tracking: true, includeNav: true) ?? throw new InvalidOperationException("Product not found.");

            if (!string.IsNullOrWhiteSpace(request.RowVersion))
            {
                byte[] expected;
                try
                {
                    expected = Convert.FromBase64String(request.RowVersion);
                }
                catch (FormatException)
                {
                    throw new InvalidOperationException("Invalid RowVersion format.");
                }

                if (item.RowVersion == null || !item.RowVersion.SequenceEqual(expected))
                {
                    throw new InvalidOperationException("Concurrency conflict: the product was modified by another user. Refresh and try again.");
                }
            }

            var movement = (request.MovementType ?? InventoryMovementTypes.Add).Trim();
            
            if (request.Quantity < 0 && !string.Equals(movement, InventoryMovementTypes.Correct, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Quantity must be zero or greater for this movement type.");
            }

            var previousQty = item.CurrentQuantity;
            var previousReserved = item.ReservedQuantity;
            var nextQty = previousQty;
            var nextReserved = previousReserved;
            var delta = 0;

            switch (movement.ToLowerInvariant())
            {
                case "add":
                    movement = InventoryMovementTypes.Add;
                    nextQty = previousQty + request.Quantity;
                    delta = request.Quantity;
                    break;

                case "remove":
                    movement = InventoryMovementTypes.Remove;
                    nextQty = previousQty - request.Quantity;
                    delta = -request.Quantity;
                    break;
                
                case "correct":
                    movement = InventoryMovementTypes.Correct;
                    nextQty = request.Quantity;
                    delta = nextQty - previousQty;
                    break;
                
                case "return":
                    movement = InventoryMovementTypes.Return;
                    nextQty = previousQty + request.Quantity;
                    delta = request.Quantity;
                    break;
                
                case "reserve":
                    movement = InventoryMovementTypes.Reserve;
                
                    if (request.Quantity <= 0)
                    {
                        throw new InvalidOperationException("Reserve quantity must be greater than zero.");
                    }

                    if (!item.AllowBackorders && previousQty - previousReserved - request.Quantity < 0)
                    {
                        throw new InvalidOperationException("Insufficient available stock to reserve.");
                    }

                    nextReserved = previousReserved + request.Quantity;
                    delta = 0;
                    break;

                case "release":
                    movement = InventoryMovementTypes.Release;
                    if (request.Quantity <= 0)
                    {
                        throw new InvalidOperationException("Release quantity must be greater than zero.");
                    }

                    nextReserved = previousReserved - request.Quantity;
                    if (nextReserved < 0)
                    {
                        throw new InvalidOperationException("Reserved quantity cannot go below zero.");
                    }

                    delta = 0;
                    break;

                default:
                    throw new InvalidOperationException("Movement type must be Add, Remove, Correct, Return, Reserve, or Release.");
            }

            if (nextQty < 0 && !item.AllowBackorders)
            {
                throw new InvalidOperationException("Stock cannot go below zero unless backorders are allowed.");
            }

            if (nextQty > item.InitialQuantity)
            {
                item.InitialQuantity = nextQty;
            }

            item.CurrentQuantity = nextQty;
            item.ReservedQuantity = nextReserved;
            item.UpdatedAt = DateTime.UtcNow;

            var absDelta = Math.Abs(delta);
            var lineValue = item.Price * absDelta;
            _context.InventoryTransactions.Add(new InventoryTransaction
            {
                ProductId = item.Id,
                VendorId = item.VendorId,
                TransactionType = movement,
                PreviousQuantity = previousQty,
                NewQuantity = nextQty,
                QuantityChanged = delta != 0
                    ? delta
                    : (movement == InventoryMovementTypes.Reserve
                        ? request.Quantity
                        : movement == InventoryMovementTypes.Release
                            ? -request.Quantity
                            : 0),
                UnitValue = item.Price,
                LineValue = delta < 0 ? -lineValue : (delta > 0 ? lineValue : 0),
                Reason = NormalizeOptional(request.Reason),
                Notes = NormalizeOptional(request.Notes),
                ReferenceId = NormalizeOptional(request.ReferenceId),
                CreatedBy = actor.UserId,
                CreatedAt = DateTime.UtcNow
            });

            AddActivity(item, actor.UserId, "InventoryAdjusted",
                $"{movement}: qty {previousQty} → {nextQty}, reserved {previousReserved} → {nextReserved}.");
            await _context.SaveChangesAsync();
            await _stockAlerts.EvaluateAfterStockChangeAsync(item);

            return await ReloadAndMapAsync(actor, item.Id);
        }

        public async Task<PagedResultDto<InventoryMovementDto>> ListMovementsAsync(string actorUserId,int? productId,int page,int pageSize)
        {
            var actor = await RequireManagerAsync(actorUserId);

            page = Math.Max(1, page);

            pageSize = Math.Clamp(pageSize, 1, 100);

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

            var total = await query.CountAsync();
            var rows = await query
                .OrderByDescending(t => t.CreatedAt)
                .ThenByDescending(t => t.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var productIds = rows.Select(r => r.ProductId).Distinct().ToList();

            var products = await _context.MarketplaceItems.AsNoTracking()
                .Where(p => productIds.Contains(p.Id))
                .Select(p => new { p.Id, p.Name, p.Sku })
                .ToDictionaryAsync(p => p.Id);

            return new PagedResultDto<InventoryMovementDto>
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = total,
                Items = rows.Select(t =>
                {
                    products.TryGetValue(t.ProductId, out var p);
                    return new InventoryMovementDto
                    {
                        Id = t.Id,
                        ProductId = t.ProductId,
                        ProductName = p?.Name,
                        Sku = p?.Sku,
                        VendorId = t.VendorId,
                        TransactionType = t.TransactionType,
                        PreviousQuantity = t.PreviousQuantity,
                        NewQuantity = t.NewQuantity,
                        QuantityChanged = t.QuantityChanged,
                        Reason = t.Reason,
                        Notes = t.Notes,
                        ReferenceId = t.ReferenceId,
                        CreatedBy = t.CreatedBy,
                        CreatedAt = t.CreatedAt
                    };
                }).ToList()
            };
        }

        public async Task<List<VendorProductDto>> GetLowStockAsync(string actorUserId)
        {
            var actor = await RequireManagerAsync(actorUserId);
            var query = _context.MarketplaceItems
                .AsNoTracking()
                .Include(i => i.Images)
                .Include(i => i.Variants)
                .Include(i => i.Category)
                .Include(i => i.Subcategory)
                .Include(i => i.Brand)
                .Where(i =>
                    i.Status != ProductStatuses.Deleted
                    && i.Status != ProductStatuses.Archived
                    && i.ManageStock
                    && (i.CurrentQuantity - i.ReservedQuantity)
                        <= (i.StockThreshold > 0 ? i.StockThreshold : InventoryDefaults.LowStockThreshold));

            if (!actor.IsAdmin)
            {
                query = query.Where(i => i.VendorId == actor.UserId);
            }

            var items = await query.OrderBy(i => i.CurrentQuantity).Take(200).ToListAsync();

            return await MapManyAsync(items, includeSensitive: true, includeHistory: false);
        }

        public async Task<VendorDashboardSummaryDto> GetDashboardSummaryAsync(string actorUserId)
        {
            var actor = await RequireManagerAsync(actorUserId);
            var query = _context.MarketplaceItems.AsNoTracking().Where(i => i.Status != ProductStatuses.Deleted);

            if (!actor.IsAdmin)
            {
                query = query.Where(i => i.VendorId == actor.UserId);
            }

            var items = await query.Select(i => new
            {
                i.IsActive,
                i.Status,
                i.ApprovalStatus,
                i.CurrentQuantity,
                i.StockThreshold,
                i.ManageStock,
                i.Price,
                i.CostPrice
            }).ToListAsync();

            return new VendorDashboardSummaryDto
            {
                TotalProducts = items.Count,
                ActiveProducts = items.Count(i => i.IsActive),
                DraftProducts = items.Count(i =>
                    string.Equals(i.Status, ProductStatuses.Draft, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(i.ApprovalStatus, ProductStatuses.Draft, StringComparison.OrdinalIgnoreCase)),
                PendingApproval = items.Count(i =>
                    string.Equals(i.ApprovalStatus, ProductStatuses.PendingApproval, StringComparison.OrdinalIgnoreCase)),
                RejectedProducts = items.Count(i =>
                    string.Equals(i.ApprovalStatus, ProductStatuses.Rejected, StringComparison.OrdinalIgnoreCase)),
                OutOfStock = items.Count(i => i.ManageStock && i.CurrentQuantity <= 0),
                LowStock = items.Count(i =>
                    i.ManageStock
                    && i.CurrentQuantity > 0
                    && i.CurrentQuantity <= (i.StockThreshold > 0 ? i.StockThreshold : InventoryDefaults.LowStockThreshold)),
                TotalInventoryValue = items.Sum(i => (i.CostPrice ?? i.Price) * Math.Max(0, i.CurrentQuantity))
            };
        }

        public async Task<VendorDashboardActivityDto> GetDashboardActivityAsync(string actorUserId)
        {
            var actor = await RequireManagerAsync(actorUserId);

            IQueryable<MarketplaceItem> Base()
            {
                var q = _context.MarketplaceItems.AsNoTracking()
                    .Include(i => i.Images)
                    .Include(i => i.Variants)
                    .Include(i => i.Category)
                    .Include(i => i.Brand)
                    .Where(i => i.Status != ProductStatuses.Deleted);

                if (!actor.IsAdmin)
                {
                    q = q.Where(i => i.VendorId == actor.UserId);
                }

                return q;
            }

            var recentlyCreated = await Base().OrderByDescending(i => i.CreatedAt).Take(5).ToListAsync();

            var recentlyUpdated = await Base().OrderByDescending(i => i.UpdatedAt).Take(5).ToListAsync();

            var awaiting = await Base().Where(i => i.ApprovalStatus == ProductStatuses.PendingApproval).OrderByDescending(i => i.UpdatedAt).Take(10).ToListAsync();

            var txQuery = _context.InventoryTransactions.AsNoTracking().AsQueryable();

            if (!actor.IsAdmin)
            {
                txQuery = txQuery.Where(t => t.VendorId == actor.UserId);
            }

            var recentTx = await txQuery.OrderByDescending(t => t.CreatedAt).Take(10).ToListAsync();

            var pids = recentTx.Select(t => t.ProductId).Distinct().ToList();

            var names = await _context.MarketplaceItems.AsNoTracking().Where(p => pids.Contains(p.Id)).Select(p => new { p.Id, p.Name, p.Sku }).ToDictionaryAsync(p => p.Id);

            return new VendorDashboardActivityDto
            {
                RecentlyCreated = await MapManyAsync(recentlyCreated, true, false),
                RecentlyUpdated = await MapManyAsync(recentlyUpdated, true, false),
                AwaitingApproval = await MapManyAsync(awaiting, true, false),
                RecentInventoryChanges = recentTx.Select(t =>
                {
                    names.TryGetValue(t.ProductId, out var p);
                    return new InventoryMovementDto
                    {
                        Id = t.Id,
                        ProductId = t.ProductId,
                        ProductName = p?.Name,
                        Sku = p?.Sku,
                        VendorId = t.VendorId,
                        TransactionType = t.TransactionType,
                        PreviousQuantity = t.PreviousQuantity,
                        NewQuantity = t.NewQuantity,
                        QuantityChanged = t.QuantityChanged,
                        Reason = t.Reason,
                        Notes = t.Notes,
                        ReferenceId = t.ReferenceId,
                        CreatedBy = t.CreatedBy,
                        CreatedAt = t.CreatedAt
                    };
                }).ToList()
            };
        }

        public async Task<PagedResultDto<VendorProductDto>> ListPendingApprovalsAsync(int page,int pageSize,string? search)
        {
            page = Math.Max(1, page);

            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = _context.MarketplaceItems.AsNoTracking()
                .Include(i => i.Images)
                .Include(i => i.Variants)
                .Include(i => i.Category)
                .Include(i => i.Subcategory)
                .Include(i => i.Brand)
                .Where(i => i.Status != ProductStatuses.Deleted&& i.ApprovalStatus == ProductStatuses.PendingApproval);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var normalized = _searchEngine.Normalize(search);
                query = ProductSearchEntityProvider.ApplyBroadCandidateFilter(query, normalized);
                var candidates = await query.Take(500).ToListAsync();
                var ranked = _searchEngine.RankDocuments(
                    candidates.Select(ProductSearchEntityProvider.Map),
                    search);
                var orderedIds = ranked
                    .Select(h => int.TryParse(h.Document.Id, out var id) ? id : 0)
                    .Where(id => id > 0)
                    .ToList();
                var byId = candidates.ToDictionary(c => c.Id);
                var pageIds = orderedIds.Skip((page - 1) * pageSize).Take(pageSize).ToList();
                var rankedItems = pageIds.Where(byId.ContainsKey).Select(id => byId[id]).ToList();

                return new PagedResultDto<VendorProductDto>
                {
                    Page = page,
                    PageSize = pageSize,
                    TotalCount = orderedIds.Count,
                    Items = await MapManyAsync(rankedItems, includeSensitive: true, includeHistory: false)
                };
            }

            var total = await query.CountAsync();
            var items = await query.OrderByDescending(i => i.UpdatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            return new PagedResultDto<VendorProductDto>
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = total,
                Items = await MapManyAsync(items, includeSensitive: true, includeHistory: false)
            };
        }

        public async Task<VendorProductDto> ApproveAsync(string adminUserId, int productId, bool autoPublish = true)
        {
            var actor = await RequireAdminAsync(adminUserId);
            var item = await _context.MarketplaceItems.Include(i => i.Images).Include(i => i.Variants)
                .FirstOrDefaultAsync(i => i.Id == productId && i.Status != ProductStatuses.Deleted)
                ?? throw new InvalidOperationException("Product not found.");

            var from = item.ApprovalStatus;

            item.ApprovalStatus = ProductStatuses.Approved;

            item.RejectionReason = null;

            item.UpdatedAt = DateTime.UtcNow;

            AddApprovalHistory(item, actor.UserId, from, ProductStatuses.Approved, null);

            AddActivity(item, actor.UserId, "Approved", "Product approved by admin.");

            if (autoPublish)
            {
                item.Status = ProductStatuses.Published;
                item.IsActive = true;
                item.PublishedAt = DateTime.UtcNow;
                AddApprovalHistory(item, actor.UserId, ProductStatuses.Approved, ProductStatuses.Published, "Auto-published after approval.");
                AddActivity(item, actor.UserId, "Published", "Auto-published after approval.");
            }
            else
            {
                item.Status = ProductStatuses.Approved;
                item.IsActive = false;
            }

            await _context.SaveChangesAsync();
            return await ReloadAndMapAsync(actor, item.Id);
        }

        public async Task<VendorProductDto> RejectAsync(string adminUserId, int productId, string reason)
        {
            var actor = await RequireAdminAsync(adminUserId);
            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new InvalidOperationException("Rejection reason is required.");
            }

            var item = await _context.MarketplaceItems.Include(i => i.Images).Include(i => i.Variants)
                .FirstOrDefaultAsync(i => i.Id == productId && i.Status != ProductStatuses.Deleted)
                ?? throw new InvalidOperationException("Product not found.");

            var from = item.ApprovalStatus;

            item.ApprovalStatus = ProductStatuses.Rejected;

            item.Status = ProductStatuses.Rejected;

            item.RejectionReason = reason.Trim();

            item.IsActive = false;

            item.UpdatedAt = DateTime.UtcNow;

            AddApprovalHistory(item, actor.UserId, from, ProductStatuses.Rejected, reason.Trim());

            AddActivity(item, actor.UserId, "Rejected", reason.Trim());

            await _context.SaveChangesAsync();

            return await ReloadAndMapAsync(actor, item.Id);
        }

        public async Task<List<CategoryLookupDto>> GetCategoriesAsync()
        {
            var cats = await _context.MarketplaceProductCategories.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.SortOrder).ThenBy(c => c.Name).ToListAsync();

            var lookup = cats.ToDictionary(c => c.Id, c => new CategoryLookupDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Slug = c.Slug,
                    ParentId = c.ParentId,
                    SortOrder = c.SortOrder
                });

            var roots = new List<CategoryLookupDto>();

            foreach (var dto in lookup.Values)
            {
                if (dto.ParentId.HasValue && lookup.TryGetValue(dto.ParentId.Value, out var parent))
                {
                    parent.Children.Add(dto);
                }
                else
                {
                    roots.Add(dto);
                }
            }

            return roots;
        }

        public async Task<List<BrandLookupDto>> GetBrandsAsync()
        {
            return await _context.MarketplaceBrands.AsNoTracking().Where(b => b.IsActive).OrderBy(b => b.Name).Select(b => new BrandLookupDto
                {
                    Id = b.Id,
                    Name = b.Name,
                    Slug = b.Slug
                }).ToListAsync();
        }

        public async Task<List<VendorProductVariantDto>> ListVariantsAsync(string actorUserId, int productId)
        {
            var actor = await RequireManagerAsync(actorUserId);

            await EnsureCanAccessProductAsync(actor, productId);

            var variants = await _context.ProductVariants.AsNoTracking().Where(v => v.ProductId == productId).OrderBy(v => v.Name).ToListAsync();

            return variants.Select(MapVariantDto).ToList();
        }

        public async Task<VendorProductVariantDto> UpsertVariantAsync(string actorUserId,int productId,VendorProductVariantInput input)
        {
            var actor = await RequireManagerAsync(actorUserId);
            var item = await LoadManagedItemAsync(actor, productId, tracking: true, includeNav: true) ?? throw new InvalidOperationException("Product not found.");

            if (string.IsNullOrWhiteSpace(input.Name))
            {
                throw new InvalidOperationException("Variant name is required.");
            }

            if (input.SalePrice.HasValue && input.Price.HasValue && input.SalePrice > input.Price)
            {
                throw new InvalidOperationException("Variant sale price cannot exceed price.");
            }

            ProductVariant variant;

            if (input.Id.HasValue)
            {
                variant = item.Variants.FirstOrDefault(v => v.Id == input.Id.Value) ?? throw new InvalidOperationException("Variant not found.");

                
                variant.Name = input.Name.Trim();

                variant.Sku = NormalizeOptional(input.Sku);
                
                variant.Price = input.Price;
                
                variant.SalePrice = input.SalePrice;
                
                variant.Quantity = input.Quantity;
                
                variant.IsActive = input.IsActive;
                
                variant.ImageUrl = NormalizeOptional(input.ImageUrl);
                
                variant.AttributesJson = NormalizeOptional(input.AttributesJson);
                
                variant.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                variant = MapVariantEntity(input);

                item.Variants.Add(variant);
            }

            item.UpdatedAt = DateTime.UtcNow;

            AddActivity(item, actor.UserId, "VariantUpserted", $"Variant '{variant.Name}' saved.");

            await _context.SaveChangesAsync();

            return MapVariantDto(variant);
        }

        public async Task DeleteVariantAsync(string actorUserId, int productId, int variantId)
        {
            var actor = await RequireManagerAsync(actorUserId);
            var item = await LoadManagedItemAsync(actor, productId, tracking: true, includeNav: true) ?? throw new InvalidOperationException("Product not found.");

            var variant = item.Variants.FirstOrDefault(v => v.Id == variantId) ?? throw new InvalidOperationException("Variant not found.");

            _context.ProductVariants.Remove(variant);

            item.Variants.Remove(variant);

            item.UpdatedAt = DateTime.UtcNow;

            AddActivity(item, actor.UserId, "VariantDeleted", $"Variant #{variantId} deleted.");

            await _context.SaveChangesAsync();
        }

        public async Task<byte[]> ExportCsvAsync(string actorUserId, VendorProductListQuery query)
        {
            query.Page = 1;

            query.PageSize = 5000;

            var page = await ListAsync(actorUserId, query);

            var sb = new System.Text.StringBuilder();

            sb.AppendLine("Id,Name,Sku,Category,Brand,Price,SalePrice,Stock,Status,ApprovalStatus,CreatedAt,UpdatedAt");

            foreach (var p in page.Items)
            {
                static string Esc(string? v) => "\"" + (v ?? string.Empty).Replace("\"", "\"\"") + "\"";

                sb.Append(p.Id).Append(',')
                    .Append(Esc(p.Name)).Append(',')
                    .Append(Esc(p.Sku)).Append(',')
                    .Append(Esc(p.CategoryName)).Append(',')
                    .Append(Esc(p.BrandName)).Append(',')
                    .Append(p.Price).Append(',')
                    .Append(p.SalePrice?.ToString() ?? "").Append(',')
                    .Append(p.CurrentQuantity).Append(',')
                    .Append(Esc(p.Status)).Append(',')
                    .Append(Esc(p.ApprovalStatus)).Append(',')
                    .Append(p.CreatedAt.ToString("u")).Append(',')
                    .Append(p.UpdatedAt.ToString("u"))
                    .AppendLine();
            }

            return System.Text.Encoding.UTF8.GetBytes(sb.ToString());
        }

        public async Task<VendorProductAnalyticsDto> GetAnalyticsAsync(string actorUserId)
        {
            var actor = await RequireManagerAsync(actorUserId);

            var summary = await GetDashboardSummaryAsync(actorUserId);

            var productQuery = _context.MarketplaceItems.AsNoTracking().Where(i => i.Status != ProductStatuses.Deleted);
            
            if (!actor.IsAdmin)
            {
                productQuery = productQuery.Where(i => i.VendorId == actor.UserId);
            }

            var statusDistribution = await productQuery.GroupBy(i => i.Status).Select(g => new StatusCountDto { Status = g.Key, Count = g.Count() }).ToListAsync();

            var since = DateTime.UtcNow.Date.AddDays(-29);
            var createdOverTime = await productQuery.Where(i => i.CreatedAt >= since).GroupBy(i => i.CreatedAt.Date).Select(g => new { Day = g.Key, Count = g.Count() }).ToListAsync();

            var vendorProductIds = await productQuery.Select(i => i.Id).ToListAsync();
            var bestSellers = await _context.OrderLineItems.AsNoTracking().Where(l => l.ProductId != null && vendorProductIds.Contains(l.ProductId.Value))
                .GroupBy(l => new { l.ProductId, l.ProductName }).Select(g => new BestSellerDto
                {
                    ProductId = g.Key.ProductId!.Value,
                    ProductName = g.Key.ProductName,
                    UnitsSold = g.Sum(x => x.Quantity),
                    Revenue = g.Sum(x => x.LineTotal)
                })
                .OrderByDescending(b => b.UnitsSold).Take(10).ToListAsync();

            return new VendorProductAnalyticsDto
            {
                Summary = summary,
                StatusDistribution = statusDistribution,
                BestSellers = bestSellers,
                ProductsCreatedOverTime = createdOverTime
                .OrderBy(x => x.Day).Select(x => new DayCountDto { Date = x.Day.ToString("yyyy-MM-dd"), Count = x.Count }).ToList()
            };
        }

        // ---- helpers ----

        private async Task<PagedResultDto<VendorProductDto>> QueryPagedAsync(ActorContext actor,VendorProductListQuery query,bool includeDeleted)
        {
            var page = Math.Max(1, query.Page);

            var pageSize = Math.Clamp(query.PageSize <= 0 ? 20 : query.PageSize, 1, 100);

            var q = _context.MarketplaceItems.AsNoTracking()
                .Include(i => i.Images)
                .Include(i => i.Variants)
                .Include(i => i.Category)
                .Include(i => i.Subcategory)
                .Include(i => i.Brand)
                .AsQueryable();

            if (!includeDeleted)
            {
                q = q.Where(i => i.Status != ProductStatuses.Deleted);
            }

            if (!actor.IsAdmin)
            {
                q = q.Where(i => i.VendorId == actor.UserId);
            }

            var hasSearch = !string.IsNullOrWhiteSpace(query.Search);
            if (hasSearch)
            {
                var normalized = _searchEngine.Normalize(query.Search);
                q = ProductSearchEntityProvider.ApplyBroadCandidateFilter(q, normalized);
            }

            if (query.CategoryId.HasValue)
            {
                q = q.Where(i => i.CategoryId == query.CategoryId || i.SubcategoryId == query.CategoryId);
            }

            if (query.BrandId.HasValue)
            {
                q = q.Where(i => i.BrandId == query.BrandId);
            }

            if (!string.IsNullOrWhiteSpace(query.Status))
            {
                var st = query.Status.Trim();

                q = q.Where(i => i.Status == st);
            }

            if (!string.IsNullOrWhiteSpace(query.ApprovalStatus))
            {
                var ap = query.ApprovalStatus.Trim();

                q = q.Where(i => i.ApprovalStatus == ap);
            }

            if (!string.IsNullOrWhiteSpace(query.StockStatus))
            {
                q = (query.StockStatus.Trim().ToLowerInvariant()) switch
                {
                    "in_stock" => q.Where(i =>
                        !i.ManageStock
                        || (i.CurrentQuantity - i.ReservedQuantity)
                            > (i.StockThreshold > 0 ? i.StockThreshold : InventoryDefaults.LowStockThreshold)),
                    "low_stock" => q.Where(i =>
                        i.ManageStock
                        && (i.CurrentQuantity - i.ReservedQuantity) > 0
                        && (i.CurrentQuantity - i.ReservedQuantity)
                            <= (i.StockThreshold > 0 ? i.StockThreshold : InventoryDefaults.LowStockThreshold)),
                    "out_of_stock" => q.Where(i =>
                        i.ManageStock && (i.CurrentQuantity - i.ReservedQuantity) <= 0),
                    _ => q
                };
            }

            // Text search → smart rank then page. Explicit sort still wins when no search.
            if (hasSearch)
            {
                var candidates = await q.Take(500).ToListAsync();
                var ranked = _searchEngine.RankDocuments(
                    candidates.Select(ProductSearchEntityProvider.Map),
                    query.Search!);
                var orderedIds = ranked
                    .Select(h => int.TryParse(h.Document.Id, out var id) ? id : 0)
                    .Where(id => id > 0)
                    .ToList();
                var byId = candidates.ToDictionary(c => c.Id);
                var pageIds = orderedIds.Skip((page - 1) * pageSize).Take(pageSize).ToList();
                var items = pageIds
                    .Where(byId.ContainsKey)
                    .Select(id => byId[id])
                    .ToList();

                return new PagedResultDto<VendorProductDto>
                {
                    Page = page,
                    PageSize = pageSize,
                    TotalCount = orderedIds.Count,
                    Items = await MapManyAsync(items, includeSensitive: true, includeHistory: false)
                };
            }

            q = ApplySort(q, query.SortBy, query.SortDir);

            var total = await q.CountAsync();

            var pageItems = await q.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            return new PagedResultDto<VendorProductDto>
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = total,
                Items = await MapManyAsync(pageItems, includeSensitive: true, includeHistory: false)
            };
        }

        private static IQueryable<MarketplaceItem> ApplySort(IQueryable<MarketplaceItem> query,string? sortBy,string? sortDir)
        {
            var desc = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);

            return (sortBy ?? "created").Trim().ToLowerInvariant() switch
            {
                "name" => desc ? query.OrderByDescending(i => i.Name) : query.OrderBy(i => i.Name),
                "price" => desc ? query.OrderByDescending(i => i.Price) : query.OrderBy(i => i.Price),
                "stock" => desc
                    ? query.OrderByDescending(i => i.CurrentQuantity)
                    : query.OrderBy(i => i.CurrentQuantity),
                "updated" => desc
                    ? query.OrderByDescending(i => i.UpdatedAt)
                    : query.OrderBy(i => i.UpdatedAt),
                _ => desc
                    ? query.OrderByDescending(i => i.CreatedAt)
                    : query.OrderBy(i => i.CreatedAt)
            };
        }

        private async Task<VendorProductDto> ReloadAndMapAsync(ActorContext actor, int productId)
        {
            var item = await LoadManagedItemAsync(actor, productId, tracking: false, includeNav: true) ?? throw new InvalidOperationException("Product not found.");

            return await MapOneAsync(item, includeSensitive: true, includeHistory: true);
        }

        private async Task<MarketplaceItem?> LoadManagedItemAsync(ActorContext actor,int productId,bool tracking,bool includeNav)
        {
            IQueryable<MarketplaceItem> q = tracking ? _context.MarketplaceItems : _context.MarketplaceItems.AsNoTracking();

            if (includeNav)
            {
                q = q.Include(i => i.Images)
                    .Include(i => i.Variants)
                    .Include(i => i.Category)
                    .Include(i => i.Subcategory)
                    .Include(i => i.Brand)
                    .Include(i => i.ApprovalHistory)
                    .Include(i => i.ActivityLogs);
            }

            var item = await q.FirstOrDefaultAsync(i => i.Id == productId && i.Status != ProductStatuses.Deleted);

            if (item == null)
            {
                return null;
            }

            if (!actor.IsAdmin && item.VendorId != actor.UserId)
            {
                throw new UnauthorizedAccessException("You can only manage your own products.");
            }

            return item;
        }

        private async Task EnsureCanAccessProductAsync(ActorContext actor, int productId)
        {
            var exists = await _context.MarketplaceItems.AsNoTracking().AnyAsync(i => i.Id == productId && i.Status != ProductStatuses.Deleted && (actor.IsAdmin || i.VendorId == actor.UserId));

            if (!exists)
            {
                throw new InvalidOperationException("Product not found.");
            }
        }

        private async Task<ActorContext> RequireManagerAsync(string actorUserId)
        {
            var actor = await ResolveActorAsync(actorUserId) ?? throw new UnauthorizedAccessException("Please sign in to manage marketplace products.");

            if (!actor.IsAdmin && !actor.IsVendor)
            {
                throw new UnauthorizedAccessException("Only vendors and admins can manage marketplace products.");
            }

            return actor;
        }

        private async Task<ActorContext> RequireAdminAsync(string actorUserId)
        {
            var actor = await ResolveActorAsync(actorUserId) ?? throw new UnauthorizedAccessException("Please sign in.");

            if (!actor.IsAdmin)
            {
                throw new UnauthorizedAccessException("Only admins can perform this action.");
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

            return new ActorContext(id, IsAdmin: isSuperAdmin || role == AppRoles.Admin, IsVendor: role == AppRoles.Vendor);
        }

        private static void ValidateUpsertBasics(UpsertVendorProductRequest request, bool requirePricePositive)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                throw new InvalidOperationException("Product name is required.");
            }

            // Fails fast for non-standard units (also normalizes legacy aliases such as "pcs").
            ProductUnits.NormalizeOrThrow(request.UnitOfMeasure);

            if (request.Name.Trim().Length > 200)
            {
                throw new InvalidOperationException("Product name must be 200 characters or fewer.");
            }

            if (request.Price < 0 || (requirePricePositive && request.Price <= 0))
            {
                throw new InvalidOperationException(requirePricePositive ? "Price must be greater than zero." : "Price cannot be negative.");
            }

            if (request.SalePrice.HasValue && request.SalePrice.Value > request.Price)
            {
                throw new InvalidOperationException("Sale price cannot exceed price.");
            }

            if (request.WholesalePrice.HasValue && request.WholesalePrice.Value < 0)
            {
                throw new InvalidOperationException("Wholesale price cannot be negative.");
            }

            if (request.CostPrice.HasValue && request.CostPrice.Value < 0)
            {
                throw new InvalidOperationException("Cost price cannot be negative.");
            }
        }

        private static void ApplyUpsertFields(MarketplaceItem item, UpsertVendorProductRequest request)
        {
            item.ShortDescription = NormalizeOptional(request.ShortDescription);
            item.Description = NormalizeOptional(request.Description);
            item.ProductType = string.IsNullOrWhiteSpace(request.ProductType) ? "Simple" : request.ProductType.Trim();
            item.CategoryId = request.CategoryId;
            item.SubcategoryId = request.SubcategoryId;
            item.BrandId = request.BrandId;
            item.Barcode = NormalizeOptional(request.Barcode);
            item.Tags = NormalizeOptional(request.Tags);
            item.SearchKeywords = NormalizeOptional(request.SearchKeywords);
            item.Price = request.Price;
            item.SalePrice = request.SalePrice;
            item.CostPrice = request.CostPrice;
            item.WholesalePrice = request.WholesalePrice;
            item.Currency = string.IsNullOrWhiteSpace(request.Currency) ? "PKR" : request.Currency.Trim().ToUpperInvariant();
            item.TaxRate = request.TaxRate;
            item.SaleStartAt = request.SaleStartAt;
            item.SaleEndAt = request.SaleEndAt;
            item.StockThreshold = request.StockThreshold > 0
                ? request.StockThreshold
                : InventoryDefaults.LowStockThreshold;
            item.AllowBackorders = request.AllowBackorders;
            item.ManageStock = request.ManageStock;
            item.UnitOfMeasure = ProductUnits.NormalizeOrThrow(request.UnitOfMeasure);
            // IsBestSeller is applied via BestSellerRules (max 3 / weekly appointments).
            item.Weight = request.Weight;
            item.WeightUnit = NormalizeOptional(request.WeightUnit);
            item.Length = request.Length;
            item.Width = request.Width;
            item.Height = request.Height;
            item.DimensionUnit = NormalizeOptional(request.DimensionUnit);
            item.ShippingRequired = request.ShippingRequired;
            item.FreeShipping = request.FreeShipping;
            item.ShippingClass = NormalizeOptional(request.ShippingClass);
            item.ProcessingTimeDays = request.ProcessingTimeDays;
            item.SeoTitle = NormalizeOptional(request.SeoTitle);
            item.SeoDescription = NormalizeOptional(request.SeoDescription);
            item.SeoKeywords = NormalizeOptional(request.SeoKeywords);
            item.CanonicalUrl = NormalizeOptional(request.CanonicalUrl);
            item.SpecificationsJson = NormalizeOptional(request.SpecificationsJson);
        }

        private static bool IsMaterialChange(MarketplaceItem item, UpsertVendorProductRequest request)
        {
            if (!string.Equals(item.Name.Trim(), request.Name.Trim(), StringComparison.Ordinal))
            {
                return true;
            }

            if (item.Price != request.Price || item.SalePrice != request.SalePrice)
            {
                return true;
            }

            var oldDesc = item.Description ?? string.Empty;

            var newDesc = request.Description?.Trim() ?? string.Empty;

            if (!string.Equals(oldDesc, newDesc, StringComparison.Ordinal))
            {
                return true;
            }

            if (item.CategoryId != request.CategoryId || item.SubcategoryId != request.SubcategoryId)
            {
                return true;
            }

            if (request.Images != null)
            {
                var existing = item.Images.OrderBy(i => i.SortOrder).Select(i => i.ImageUrl).ToList();
                var incoming = request.Images
                    .Where(i => !string.IsNullOrWhiteSpace(i.ImageUrl))
                    .OrderBy(i => i.SortOrder)
                    .Select(i => i.ImageUrl.Trim())
                    .ToList();
                if (!existing.SequenceEqual(incoming, StringComparer.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static void AttachImageInputs(MarketplaceItem item, List<VendorProductImageInput> images)
        {
            var list = images
                .Where(i => !string.IsNullOrWhiteSpace(i.ImageUrl))
                .OrderBy(i => i.SortOrder)
                .Take(MaxImagesPerProduct)
                .ToList();

            for (var idx = 0; idx < list.Count; idx++)
            {
                var img = list[idx];
                item.Images.Add(new InventoryImage
                {
                    ImageUrl = img.ImageUrl.Trim(),
                    SortOrder = idx,
                    IsFeatured = img.IsFeatured,
                    AltText = NormalizeOptional(img.AltText),
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        private static ProductVariant MapVariantEntity(VendorProductVariantInput input) => new()
        {
            Name = input.Name.Trim(),
            Sku = NormalizeOptional(input.Sku),
            Price = input.Price,
            SalePrice = input.SalePrice,
            Quantity = input.Quantity,
            IsActive = input.IsActive,
            ImageUrl = NormalizeOptional(input.ImageUrl),
            AttributesJson = NormalizeOptional(input.AttributesJson),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        private VendorProductVariantDto MapVariantDto(ProductVariant v) => new()
        {
            Id = v.Id,
            Name = v.Name,
            Sku = v.Sku,
            Price = v.Price,
            SalePrice = v.SalePrice,
            Quantity = v.Quantity,
            IsActive = v.IsActive,
            ImageUrl = MediaUrlHelper.ToAbsolute(v.ImageUrl, _publicApiBaseUrl) ?? v.ImageUrl,
            AttributesJson = v.AttributesJson
        };

        private void AddActivity(MarketplaceItem item, string actorUserId, string action, string? summary)
        {
            _context.ProductActivityLogs.Add(new ProductActivityLog
            {
                ProductId = item.Id,
                VendorId = item.VendorId,
                Action = action,
                Summary = summary,
                ActorUserId = actorUserId,
                CreatedAt = DateTime.UtcNow
            });
        }

        private void AddApprovalHistory(MarketplaceItem item,string actorUserId,string? fromStatus,string toStatus,string? reason)
        {
            _context.ProductApprovalHistories.Add(new ProductApprovalHistory
            {
                ProductId = item.Id,
                FromStatus = fromStatus,
                ToStatus = toStatus,
                ActorUserId = actorUserId,
                Reason = reason,
                CreatedAt = DateTime.UtcNow
            });
        }

        private async Task<string> EnsureUniqueSlugAsync(string vendorId,string? requestedSlug,string name,int? excludeId)
        {
            var baseSlug = Slugify(string.IsNullOrWhiteSpace(requestedSlug) ? name : requestedSlug!);
            if (baseSlug.Length == 0)
            {
                baseSlug = "product";
            }

            var slug = baseSlug;

            var n = 2;

            while (await SlugExistsAsync(vendorId, slug, excludeId))
            {
                var suffix = $"-{n++}";
                var maxBase = Math.Max(1, 220 - suffix.Length);
                slug = (baseSlug.Length > maxBase ? baseSlug[..maxBase] : baseSlug) + suffix;
            }

            return slug;
        }

        private async Task<string?> EnsureUniqueSkuAsync(string vendorId, string? requestedSku, int? excludeId)
        {
            var sku = NormalizeOptional(requestedSku);
            if (sku == null)
            {
                return null;
            }

            if (await SkuExistsAsync(vendorId, sku, excludeId))
            {
                throw new InvalidOperationException($"SKU '{sku}' is already used by another product for this vendor.");
            }

            return sku;
        }

        private Task<bool> SlugExistsAsync(string vendorId, string slug, int? excludeId) =>
            _context.MarketplaceItems.AsNoTracking().AnyAsync(i =>
                i.VendorId == vendorId
                && i.Status != ProductStatuses.Deleted
                && i.Slug == slug
                && (!excludeId.HasValue || i.Id != excludeId.Value));

        private Task<bool> SkuExistsAsync(string vendorId, string sku, int? excludeId) =>
            _context.MarketplaceItems.AsNoTracking().AnyAsync(i =>
                i.VendorId == vendorId
                && i.Status != ProductStatuses.Deleted
                && i.Sku == sku
                && (!excludeId.HasValue || i.Id != excludeId.Value));

        private static string Slugify(string value)
        {
            var normalized = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(normalized.Length);
            foreach (var c in normalized)
            {
                var uc = CharUnicodeInfo.GetUnicodeCategory(c);
                if (uc == UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }

                if (char.IsLetterOrDigit(c))
                {
                    sb.Append(c);
                }
                else if (c is ' ' or '-' or '_')
                {
                    sb.Append('-');
                }
            }

            var slug = Regex.Replace(sb.ToString(), "-{2,}", "-").Trim('-');

            return slug.Length > 220 ? slug[..220] : slug;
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

        private async Task<VendorProductDto> MapOneAsync(MarketplaceItem item,bool includeSensitive,bool includeHistory)
        {
            var list = await MapManyAsync([item], includeSensitive, includeHistory);

            return list[0];
        }

        private async Task<List<VendorProductDto>> MapManyAsync(List<MarketplaceItem> items,bool includeSensitive,bool includeHistory)
        {
            if (items.Count == 0)
            {
                return [];
            }

            var vendorIds = items.Select(i => i.VendorId).Distinct().ToList();
            var names = await _context.Users.AsNoTracking().Where(u => vendorIds.Contains(u.Id)).Select(u => new { u.Id, u.UserName })
                .ToDictionaryAsync(u => u.Id, u => u.UserName ?? string.Empty);

            var productIds = items.Select(i => i.Id).ToList();
            var soldMap = await _context.OrderLineItems
                .AsNoTracking()
                .Where(l =>
                    l.ProductId != null
                    && productIds.Contains(l.ProductId.Value)
                    && l.Order != null
                    && (l.Order.PaymentStatus == "Paid"
                        || l.Order.Status == "Paid"
                        || l.Order.PaymentStatus == "CashOnDelivery"))
                .GroupBy(l => l.ProductId!.Value)
                .Select(g => new { ProductId = g.Key, Sold = g.Sum(x => x.Quantity) })
                .ToDictionaryAsync(x => x.ProductId, x => x.Sold);

            return items.Select(item =>
            {
                var dto = Map(item, names.GetValueOrDefault(item.VendorId), includeSensitive, includeHistory);
                dto.UnitsSold = soldMap.GetValueOrDefault(item.Id);
                return dto;
            }).ToList();
        }

        private VendorProductDto Map(MarketplaceItem item,string? vendorName,bool includeSensitive,bool includeHistory)
        {
            var dto = new VendorProductDto
            {
                Id = item.Id,
                VendorId = item.VendorId,
                VendorName = string.IsNullOrWhiteSpace(vendorName) ? null : vendorName,
                Name = item.Name,
                Slug = item.Slug,
                ShortDescription = item.ShortDescription,
                Description = item.Description,
                ProductType = item.ProductType,
                CategoryId = item.CategoryId,
                CategoryName = item.Category?.Name,
                SubcategoryId = item.SubcategoryId,
                SubcategoryName = item.Subcategory?.Name,
                BrandId = item.BrandId,
                BrandName = item.Brand?.Name,
                Sku = item.Sku,
                Barcode = item.Barcode,
                Tags = item.Tags,
                SearchKeywords = item.SearchKeywords,
                Price = item.Price,
                SalePrice = item.SalePrice,
                CostPrice = includeSensitive ? item.CostPrice : null,
                WholesalePrice = item.WholesalePrice,
                DiscountPercent = item.DiscountPercent,
                Currency = item.Currency,
                TaxRate = item.TaxRate,
                SaleStartAt = item.SaleStartAt,
                SaleEndAt = item.SaleEndAt,
                InitialQuantity = item.InitialQuantity,
                CurrentQuantity = item.CurrentQuantity,
                ReservedQuantity = item.ReservedQuantity,
                AvailableQuantity = item.AvailableQuantity,
                StockThreshold = item.StockThreshold,
                AllowBackorders = item.AllowBackorders,
                ManageStock = item.ManageStock,
                IsLowStock = item.IsLowStock,
                IsOutOfStock = item.IsOutOfStock,
                InventoryStatus = item.InventoryStatusLabel,
                UnitOfMeasure = item.UnitOfMeasure,
                IsBestSeller = item.IsBestSeller,
                IsActive = item.IsActive,
                Status = item.Status,
                ApprovalStatus = item.ApprovalStatus,
                RejectionReason = item.RejectionReason,
                PublishedAt = item.PublishedAt,
                CreatedAt = item.CreatedAt,
                UpdatedAt = item.UpdatedAt,
                RowVersion = item.RowVersion == null ? null : Convert.ToBase64String(item.RowVersion),
                Weight = item.Weight,
                WeightUnit = item.WeightUnit,
                Length = item.Length,
                Width = item.Width,
                Height = item.Height,
                DimensionUnit = item.DimensionUnit,
                ShippingRequired = item.ShippingRequired,
                FreeShipping = item.FreeShipping,
                ShippingClass = item.ShippingClass,
                ProcessingTimeDays = item.ProcessingTimeDays,
                SeoTitle = item.SeoTitle,
                SeoDescription = item.SeoDescription,
                SeoKeywords = item.SeoKeywords,
                CanonicalUrl = item.CanonicalUrl,
                SpecificationsJson = item.SpecificationsJson,
                Images = item.Images
                    .OrderBy(i => i.SortOrder)
                    .Select(i => new VendorProductImageDto
                    {
                        Id = i.Id,
                        ImageUrl = MediaUrlHelper.ToAbsolute(i.ImageUrl, _publicApiBaseUrl) ?? i.ImageUrl,
                        SortOrder = i.SortOrder,
                        IsFeatured = i.IsFeatured,
                        AltText = i.AltText
                    })
                    .ToList(),
                ImageUrls = item.Images
                    .OrderBy(i => i.SortOrder)
                    .Select(i => MediaUrlHelper.ToAbsolute(i.ImageUrl, _publicApiBaseUrl) ?? i.ImageUrl)
                    .ToList(),
                Variants = item.Variants.Select(MapVariantDto).ToList()
            };

            if (includeHistory)
            {
                dto.ApprovalHistory = item.ApprovalHistory.OrderByDescending(h => h.CreatedAt).Select(h => new ProductApprovalHistoryDto
                    {
                        Id = h.Id,
                        FromStatus = h.FromStatus,
                        ToStatus = h.ToStatus,
                        ActorUserId = h.ActorUserId,
                        Reason = h.Reason,
                        CreatedAt = h.CreatedAt
                    })
                    .ToList();

                dto.ActivityLogs = item.ActivityLogs
                    .OrderByDescending(a => a.CreatedAt)
                    .Select(a => new ProductActivityLogDto
                    {
                        Id = a.Id,
                        Action = a.Action,
                        Summary = a.Summary,
                        ActorUserId = a.ActorUserId,
                        CreatedAt = a.CreatedAt
                    })
                    .ToList();
            }

            return dto;
        }

        private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        /// <summary>
        /// Toggle marketplace visibility. Only approved/published (or previously inactive) products
        /// can be activated. Deleted/Archived products cannot be toggled.
        /// </summary>
        private void ApplyActiveState(MarketplaceItem item, string actorUserId, bool active, bool bulk)
        {
            if (string.Equals(item.Status, ProductStatuses.Deleted, StringComparison.OrdinalIgnoreCase)
                || string.Equals(item.Status, ProductStatuses.Archived, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Archived or deleted products cannot change active status.");
            }

            var approved = string.Equals(item.ApprovalStatus, ProductStatuses.Approved, StringComparison.OrdinalIgnoreCase)
                           || string.Equals(item.ApprovalStatus, ProductStatuses.Published, StringComparison.OrdinalIgnoreCase);
            var publishedOrInactive =
                string.Equals(item.Status, ProductStatuses.Published, StringComparison.OrdinalIgnoreCase)
                || string.Equals(item.Status, ProductStatuses.Inactive, StringComparison.OrdinalIgnoreCase)
                || string.Equals(item.Status, ProductStatuses.Approved, StringComparison.OrdinalIgnoreCase);

            if (active)
            {
                if (!approved && !publishedOrInactive)
                {
                    throw new InvalidOperationException(
                        "Only approved or previously published products can be activated.");
                }

                item.IsActive = true;
                item.Status = ProductStatuses.Published;
                item.ApprovalStatus = ProductStatuses.Approved;
                item.PublishedAt ??= DateTime.UtcNow;
                AddActivity(
                    item,
                    actorUserId,
                    "Activated",
                    bulk ? "Bulk activated — product is visible in the marketplace." : "Product activated — now visible in the marketplace.");
            }
            else
            {
                if (!item.IsActive
                    && !string.Equals(item.Status, ProductStatuses.Published, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(item.Status, ProductStatuses.Inactive, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Only live or inactive products can be deactivated.");
                }

                item.IsActive = false;
                item.Status = ProductStatuses.Inactive;
                AddActivity(
                    item,
                    actorUserId,
                    "Deactivated",
                    bulk ? "Bulk deactivated — product hidden from marketplace." : "Product deactivated — hidden from marketplace.");
            }
        }

        private sealed record ActorContext(string UserId, bool IsAdmin, bool IsVendor);
    }
}
