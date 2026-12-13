using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Helpers;
using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public class CartService : ICartService
    {
        private readonly AppDbContext _context;
        private readonly IInvoicePdfService _invoicePdf;
        private readonly IOrderNumberService _orderNumbers;
        private readonly IWebHostEnvironment _env;
        private readonly IStockReservationService _reservations;

        public CartService(
            AppDbContext context,
            IInvoicePdfService invoicePdf,
            IOrderNumberService orderNumbers,
            IWebHostEnvironment env,
            IStockReservationService reservations)
        {
            _context = context;
            _invoicePdf = invoicePdf;
            _orderNumbers = orderNumbers;
            _env = env;
            _reservations = reservations;
        }

        public async Task<CartDto> GetCartAsync(string userId)
        {
            var rows = await _context.MarketplaceCartItems
                .AsNoTracking()
                .Where(c => c.UserId == userId)
                .OrderByDescending(c => c.UpdatedAt)
                .ToListAsync();

            return await MapCartAsync(rows);
        }

        public async Task<CartDto> AddOrUpdateAsync(string userId, int productId, int quantity, bool increment = false)
        {
            if (quantity <= 0)
            {
                if (increment)
                {
                    throw new InvalidOperationException("Quantity must be at least 1.");
                }

                return await RemoveAsync(userId, productId);
            }

            var product = await RequirePurchasableProductAsync(productId);

            if (string.IsNullOrWhiteSpace(product.VendorId))
            {
                throw new InvalidOperationException("This product has no vendor association and cannot be purchased.");
            }

            // Single-vendor cart: allow qty updates for an existing line; block adding a different vendor's product.
            var row = await _context.MarketplaceCartItems.FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId);
            if (row == null)
            {
                await EnsureSameVendorOrEmptyAsync(userId, product.VendorId);
            }

            var available = AvailableQty(product);

            if (available <= 0)
            {
                throw new InvalidOperationException($"'{product.Name}' is out of stock.");
            }

            var inCart = row?.Quantity ?? 0;

            var qty = increment ? inCart + quantity : quantity;

            if (qty > available)
            {
                var unit = string.IsNullOrWhiteSpace(product.UnitOfMeasure) ? "unit(s)" : product.UnitOfMeasure;
                
                throw new InvalidOperationException(inCart > 0 && increment? $"Only {available} {unit} of '{product.Name}' available ({inCart} already in your cart).": $"Only {available} {unit} of '{product.Name}' available.");
            }

            if (row == null)
            {
                row = new MarketplaceCartItem
                {
                    UserId = userId,
                    ProductId = productId,
                    Quantity = qty,
                    UpdatedAt = DateTime.UtcNow
                };
                _context.MarketplaceCartItems.Add(row);
            }
            else
            {
                row.Quantity = qty;
                row.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
            return await GetCartAsync(userId);
        }

        public Task<CartDto> UpdateQuantityAsync(string userId, int productId, int quantity) => AddOrUpdateAsync(userId, productId, quantity);

        public async Task<CartDto> RemoveAsync(string userId, int productId)
        {
            var rows = await _context.MarketplaceCartItems.Where(c => c.UserId == userId && c.ProductId == productId).ToListAsync();

            if (rows.Count > 0)
            {
                _context.MarketplaceCartItems.RemoveRange(rows);
                await _context.SaveChangesAsync();
            }

            return await GetCartAsync(userId);
        }

        public async Task ClearAsync(string userId)
        {
            var rows = await _context.MarketplaceCartItems.Where(c => c.UserId == userId).ToListAsync();
             
            if (rows.Count == 0)
            {
                return;
            }

            _context.MarketplaceCartItems.RemoveRange(rows);

            await _context.SaveChangesAsync();
        }

        public async Task<CartCheckoutResultDto> CheckoutDraftAsync(string userId, string? shippingAddress)
        {
            var cartRows = await _context.MarketplaceCartItems.Where(c => c.UserId == userId).ToListAsync();

            if (cartRows.Count == 0)
            {
                throw new InvalidOperationException("Your cart is empty.");
            }

            var productIds = cartRows.Select(c => c.ProductId).Distinct().ToList();

            var products = await _context.MarketplaceItems.Where(p => productIds.Contains(p.Id)).ToListAsync();

            var productMap = products.ToDictionary(p => p.Id);

            // Resolve + validate every line from DB (never trust client vendor/price/qty).
            var lines = new List<(MarketplaceCartItem Cart, MarketplaceItem Product, int Qty, decimal UnitPrice, decimal LineTotal)>();
            string? vendorId = null;

            foreach (var cart in cartRows)
            {
                if (!productMap.TryGetValue(cart.ProductId, out var product))
                {
                    throw new InvalidOperationException($"Product {cart.ProductId} is no longer available.");
                }

                EnsurePurchasable(product);

                if (string.IsNullOrWhiteSpace(product.VendorId))
                {
                    throw new InvalidOperationException($"'{product.Name}' has no vendor association and cannot be purchased.");
                }

                if (vendorId == null)
                {
                    vendorId = product.VendorId;
                }
                else if (!string.Equals(vendorId, product.VendorId, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(CartRules.MultiVendorCheckoutMessage);
                }

                var available = AvailableQty(product);
                if (available <= 0)
                {
                    throw new InvalidOperationException($"'{product.Name}' is out of stock.");
                }

                var qty = cart.Quantity;
                if (qty <= 0)
                {
                    throw new InvalidOperationException($"'{product.Name}' has an invalid quantity in your cart.");
                }

                if (qty > available)
                {
                    var unit = string.IsNullOrWhiteSpace(product.UnitOfMeasure) ? "unit(s)" : product.UnitOfMeasure;
                    throw new InvalidOperationException(
                        $"Only {available} {unit} of '{product.Name}' available — you have {qty} in your cart. " +
                        "Please reduce the quantity and try again.");
                }

                var unitPrice = EffectivePrice(product);
                lines.Add((cart, product, qty, unitPrice, unitPrice * qty));
            }

            if (string.IsNullOrWhiteSpace(vendorId) || lines.Count == 0)
            {
                throw new InvalidOperationException("Unable to checkout: invalid vendor or empty cart.");
            }

            // One order for the whole single-vendor cart (multiple line items).
            await using var tx = await _context.BeginTransactionIfSupportedAsync();

            var orderNumber = await _orderNumbers.AllocateAsync();
            var first = lines[0];
            var totalQty = lines.Sum(l => l.Qty);
            var grandTotal = lines.Sum(l => l.LineTotal);
            var title = lines.Count == 1
                ? first.Product.Name
                : $"{first.Product.Name} + {lines.Count - 1} more";

            var order = new PlatformOrder
            {
                OrderNumber = orderNumber,
                BuyerUserId = userId,
                ProviderUserId = vendorId!,
                ProviderRole = "Vendor",
                ListingId = first.Product.Id,
                ListingTitle = title.Length > 200 ? title[..200] : title,
                ListingDescription = first.Product.ShortDescription ?? first.Product.Description,
                PriceSnapshot = first.UnitPrice,
                PriceUnit = first.Product.UnitOfMeasure ?? "unit",
                Quantity = totalQty,
                TotalAmount = grandTotal,
                Status = "Draft",
                PaymentMethod = "IBFT",
                PaymentStatus = "Pending",
                FulfillmentStatus = "Pending",
                ShippingAddress = string.IsNullOrWhiteSpace(shippingAddress) ? null : shippingAddress.Trim(),
                OrderType = "Product",
                IsCancelled = false,
                CreatedDate = DateTime.UtcNow,
                UpdatedDate = DateTime.UtcNow
            };

            foreach (var line in lines)
            {
                order.LineItems.Add(new OrderLineItem
                {
                    ProductId = line.Product.Id,
                    ProductName = line.Product.Name,
                    Sku = line.Product.Sku,
                    UnitPrice = line.UnitPrice,
                    UnitOfMeasure = line.Product.UnitOfMeasure,
                    Quantity = line.Qty,
                    LineTotal = line.LineTotal,
                    ListingId = line.Product.Id
                });

                if (ReserveProductStock(line.Product, line.Qty, userId, orderNumber))
                {
                    _reservations.MarkReserved(order);
                }
            }

            order.AuditLogs.Add(new OrderAuditLog
            {
                Action = "Created",
                Details = $"Draft single-vendor cart order ({lines.Count} line(s), vendor {vendorId})",
                ActorUserId = userId,
                CreatedAt = DateTime.UtcNow
            });

            _context.PlatformOrders.Add(order);
            _context.MarketplaceCartItems.RemoveRange(cartRows);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new InvalidOperationException("Stock changed while you were checking out. Please review your cart and try again.");
            }

            if (tx != null)
            {
                await tx.CommitAsync();
            }

            await _invoicePdf.GenerateAndStoreAsync(order, _env.WebRootPath);
            await _context.SaveChangesAsync();

            return new CartCheckoutResultDto
            {
                OrderCount = 1,
                Orders =
                {
                    new OrderListItemDto
                    {
                        OrderId = order.OrderId,
                        OrderNumber = order.OrderNumber,
                        ListingTitle = order.ListingTitle,
                        TotalAmount = order.TotalAmount,
                        Status = order.Status,
                        PaymentStatus = order.PaymentStatus,
                        PaymentMethod = order.PaymentMethod,
                        InvoiceUrl = order.InvoiceUrl,
                        InvoiceNumber = order.InvoiceNumber,
                        CreatedDate = order.CreatedDate,
                        IsCancelled = false,
                        BuyerUserId = order.BuyerUserId,
                        ProviderUserId = order.ProviderUserId,
                        OrderType = order.OrderType,
                        LineItems = order.LineItems.Select(l => (object)new
                        {
                            l.Id,
                            l.ProductId,
                            l.ProductName,
                            l.UnitPrice,
                            l.Quantity,
                            l.LineTotal,
                            l.UnitOfMeasure
                        }).ToList()
                    }
                }
            };
        }

        private async Task EnsureSameVendorOrEmptyAsync(string userId, string newVendorId)
        {
            var existingProductIds = await _context.MarketplaceCartItems.AsNoTracking()
                .Where(c => c.UserId == userId)
                .Select(c => c.ProductId)
                .ToListAsync();

            if (existingProductIds.Count == 0)
            {
                return;
            }

            var vendorIds = await _context.MarketplaceItems.AsNoTracking()
                .Where(p => existingProductIds.Contains(p.Id))
                .Select(p => p.VendorId)
                .Distinct()
                .ToListAsync();

            if (vendorIds.Any(v => !string.IsNullOrWhiteSpace(v)
                                   && !string.Equals(v, newVendorId, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException(CartRules.SingleVendorConflictMessage);
            }
        }

        private async Task<CartDto> MapCartAsync(List<MarketplaceCartItem> rows)
        {
            var dto = new CartDto();
            if (rows.Count == 0)
            {
                return dto;
            }

            var productIds = rows.Select(r => r.ProductId).Distinct().ToList();
            var products = await _context.MarketplaceItems
                .AsNoTracking()
                .Include(p => p.Images)
                .Where(p => productIds.Contains(p.Id))
                .ToListAsync();

            var map = products.ToDictionary(p => p.Id);

            var vendorIds = products
                .Select(p => p.VendorId)
                .Where(v => !string.IsNullOrWhiteSpace(v))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var vendorNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (vendorIds.Count > 0)
            {
                var vendors = await _context.SetupVendorMaster.AsNoTracking()
                    .Where(v => vendorIds.Contains(v.UserId))
                    .Select(v => new { v.UserId, v.BusinessName })
                    .ToListAsync();
                foreach (var v in vendors)
                {
                    vendorNames[v.UserId] = string.IsNullOrWhiteSpace(v.BusinessName) ? "Vendor" : v.BusinessName;
                }

                var missing = vendorIds.Where(id => !vendorNames.ContainsKey(id)).ToList();
                if (missing.Count > 0)
                {
                    var users = await _context.Users.AsNoTracking()
                        .Where(u => missing.Contains(u.Id))
                        .Select(u => new { u.Id, u.UserName, u.FirstName, u.LastName })
                        .ToListAsync();
                    foreach (var u in users)
                    {
                        var name = $"{u.FirstName} {u.LastName}".Trim();
                        vendorNames[u.Id] = string.IsNullOrWhiteSpace(name) ? (u.UserName ?? "Vendor") : name;
                    }
                }
            }

            foreach (var row in rows)
            {
                if (!map.TryGetValue(row.ProductId, out var product))
                {
                    continue;
                }

                var available = AvailableQty(product);

                var unitPrice = EffectivePrice(product);

                var purchasable = IsPurchasable(product) && available > 0;

                var qty = Math.Min(row.Quantity, Math.Max(available, 0));

                string? stockMessage = null;
                if (!IsPurchasable(product))
                {
                    stockMessage = "This product is no longer available.";
                }
                else if (available <= 0)
                {
                    stockMessage = "Out of stock.";
                }
                else if (row.Quantity > available)
                {
                    stockMessage = $"Only {available} left — reduce the quantity to check out.";
                }

                vendorNames.TryGetValue(product.VendorId ?? "", out var vendorName);

                dto.Items.Add(new CartItemDto
                {
                    Id = row.Id,
                    ProductId = product.Id,
                    ProductName = product.Name,
                    UnitPrice = unitPrice,
                    ImageUrl = product.Images
                        .OrderByDescending(i => i.IsFeatured)
                        .ThenBy(i => i.SortOrder)
                        .Select(i => i.ImageUrl)
                        .FirstOrDefault(),
                    Quantity = row.Quantity,
                    AvailableQuantity = available == int.MaxValue ? UnlimitedDisplayQuantity : available,
                    LineTotal = unitPrice * qty,
                    IsPurchasable = purchasable,
                    VendorId = product.VendorId ?? string.Empty,
                    VendorName = vendorName,
                    UnitOfMeasure = product.UnitOfMeasure,
                    StockMessage = stockMessage
                });
            }

            dto.GrandTotal = dto.Items.Sum(i => i.LineTotal);
            dto.ItemCount = dto.Items.Sum(i => i.Quantity);
            dto.IsSingleVendor = vendorIds.Count <= 1;
            dto.VendorId = vendorIds.Count == 1 ? vendorIds[0] : null;
            if (dto.VendorId != null)
            {
                vendorNames.TryGetValue(dto.VendorId, out var cartVendorName);
                dto.VendorName = cartVendorName;
            }

            return dto;
        }

        private async Task<MarketplaceItem> RequirePurchasableProductAsync(int productId)
        {
            var product = await _context.MarketplaceItems.FirstOrDefaultAsync(p => p.Id == productId && p.Status != ProductStatuses.Deleted)?? throw new InvalidOperationException("Product not found.");

            EnsurePurchasable(product);
            return product;
        }

        private static void EnsurePurchasable(MarketplaceItem product)
        {
            if (!IsPurchasable(product))
            {
                throw new InvalidOperationException($"Product '{product.Name}' is not available for purchase.");
            }
        }

        private static bool IsPurchasable(MarketplaceItem product) =>
            product.IsActive
            && string.Equals(product.Status, ProductStatuses.Published, StringComparison.OrdinalIgnoreCase)
            && product.AdminHiddenAt == null;

        /// <summary>Shown to buyers instead of int.MaxValue when stock is not limited.</summary>
        private const int UnlimitedDisplayQuantity = 9999;

        private static int AvailableQty(MarketplaceItem product) => product.ManageStock && !product.AllowBackorders ? Math.Max(0, product.CurrentQuantity - product.ReservedQuantity): int.MaxValue;

        private static decimal EffectivePrice(MarketplaceItem product)
        {
            if (product.SalePrice is > 0 && (product.SaleStartAt == null || product.SaleStartAt <= DateTime.UtcNow) && (product.SaleEndAt == null || product.SaleEndAt >= DateTime.UtcNow))
            {
                return product.SalePrice.Value;
            }

            return product.Price;
        }

        /// <summary>Holds stock for the order. Returns true when stock was actually reserved.</summary>
        private bool ReserveProductStock(MarketplaceItem product, int qty, string actorUserId, string orderNumber)
        {
            if (!product.ManageStock)
            {
                return false;
            }

            var available = product.CurrentQuantity - product.ReservedQuantity;

            if (available < qty && !product.AllowBackorders)
            {
                throw new InvalidOperationException($"Insufficient stock for '{product.Name}'. Available: {Math.Max(0, available)}, requested: {qty}.");
            }

            var previous = product.ReservedQuantity;

            product.ReservedQuantity += qty;

            product.UpdatedAt = DateTime.UtcNow;

            _context.InventoryTransactions.Add(new InventoryTransaction
            {
                ProductId = product.Id,
                VendorId = product.VendorId,
                TransactionType = InventoryMovementTypes.Reserve,
                PreviousQuantity = previous,
                NewQuantity = product.ReservedQuantity,
                QuantityChanged = qty,
                Reason = "OrderReserve",
                Notes = $"Reserved for order {orderNumber}",
                ReferenceId = orderNumber,
                CreatedBy = actorUserId,
                UnitValue = product.Price,
                LineValue = product.Price * qty,
                CreatedAt = DateTime.UtcNow
            });

            return true;
        }
    }
}
