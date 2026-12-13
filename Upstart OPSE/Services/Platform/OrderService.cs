using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Helpers;
using Upstart.Models.Platform;
using Upstart.Services.Email;
using Upstart.Services.Platform.StripeSecurity;

namespace Upstart.Services.Platform
{
    public class OrderService : IOrderService
    {
        private static readonly HashSet<string> AllowedProofExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".jpg", ".jpeg", ".webp", ".pdf"
        };

        private static readonly HashSet<string> AllowedProofContentTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "image/png", "image/jpeg", "image/jpg", "image/webp", "application/pdf"
        };

        private const long MaxProofBytes = 10_000_000;

        private readonly AppDbContext _context;
        private readonly IInvoicePdfService _invoicePdf;
        private readonly IOrderNumberService _orderNumbers;
        private readonly INotificationService _notifications;
        private readonly IEmailService _email;
        private readonly IStockAlertService _stockAlerts;
        private readonly IStockReservationService _reservations;
        private readonly IWebHostEnvironment _env;
        private readonly StripeSettings _stripe;
        private readonly IStripeCheckoutRateLimiter _stripeRateLimiter;
        private readonly ILogger<OrderService> _logger;
        private readonly IBookingService _bookings;

        public OrderService(
            AppDbContext context,
            IInvoicePdfService invoicePdf,
            IOrderNumberService orderNumbers,
            INotificationService notifications,
            IEmailService email,
            IStockAlertService stockAlerts,
            IStockReservationService reservations,
            IWebHostEnvironment env,
            IOptions<StripeSettings> stripe,
            IStripeCheckoutRateLimiter stripeRateLimiter,
            ILogger<OrderService> logger,
            IBookingService bookings)
        {
            _context = context;
            _invoicePdf = invoicePdf;
            _orderNumbers = orderNumbers;
            _notifications = notifications;
            _email = email;
            _stockAlerts = stockAlerts;
            _reservations = reservations;
            _env = env;
            _stripe = stripe.Value;
            _stripeRateLimiter = stripeRateLimiter;
            _logger = logger;
            _bookings = bookings;
        }

        public async Task<OrderListItemDto> CreateOrderAsync(string buyerUserId, CreateOrderRequest request)
        {
            var qty = request.Quantity <= 0 ? 1 : request.Quantity;

            var total = request.UnitPrice * qty;

            var orderNumber = await _orderNumbers.AllocateAsync();

            if (!PaymentMethods.IsAllowed(request.PaymentMethod))
            {
                throw new InvalidOperationException("Payment method must be COD, IBFT, or Stripe.");
            }

            var paymentMethod = PaymentMethods.Normalize(request.PaymentMethod);
            var isDraft = string.Equals(request.Status, "Draft", StringComparison.OrdinalIgnoreCase);

            var providerUserId = (request.ProviderUserId ?? string.Empty).Trim();
            var listingTitle = (request.ListingTitle ?? string.Empty).Trim();
            var unitPrice = request.UnitPrice;
            var listingId = request.ListingId;
            var listingDescription = request.ListingDescription;
            var providerRole = string.IsNullOrWhiteSpace(request.ProviderRole) ? "Vendor" : request.ProviderRole.Trim();

            // Resolve vendor + listing + price from DB when productId is present (never trust client vendor/price).
            if (request.ProductId is int productIdResolve && productIdResolve > 0)
            {
                var product = await _context.MarketplaceItems
                    .FirstOrDefaultAsync(p => p.Id == productIdResolve && p.Status != ProductStatuses.Deleted);
                if (product == null)
                {
                    throw new InvalidOperationException("Product not found.");
                }

                if (!product.IsActive
                    || !string.Equals(product.Status, ProductStatuses.Published, StringComparison.OrdinalIgnoreCase)
                    || product.AdminHiddenAt != null)
                {
                    throw new InvalidOperationException($"Product '{product.Name}' is not available for purchase.");
                }

                if (string.IsNullOrWhiteSpace(product.VendorId))
                {
                    throw new InvalidOperationException("This product has no vendor association and cannot be purchased.");
                }

                if (!string.IsNullOrWhiteSpace(providerUserId)
                    && !string.Equals(providerUserId, product.VendorId, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Provider does not match the product vendor.");
                }

                providerUserId = product.VendorId;
                listingTitle = product.Name;
                listingId = product.Id;
                listingDescription = product.ShortDescription ?? product.Description;
                // Sale price when active; otherwise list price — ignore client UnitPrice.
                if (product.SalePrice is > 0
                    && (product.SaleStartAt == null || product.SaleStartAt <= DateTime.UtcNow)
                    && (product.SaleEndAt == null || product.SaleEndAt >= DateTime.UtcNow))
                {
                    unitPrice = product.SalePrice.Value;
                }
                else
                {
                    unitPrice = product.Price;
                }

                total = unitPrice * qty;
                providerRole = "Vendor";

                // Explicit stock guard before creating the order (clear alert for over-ordering).
                if (product.ManageStock && !product.AllowBackorders)
                {
                    var availableNow = Math.Max(0, product.CurrentQuantity - product.ReservedQuantity);
                    if (qty > availableNow)
                    {
                        throw new InvalidOperationException(
                            $"Cannot order {qty} of '{product.Name}'. Only {availableNow} available in stock.");
                    }
                }
            }

            if (qty <= 0)
            {
                throw new InvalidOperationException("Quantity must be at least 1.");
            }

            if (string.IsNullOrWhiteSpace(providerUserId))
            {
                throw new InvalidOperationException("Provider (vendor) is required.");
            }

            if (string.IsNullOrWhiteSpace(listingTitle))
            {
                throw new InvalidOperationException("Listing title is required.");
            }

            var orderType = string.IsNullOrWhiteSpace(request.OrderType)
                ? (request.ProductId is > 0 ? OrderTypes.Marketplace : OrderTypes.Listing)
                : request.OrderType.Trim();

            // Marketplace products only — never tax / fee mentoring / service session orders.
            var subtotal = MarketplaceTax.RoundMoney(total);
            decimal? taxRate = null;
            decimal taxAmount = 0m;
            decimal platformFee = 0m;
            if (MarketplaceTax.Applies(request.ProductId, orderType, mentorBookingId: null))
            {
                orderType = OrderTypes.Marketplace;
                taxRate = MarketplaceTax.ProductTaxRate;
                taxAmount = MarketplaceTax.ComputeTax(subtotal);
                platformFee = MarketplaceTax.PlatformFeeAmount;
                total = MarketplaceTax.RoundMoney(subtotal + taxAmount + platformFee);
            }
            else
            {
                total = subtotal;
            }

            // COD: PendingCollection (no proof). Stripe: Pending until Checkout. IBFT: 24h proof window.
            string paymentStatus = PaymentStatuses.Pending;
            DateTime? verificationDeadline = null;
            if (!isDraft)
            {
                if (PaymentMethods.IsCashOnDelivery(paymentMethod))
                {
                    paymentStatus = PaymentStatuses.PendingCollection;
                }
                else if (PaymentMethods.IsStripe(paymentMethod))
                {
                    paymentStatus = PaymentStatuses.Pending;
                }
                else
                {
                    paymentStatus = PaymentStatuses.Pending;
                    verificationDeadline = DateTime.UtcNow.AddHours(24);
                }
            }

            var order = new PlatformOrder
            {
                OrderNumber = orderNumber,
                BuyerUserId = buyerUserId,
                ProviderUserId = providerUserId,
                ProviderRole = providerRole,
                ListingId = listingId,
                ListingTitle = listingTitle,
                ListingDescription = listingDescription,
                PriceSnapshot = unitPrice,
                PriceUnit = request.PriceUnit,
                Quantity = qty,
                SubtotalAmount = subtotal,
                TaxRate = taxRate,
                TaxAmount = taxAmount > 0 ? taxAmount : null,
                PlatformFeeAmount = platformFee > 0 ? platformFee : null,
                TotalAmount = total,
                Status = isDraft ? "Draft" : "Pending",
                PaymentMethod = paymentMethod,
                PaymentStatus = paymentStatus,
                FulfillmentStatus = "Pending",
                ShippingAddress = request.ShippingAddress,
                OrderType = orderType,
                Notes = request.Notes,
                IsCancelled = false,
                CreatedDate = DateTime.UtcNow,
                UpdatedDate = DateTime.UtcNow,
                PaymentVerificationDeadline = verificationDeadline
            };

            order.LineItems.Add(new OrderLineItem
            {
                ProductId = request.ProductId,
                ProductName = listingTitle,
                UnitPrice = unitPrice,
                UnitOfMeasure = request.PriceUnit,
                Quantity = qty,
                LineTotal = subtotal,
                TaxAmount = taxAmount > 0 ? taxAmount : null,
                ListingId = listingId
            });

            order.AuditLogs.Add(new OrderAuditLog
            {
                Action = "Created",
                Details = taxAmount > 0 || platformFee > 0
                    ? $"Order created via {paymentMethod}; subtotal {subtotal:0.00}, tax {taxAmount:0.00} ({MarketplaceTax.PercentDisplay:0}%), platform fee {platformFee:0.00}, payable {total:0.00}"
                    : $"Order created via {paymentMethod}",
                ActorUserId = buyerUserId,
                CreatedAt = DateTime.UtcNow
            });

            _context.PlatformOrders.Add(order);

            // Reserve marketplace stock when the order references a product.
            // COD: commit immediately so inventory deducts once on confirmed order (no unpaid hold / expiry).
            if (request.ProductId is int productId && productId > 0)
            {
                if (await ReserveProductStockAsync(productId, qty, buyerUserId, orderNumber))
                {
                    _reservations.MarkReserved(order);
                    if (!isDraft && PaymentMethods.IsCashOnDelivery(paymentMethod))
                    {
                        await _reservations.CommitAsync(order, buyerUserId);
                    }
                }
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new InvalidOperationException(
                    "Stock for this product just changed. Please review availability and try again.");
            }

            await _invoicePdf.GenerateAndStoreAsync(order, _env.WebRootPath);

            await _context.SaveChangesAsync();

            // Keep in-app alerts short; full totals live on the order page.
            await NotifyOrderPartiesAsync(
                order,
                "New order created",
                $"Order {order.OrderNumber} · {order.ListingTitle}");

            return await MapAsync(order.OrderId);
        }

        public async Task<List<OrderListItemDto>> GetMyOrdersAsync(string userId)
        {
            var ids = await _context.PlatformOrders
                .AsNoTracking()
                .Where(o => o.BuyerUserId == userId || o.ProviderUserId == userId)
                .OrderByDescending(o => o.CreatedDate)
                .Select(o => o.OrderId)
                .Take(100)
                .ToListAsync();

            var list = new List<OrderListItemDto>();
            foreach (var id in ids)
            {
                list.Add(await MapAsync(id));
            }
            return list;
        }

        public async Task<List<OrderListItemDto>> GetProviderOrdersAsync(string providerUserId, bool isPlatformAdmin = false)
        {
            // Platform admins / Super Admin see every marketplace order; vendors see only their sales.
            var query = _context.PlatformOrders.AsNoTracking();
            if (!isPlatformAdmin)
            {
                query = query.Where(o => o.ProviderUserId == providerUserId);
            }

            var ids = await query
                .OrderByDescending(o => o.CreatedDate)
                .Select(o => o.OrderId)
                .Take(isPlatformAdmin ? 500 : 100)
                .ToListAsync();

            var list = new List<OrderListItemDto>();
            foreach (var id in ids)
            {
                list.Add(await MapAsync(id));
            }
            return list;
        }

        public async Task<List<OrderListItemDto>> GetOrdersForPaymentReviewAsync(string userId, bool isAdmin)
        {
            var ids = await _context.PlatformOrders
                .AsNoTracking()
                .Where(o =>
                    o.PaymentStatus == "PendingVerification"
                    && (o.IsCancelled == null || o.IsCancelled == false)
                    && (isAdmin || o.ProviderUserId == userId))
                .OrderBy(o => o.CreatedDate)
                .Select(o => o.OrderId)
                .Take(100)
                .ToListAsync();

            var list = new List<OrderListItemDto>();
            foreach (var id in ids)
            {
                list.Add(await MapAsync(id));
            }

            return list;
        }

        public async Task<OrderListItemDto?> GetOrderAsync(string userId, int orderId, bool isAdmin)
        {
            var order = await _context.PlatformOrders.AsNoTracking()
                .FirstOrDefaultAsync(o => o.OrderId == orderId);
            if (order == null)
            {
                return null;
            }
            if (!isAdmin && order.BuyerUserId != userId && order.ProviderUserId != userId)
            {
                throw new UnauthorizedAccessException("You do not have access to this order.");
            }
            return await MapAsync(orderId);
        }

        public async Task<OrderListItemDto> CancelOrderAsync(string userId, int orderId, CancelOrderRequest request)
        {
            var order = await _context.PlatformOrders
                .Include(o => o.AuditLogs)
                .Include(o => o.LineItems)
                .FirstOrDefaultAsync(o => o.OrderId == orderId)
                ?? throw new InvalidOperationException("Order not found.");

            if (order.BuyerUserId != userId && order.ProviderUserId != userId)
            {
                throw new UnauthorizedAccessException("You cannot cancel this order.");
            }

            if (order.IsCancelled == true || string.Equals(order.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Order is already cancelled.");
            }

            if (string.Equals(order.Status, OrderStatuses.Expired, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("This order has already expired.");
            }

            await using var tx = await _context.BeginTransactionIfSupportedAsync();

            order.IsCancelled = true;
            order.Status = "Cancelled";
            order.CancellationReason = request.Reason.Trim();
            order.CancelledAt = DateTime.UtcNow;
            order.CancelledByUserId = userId;
            order.UpdatedDate = DateTime.UtcNow;

            if (string.Equals(order.ReservationState, OrderReservationStates.Committed, StringComparison.Ordinal))
            {
                await _reservations.RestoreCommittedAsync(
                    order,
                    userId,
                    "OrderCancel",
                    $"Restored stock for cancelled paid order {order.OrderNumber}");
            }
            else
            {
                await _reservations.ReleaseAsync(
                    order,
                    userId,
                    "OrderCancel",
                    $"Released reservation for cancelled order {order.OrderNumber}");
            }

            order.AuditLogs.Add(new OrderAuditLog
            {
                Action = "Cancelled",
                Details = request.Reason.Trim(),
                ActorUserId = userId,
                CreatedAt = DateTime.UtcNow
            });

            // Mentoring order: cancelling frees the booked slot (Cancelled releases it in the unique index).
            var cancelledBooking = await MentorBookingOrderSync.FindBookingAsync(_context, order);
            if (cancelledBooking != null)
            {
                MentorBookingOrderSync.Release(cancelledBooking, order, MentorBookingStatuses.Cancelled);
            }

            await SaveStockChangesAsync();
            if (tx != null)
            {
                await tx.CommitAsync();
            }

            await NotifyOrderPartiesAsync(order, "Order cancelled",
                $"Order {order.OrderNumber} · Cancelled");

            // Mentoring: also send the session-cancelled emails to both parties.
            if (cancelledBooking != null)
            {
                await _bookings.NotifyBookingCancelledAsync(cancelledBooking);
            }

            return await MapAsync(orderId);
        }

        public async Task<object> UploadIbftProofAsync(string userId, int orderId, IFormFile file, string? notes, string? transactionReference)
        {
            if (file == null || file.Length == 0)
            {
                throw new InvalidOperationException("Payment proof file is required.");
            }

            if (file.Length > MaxProofBytes)
            {
                throw new InvalidOperationException("Payment proof must be 10 MB or smaller.");
            }

            var ext = Path.GetExtension(file.FileName);
            if (!AllowedProofExtensions.Contains(ext))
            {
                throw new InvalidOperationException("Only .png, .jpg, .webp, and .pdf payment proofs are allowed.");
            }

            if (!string.IsNullOrWhiteSpace(file.ContentType)
                && !AllowedProofContentTypes.Contains(file.ContentType)
                && !file.ContentType.Equals("application/octet-stream", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Unsupported payment proof content type.");
            }

            await using (var headerStream = file.OpenReadStream())
            {
                if (!await LooksLikeAllowedProofAsync(headerStream, ext))
                {
                    throw new InvalidOperationException("File content does not match a PNG, JPG, WEBP, or PDF.");
                }
            }

            var order = await _context.PlatformOrders
                .Include(o => o.PaymentProofs)
                .Include(o => o.AuditLogs)
                .FirstOrDefaultAsync(o => o.OrderId == orderId)
                ?? throw new InvalidOperationException("Order not found.");

            if (order.BuyerUserId != userId)
            {
                throw new UnauthorizedAccessException("Only the buyer can upload IBFT payment proof.");
            }

            if (PaymentMethods.IsCashOnDelivery(order.PaymentMethod))
            {
                throw new InvalidOperationException("Cash on Delivery orders do not require a payment proof.");
            }

            if (order.IsCancelled == true
                || string.Equals(order.Status, OrderStatuses.Cancelled, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Cancelled orders cannot accept a payment proof.");
            }

            if (PaymentStatuses.IsPaid(order.PaymentStatus))
            {
                throw new InvalidOperationException("This order is already paid.");
            }

            if (PaymentMethods.IsStripe(order.PaymentMethod)
                && PaymentStatuses.IsStripeInFlight(order.PaymentStatus)
                && !string.IsNullOrWhiteSpace(order.StripeCheckoutSessionId))
            {
                throw new InvalidOperationException(
                    "This order is awaiting Stripe card payment. Use card checkout or switch payment method with support.");
            }

            // Mentoring order: proof is only accepted while the session slot is still held for this buyer.
            var booking = await MentorBookingOrderSync.FindBookingAsync(_context, order);
            if (order.MentorBookingId != null
                && (booking == null || !MentorBookingOrderSync.IsHeld(booking, DateTime.UtcNow)))
            {
                throw new InvalidOperationException(
                    "The reserved session slot is no longer held (expired, cancelled or rejected). Please book a new slot.");
            }

            var relativeDir = Path.Combine("uploads", "payment-proofs", orderId.ToString());
            var absoluteDir = Path.Combine(_env.WebRootPath, relativeDir);
            Directory.CreateDirectory(absoluteDir);

            var storedName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
            var absolutePath = Path.Combine(absoluteDir, storedName);
            await using (var stream = System.IO.File.Create(absolutePath))
                await file.CopyToAsync(stream);

            var relativeUrl = $"/{relativeDir.Replace('\\', '/')}/{storedName}";

            var proof = new PaymentProof
            {
                OrderId = orderId,
                UploadedByUserId = userId,
                FileUrl = relativeUrl,
                Notes = notes,
                TransactionReference = transactionReference,
                UploadedDate = DateTime.UtcNow,
                Status = "Pending",
                Amount = order.TotalAmount,
                ContentType = file.ContentType,
                OriginalFileName = Path.GetFileName(file.FileName)
            };

            order.PaymentProofs.Add(proof);
            order.PaymentMethod = PaymentMethods.Ibft;
            order.PaymentStatus = PaymentStatuses.PendingVerification;
            order.PaymentVerificationDeadline = DateTime.UtcNow.AddHours(24);
            order.PaymentReminderSentAt = null;
            order.UpdatedDate = DateTime.UtcNow;

            // Proof uploaded: stop the clock — the stock hold now waits for the vendor/admin decision.
            // If the hold had already expired, approval will revalidate stock before deducting.
            order.ReservationExpiresAt = null;
            if (booking != null)
            {
                // Mentor slot stays held (no deadline) until the mentor/admin approves or rejects the proof.
                MentorBookingOrderSync.HoldForReview(booking, order);
            }
            if (string.Equals(order.Status, OrderStatuses.Expired, StringComparison.OrdinalIgnoreCase))
            {
                order.Status = OrderStatuses.Pending;
            }
            order.AuditLogs.Add(new OrderAuditLog
            {
                Action = "IbftProofUploaded",
                Details = proof.OriginalFileName,
                ActorUserId = userId,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            await _notifications.NotifyUsersAsync(
                new[] { order.ProviderUserId },
                "IBFT payment proof uploaded",
                $"Order {order.OrderNumber} · Payment proof uploaded",
                userId,
                "Payment");

            var provider = await _context.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == order.ProviderUserId);
            if (provider?.Email != null)
            {
                try
                {
                    await _email.SendNewOrderPaymentProofEmailAsync(
                        provider.Email,
                        provider.UserName ?? provider.Email,
                        order.OrderNumber,
                        order.TotalAmount);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed new-order proof email for order {OrderId}", orderId);
                }
            }

            return new
            {
                proofId = proof.PaymentProofId,
                fileUrl = proof.FileUrl,
                status = proof.Status,
                verificationDeadline = order.PaymentVerificationDeadline
            };
        }

        public async Task<OrderListItemDto> VerifyPaymentAsync(string reviewerUserId, int orderId, VerifyPaymentRequest request)
        {
            var order = await _context.PlatformOrders
                .Include(o => o.PaymentProofs)
                .Include(o => o.AuditLogs)
                .Include(o => o.LineItems)
                .FirstOrDefaultAsync(o => o.OrderId == orderId)
                ?? throw new InvalidOperationException("Order not found.");

            if (order.ProviderUserId != reviewerUserId)
            {
                var isAdmin = await _context.SetupPlatformMaster
                    .AnyAsync(p => p.UserId == reviewerUserId && p.RoleName == AppRoles.Admin);
                if (!isAdmin)
                {
                    throw new UnauthorizedAccessException("Only the receiver or an admin can verify payment.");
                }
            }

            var alreadyPaid = PaymentStatuses.IsPaid(order.PaymentStatus);
            var alreadyRejected = PaymentStatuses.IsRejected(order.PaymentStatus);

            // Idempotent: repeating the same decision is a no-op (no second stock deduction / release / email).
            if ((request.Approved && alreadyPaid) || (!request.Approved && alreadyRejected))
            {
                return await MapAsync(orderId);
            }

            if (order.IsCancelled == true
                || string.Equals(order.Status, OrderStatuses.Cancelled, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Cancelled orders cannot be approved or rejected.");
            }

            if (!request.Approved && alreadyPaid)
            {
                throw new InvalidOperationException("This payment was already approved and cannot be rejected.");
            }

            if (!request.Approved && string.IsNullOrWhiteSpace(request.AdminComment))
            {
                throw new InvalidOperationException("A rejection reason is required.");
            }

            if (request.Approved && !PaymentStatuses.IsAwaitingVerification(order.PaymentStatus))
            {
                throw new InvalidOperationException(
                    "Only orders with payment proof awaiting verification can be approved.");
            }

            // Mentoring order: approving confirms the booking, rejecting frees the slot.
            var booking = await MentorBookingOrderSync.FindBookingAsync(_context, order);
            if (request.Approved && order.MentorBookingId != null
                && (booking == null || MentorBookingStatuses.ReleasesSlot(booking.Status)))
            {
                throw new InvalidOperationException(
                    "Cannot approve this payment: the reserved session slot was already released "
                    + $"({booking?.Status ?? "booking missing"}). Reject the payment and refund the buyer instead.");
            }

            await using var tx = await _context.BeginTransactionIfSupportedAsync();

            var proof = order.PaymentProofs.OrderByDescending(p => p.UploadedDate).FirstOrDefault();
            if (proof != null)
            {
                proof.Status = request.Approved ? "Approved" : "Rejected";
                proof.ReviewedByUserId = reviewerUserId;
                proof.ReviewedDate = DateTime.UtcNow;
                proof.AdminComment = request.AdminComment;
            }

            if (request.Approved)
            {
                // Throws when the hold was released (expired / rejected earlier) and stock is no longer available.
                await _reservations.CommitAsync(order, reviewerUserId);
                order.PaymentStatus = PaymentStatuses.Paid;
                order.PaymentVerifiedAt = DateTime.UtcNow;
                order.Status = OrderStatuses.Processing;
                order.FulfillmentStatus = "Ready";
                if (booking != null)
                {
                    MentorBookingOrderSync.Confirm(booking, order);
                }
            }
            else
            {
                await _reservations.ReleaseAsync(
                    order,
                    reviewerUserId,
                    "PaymentRejected",
                    $"Released reservation for rejected payment on order {order.OrderNumber}");
                order.PaymentStatus = PaymentStatuses.Rejected;
                if (booking != null)
                {
                    MentorBookingOrderSync.Release(booking, order, MentorBookingStatuses.Rejected);
                }
            }

            order.ReservationExpiresAt = null;
            order.UpdatedDate = DateTime.UtcNow;
            order.AuditLogs.Add(new OrderAuditLog
            {
                Action = request.Approved ? "PaymentVerified" : "PaymentRejected",
                Details = request.AdminComment,
                ActorUserId = reviewerUserId,
                CreatedAt = DateTime.UtcNow
            });

            await SaveStockChangesAsync();
            if (tx != null)
            {
                await tx.CommitAsync();
            }

            var buyer = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == order.BuyerUserId);
            if (buyer?.Email != null)
            {
                await _email.SendPaymentStatusEmailAsync(
                    buyer.Email,
                    buyer.UserName ?? buyer.Email,
                    order.OrderNumber,
                    order.TotalAmount,
                    request.Approved,
                    request.AdminComment);
            }

            var decisionMessage = request.Approved
                ? $"Order {order.OrderNumber} · Payment verified"
                : $"Order {order.OrderNumber} · Payment rejected";

            await NotifyOrderPartiesAsync(order,
                request.Approved ? "Payment verified" : "Payment rejected",
                decisionMessage);

            if (request.Approved && booking != null)
            {
                await _bookings.NotifyBookingConfirmedAsync(booking);
            }

            return await MapAsync(orderId);
        }

        public async Task<OrderListItemDto> MarkOutForDeliveryAsync(string actorUserId, int orderId, bool isAdmin)
        {
            var order = await _context.PlatformOrders
                .Include(o => o.AuditLogs)
                .FirstOrDefaultAsync(o => o.OrderId == orderId)
                ?? throw new InvalidOperationException("Order not found.");

            if (!isAdmin && order.ProviderUserId != actorUserId)
            {
                throw new UnauthorizedAccessException("Only the vendor or an admin can mark out for delivery.");
            }

            if (order.IsCancelled == true
                || string.Equals(order.Status, OrderStatuses.Cancelled, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Cancelled orders cannot be marked out for delivery.");
            }

            if (order.IsOutForDelivery)
            {
                return await MapAsync(orderId);
            }

            if (PaymentStatuses.BlocksFulfillment(order.PaymentStatus))
            {
                throw new InvalidOperationException("Payment must be confirmed before marking out for delivery.");
            }

            var now = DateTime.UtcNow;
            order.IsOutForDelivery = true;
            order.OutForDeliveryAt = now;
            order.OutForDeliveryByUserId = actorUserId;
            order.Status = OrderStatuses.OutForDelivery;
            order.FulfillmentStatus = FulfillmentStatuses.OutForDelivery;
            order.UpdatedDate = now;
            order.AuditLogs.Add(new OrderAuditLog
            {
                Action = "OutForDelivery",
                Details = "Order marked out for delivery.",
                ActorUserId = actorUserId,
                CreatedAt = now
            });

            await _context.SaveChangesAsync();

            var buyer = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == order.BuyerUserId);
            if (buyer?.Email != null)
            {
                try
                {
                    await _email.SendOrderOutForDeliveryEmailAsync(
                        buyer.Email,
                        buyer.UserName ?? buyer.Email,
                        order.OrderNumber);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed out-for-delivery email to {Email}", buyer.Email);
                }
            }

            await _notifications.NotifyUsersAsync(
                new[] { order.BuyerUserId },
                "Out for delivery",
                $"Order {order.OrderNumber} · Out for delivery",
                actorUserId,
                "Order");

            return await MapAsync(orderId);
        }

        public async Task<OrderListItemDto> MarkOrderReceivedAsync(string buyerUserId, int orderId)
        {
            var order = await _context.PlatformOrders
                .Include(o => o.AuditLogs)
                .FirstOrDefaultAsync(o => o.OrderId == orderId)
                ?? throw new InvalidOperationException("Order not found.");

            if (order.BuyerUserId != buyerUserId)
            {
                throw new UnauthorizedAccessException("Only the buyer can confirm order received.");
            }

            if (order.IsCancelled == true
                || string.Equals(order.Status, OrderStatuses.Cancelled, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Cancelled orders cannot be marked received.");
            }

            if (!order.IsOutForDelivery)
            {
                throw new InvalidOperationException("Order must be out for delivery before it can be marked received.");
            }

            if (order.IsReceived)
            {
                return await MapAsync(orderId);
            }

            var now = DateTime.UtcNow;
            order.IsReceived = true;
            order.ReceivedAt = now;
            order.ReceivedByUserId = buyerUserId;
            order.DeliveredOn = now;
            order.Status = OrderStatuses.Completed;
            order.FulfillmentStatus = FulfillmentStatuses.Delivered;
            order.UpdatedDate = now;
            order.AuditLogs.Add(new OrderAuditLog
            {
                Action = "OrderReceived",
                Details = "Buyer confirmed order received.",
                ActorUserId = buyerUserId,
                CreatedAt = now
            });

            await _context.SaveChangesAsync();

            var provider = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == order.ProviderUserId);
            if (provider?.Email != null)
            {
                try
                {
                    await _email.SendOrderReceivedEmailAsync(
                        provider.Email,
                        provider.UserName ?? provider.Email,
                        order.OrderNumber);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed order-received email to {Email}", provider.Email);
                }
            }

            await _notifications.NotifyUsersAsync(
                new[] { order.ProviderUserId },
                "Order received",
                $"Order {order.OrderNumber} · Received by buyer",
                buyerUserId,
                "Order");

            return await MapAsync(orderId);
        }

        public async Task<OrderListItemDto> SubmitPaymentAsync(string buyerUserId, int orderId)
        {
            var order = await _context.PlatformOrders
                .Include(o => o.AuditLogs)
                .FirstOrDefaultAsync(o => o.OrderId == orderId)
                ?? throw new InvalidOperationException("Order not found.");

            if (order.BuyerUserId != buyerUserId)
            {
                throw new UnauthorizedAccessException("Only the buyer can submit this order for payment.");
            }

            if (!string.Equals(order.Status, "Draft", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Only draft orders can be submitted for payment.");
            }

            if (order.IsCancelled == true)
            {
                throw new InvalidOperationException("Cancelled orders cannot be submitted.");
            }

            order.Status = "Pending";
            order.PaymentStatus = "Pending";
            order.PaymentMethod = string.IsNullOrWhiteSpace(order.PaymentMethod) ? "IBFT" : order.PaymentMethod;
            order.PaymentVerificationDeadline = DateTime.UtcNow.AddHours(24);
            order.UpdatedDate = DateTime.UtcNow;
            order.AuditLogs.Add(new OrderAuditLog
            {
                Action = "SubmittedForPayment",
                Details = "Draft order submitted for payment",
                ActorUserId = buyerUserId,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return await MapAsync(orderId);
        }

        public async Task<object?> CreateStripeCheckoutAsync(string buyerUserId, int orderId, string? successUrl, string? cancelUrl)
        {
            StripePaymentSecurity.AssertConfiguredForSandbox(_stripe);

            if (!_stripeRateLimiter.TryAcquire(buyerUserId))
            {
                throw new InvalidOperationException("Too many card checkout attempts. Wait a minute and try again.");
            }

            var order = await _context.PlatformOrders.FirstOrDefaultAsync(o => o.OrderId == orderId)
                ?? throw new InvalidOperationException("Order not found.");

            if (order.BuyerUserId != buyerUserId)
            {
                throw new UnauthorizedAccessException("Only the buyer can start Stripe checkout.");
            }

            if (PaymentMethods.IsCashOnDelivery(order.PaymentMethod))
            {
                throw new InvalidOperationException("Cash on Delivery orders cannot use card checkout.");
            }

            if (PaymentStatuses.IsPaid(order.PaymentStatus))
            {
                throw new InvalidOperationException("This order is already paid.");
            }

            if (order.IsCancelled == true
                || order.Status is OrderStatuses.Cancelled or OrderStatuses.Expired)
            {
                throw new InvalidOperationException("This order is no longer payable. Please place a new order.");
            }

            var amountMinor = StripePaymentSecurity.AmountMinorUnits(order);
            var currency = StripePaymentSecurity.Currency(_stripe);
            var resolvedSuccess = StripePaymentSecurity.ResolveReturnUrl(
                successUrl, _stripe.SuccessUrl, orderId, _stripe, "Success");
            var resolvedCancel = StripePaymentSecurity.ResolveReturnUrl(
                cancelUrl, _stripe.CancelUrl, orderId, _stripe, "Cancel");

            StripeConfiguration.ApiKey = _stripe.SecretKey;

            var expiresMinutes = Math.Clamp(_stripe.CheckoutExpiresMinutes <= 0 ? 30 : _stripe.CheckoutExpiresMinutes, 30, 24 * 60);
            var meta = new Dictionary<string, string>
            {
                ["orderId"] = order.OrderId.ToString(),
                ["orderNumber"] = order.OrderNumber,
                ["buyerUserId"] = buyerUserId,
                ["amountMinor"] = amountMinor.ToString(),
                ["currency"] = currency
            };

            var options = new SessionCreateOptions
            {
                Mode = "payment",
                SuccessUrl = resolvedSuccess,
                CancelUrl = resolvedCancel,
                ClientReferenceId = order.OrderId.ToString(),
                // Lines come from the stored order total — never from a client-sent amount.
                LineItems = BuildStripeCheckoutLines(order, currency, amountMinor),
                Metadata = meta,
                PaymentIntentData = new SessionPaymentIntentDataOptions
                {
                    Metadata = meta,
                    CaptureMethod = "automatic"
                },
                ExpiresAt = DateTime.UtcNow.AddMinutes(expiresMinutes),
                AllowPromotionCodes = false,
                BillingAddressCollection = "auto",
                // Locked to the authenticated buyer when we have an email.
            };

            var buyerEmail = await _context.Users.AsNoTracking()
                .Where(u => u.Id == buyerUserId)
                .Select(u => u.Email)
                .FirstOrDefaultAsync();
            if (!string.IsNullOrWhiteSpace(buyerEmail))
            {
                options.CustomerEmail = buyerEmail;
            }

            var service = new SessionService();
            var session = await service.CreateAsync(
                options,
                new RequestOptions { IdempotencyKey = StripePaymentSecurity.BuildIdempotencyKey(order) });

            order.StripeCheckoutSessionId = session.Id;
            order.PaymentMethod = PaymentMethods.Stripe;
            order.PaymentStatus = PaymentStatuses.CheckoutStarted;
            order.PaymentVerificationDeadline = null;
            order.UpdatedDate = DateTime.UtcNow;
            _context.OrderAuditLogs.Add(new OrderAuditLog
            {
                OrderId = order.OrderId,
                Action = "StripeCheckoutStarted",
                Details = session.Id,
                ActorUserId = buyerUserId,
                CreatedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Stripe Checkout created order={OrderId} session={SessionId} amountMinor={Amount} currency={Currency}",
                order.OrderId,
                session.Id,
                amountMinor,
                currency);

            // Never return SecretKey / WebhookSecret — publishable key only.
            return new
            {
                sessionId = session.Id,
                url = session.Url,
                publishableKey = _stripe.PublishableKey,
                orderId = order.OrderId,
                amountMinor,
                currency,
                testMode = _stripe.RequireTestMode,
                // Demo / local sync (no webhook required):
                // 1) Stripe redirects to SuccessUrl → SPA calls POST /orders/{id}/stripe-confirm
                // 2) Or open the order and use Sync Stripe payment
                // 3) Optional: stripe listen --forward-to localhost:5185/api/orders/stripe/webhook
                sync = new
                {
                    mode = "return_url_confirm",
                    confirmPath = $"/api/orders/{order.OrderId}/stripe-confirm",
                    successUrl = resolvedSuccess,
                    cancelUrl = resolvedCancel,
                    webhookOptional = string.IsNullOrWhiteSpace(_stripe.WebhookSecret)
                }
            };
        }

        public async Task<OrderListItemDto> ConfirmStripeCheckoutAsync(
            string actorUserId,
            int orderId,
            bool isAdmin = false)
        {
            StripePaymentSecurity.AssertConfiguredForSandbox(_stripe);

            if (!_stripeRateLimiter.TryAcquire(actorUserId))
            {
                throw new InvalidOperationException("Too many payment confirmation attempts. Wait a minute and try again.");
            }

            var order = await _context.PlatformOrders
                .Include(o => o.LineItems)
                .Include(o => o.AuditLogs)
                .FirstOrDefaultAsync(o => o.OrderId == orderId)
                ?? throw new InvalidOperationException("Order not found.");

            if (!isAdmin
                && !string.Equals(order.BuyerUserId, actorUserId, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("Only the buyer (or an admin) can sync Stripe payment.");
            }

            if (PaymentStatuses.IsPaid(order.PaymentStatus))
            {
                return await MapAsync(orderId);
            }

            if (string.IsNullOrWhiteSpace(order.StripeCheckoutSessionId))
            {
                throw new InvalidOperationException("No Stripe checkout session exists for this order. Start card payment first.");
            }

            StripeConfiguration.ApiKey = _stripe.SecretKey;
            var sessionService = new SessionService();
            var session = await sessionService.GetAsync(order.StripeCheckoutSessionId);

            // Stripe can lag a second after redirect — brief retry for demos / sandbox.
            for (var attempt = 0; attempt < 4; attempt++)
            {
                if (string.Equals(session.PaymentStatus, "paid", StringComparison.OrdinalIgnoreCase))
                    break;

                if (attempt == 3)
                    break;

                await Task.Delay(TimeSpan.FromMilliseconds(800 * (attempt + 1)));
                session = await sessionService.GetAsync(order.StripeCheckoutSessionId);
            }

            if (string.Equals(session.PaymentStatus, "paid", StringComparison.OrdinalIgnoreCase))
            {
                StripePaymentSecurity.AssertSessionMatchesOrder(session, order, StripePaymentSecurity.Currency(_stripe));
                await MarkOrderPaidFromStripeAsync(order, session);
                _logger.LogInformation(
                    "Stripe sync OK order={OrderId} session={SessionId} actor={Actor} admin={IsAdmin}",
                    order.OrderId,
                    session.Id,
                    actorUserId,
                    isAdmin);
                return await MapAsync(orderId);
            }

            // Session expired or completed without payment → declined / failed (source of truth = Stripe).
            if (string.Equals(session.Status, "expired", StringComparison.OrdinalIgnoreCase)
                || (string.Equals(session.Status, "complete", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(session.PaymentStatus, "paid", StringComparison.OrdinalIgnoreCase)))
            {
                await MarkOrderFailedFromStripeAsync(
                    order,
                    PaymentStatuses.Declined,
                    $"Stripe session {session.Id} status={session.Status} payment_status={session.PaymentStatus}");
                return await MapAsync(orderId);
            }

            throw new InvalidOperationException(
                $"Stripe payment_status is '{session.PaymentStatus}', expected 'paid'. Try again in a moment.");
        }

        public async Task HandleStripeWebhookAsync(string json, string signatureHeader)
        {
            StripePaymentSecurity.AssertWebhookSecret(_stripe, _env.IsDevelopment());

            if (string.IsNullOrWhiteSpace(_stripe.WebhookSecret))
            {
                // Development without whsec: ignore payload (buyer uses stripe-confirm instead).
                _logger.LogWarning(
                    "Stripe webhook ignored — WebhookSecret not set. Use authenticated POST /orders/{{id}}/stripe-confirm for sandbox.");
                return;
            }

            if (string.IsNullOrWhiteSpace(signatureHeader))
            {
                throw new InvalidOperationException("Missing Stripe-Signature header.");
            }

            if (string.IsNullOrWhiteSpace(json) || json.Length > 512_000)
            {
                throw new InvalidOperationException("Invalid Stripe webhook payload size.");
            }

            Event stripeEvent;
            try
            {
                // Enforce signature + replay window (default Stripe tolerance 300s).
                stripeEvent = EventUtility.ConstructEvent(
                    json,
                    signatureHeader,
                    _stripe.WebhookSecret,
                    throwOnApiVersionMismatch: false);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Stripe webhook signature validation failed.");
                throw new InvalidOperationException("Invalid Stripe webhook signature.");
            }

            await EnsureStripeWebhookEventsTableAsync();

            if (!await TryClaimStripeWebhookEventAsync(stripeEvent.Id, stripeEvent.Type, null))
            {
                _logger.LogInformation("Stripe webhook event {EventId} already processed; skipping.", stripeEvent.Id);
                return;
            }

            var eventType = stripeEvent.Type ?? string.Empty;

            if (eventType is EventTypes.CheckoutSessionCompleted or "checkout.session.completed")
            {
                await HandleCheckoutSessionPaidWebhookAsync(stripeEvent.Data.Object as Session);
                return;
            }

            if (eventType is "checkout.session.expired")
            {
                var expired = stripeEvent.Data.Object as Session;
                var order = await FindOrderForStripeSessionAsync(expired);
                if (order != null && !PaymentStatuses.IsPaid(order.PaymentStatus))
                {
                    await MarkOrderFailedFromStripeAsync(
                        order,
                        PaymentStatuses.Failed,
                        $"Stripe checkout session expired ({expired?.Id}).");
                }
                return;
            }

            if (eventType is EventTypes.PaymentIntentSucceeded or "payment_intent.succeeded")
            {
                var pi = stripeEvent.Data.Object as PaymentIntent;
                var order = await FindOrderForPaymentIntentAsync(pi);
                if (order != null && !PaymentStatuses.IsPaid(order.PaymentStatus))
                {
                    await MarkOrderPaidFromPaymentIntentAsync(order, pi!);
                }
                return;
            }

            if (eventType is EventTypes.PaymentIntentPaymentFailed or "payment_intent.payment_failed")
            {
                var pi = stripeEvent.Data.Object as PaymentIntent;
                var order = await FindOrderForPaymentIntentAsync(pi);
                if (order != null && !PaymentStatuses.IsPaid(order.PaymentStatus))
                {
                    await MarkOrderFailedFromStripeAsync(
                        order,
                        PaymentStatuses.Declined,
                        $"Stripe PaymentIntent failed ({pi?.Id}): {pi?.LastPaymentError?.Message}");
                }
                return;
            }

            if (eventType is EventTypes.ChargeRefunded or "charge.refunded")
            {
                var charge = stripeEvent.Data.Object as Charge;
                PlatformOrder? order = null;
                if (!string.IsNullOrWhiteSpace(charge?.PaymentIntentId))
                {
                    order = await _context.PlatformOrders
                        .Include(o => o.LineItems)
                        .Include(o => o.AuditLogs)
                        .FirstOrDefaultAsync(o => o.StripePaymentIntentId == charge.PaymentIntentId);
                }

                if (order != null && PaymentStatuses.IsPaid(order.PaymentStatus))
                {
                    order.PaymentStatus = PaymentStatuses.Refunded;
                    order.UpdatedDate = DateTime.UtcNow;
                    order.AuditLogs.Add(new OrderAuditLog
                    {
                        Action = "StripeRefunded",
                        Details = charge?.Id,
                        CreatedAt = DateTime.UtcNow
                    });
                    await _context.SaveChangesAsync();
                    await NotifyOrderPartiesAsync(order, "Refund recorded",
                        $"Order {order.OrderNumber} · Refunded");
                }
            }
        }

        public async Task ReconcileStripePendingOrdersAsync(CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(_stripe.SecretKey))
            {
                return;
            }

            await EnsureStripeWebhookEventsTableAsync();

            var pending = await _context.PlatformOrders
                .Include(o => o.LineItems)
                .Include(o => o.AuditLogs)
                .Where(o => o.IsCancelled != true
                    && o.StripeCheckoutSessionId != null
                    && o.StripeCheckoutSessionId != ""
                    && (o.PaymentStatus == PaymentStatuses.CheckoutStarted
                        || o.PaymentStatus == PaymentStatuses.Pending)
                    && o.PaymentMethod == PaymentMethods.Stripe)
                .OrderBy(o => o.UpdatedDate)
                .Take(40)
                .ToListAsync(cancellationToken);

            if (pending.Count == 0)
            {
                return;
            }

            StripeConfiguration.ApiKey = _stripe.SecretKey;
            var sessionService = new SessionService();

            foreach (var order in pending)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var session = await sessionService.GetAsync(order.StripeCheckoutSessionId);
                    if (string.Equals(session.PaymentStatus, "paid", StringComparison.OrdinalIgnoreCase))
                    {
                        if (string.IsNullOrWhiteSpace(order.StripeCheckoutSessionId))
                        {
                            order.StripeCheckoutSessionId = session.Id;
                        }

                        StripePaymentSecurity.AssertSessionMatchesOrder(
                            session, order, StripePaymentSecurity.Currency(_stripe));
                        await MarkOrderPaidFromStripeAsync(order, session);
                        _logger.LogInformation(
                            "Stripe reconcile paid order={OrderId} session={SessionId}",
                            order.OrderId, session.Id);
                        continue;
                    }

                    if (string.Equals(session.Status, "expired", StringComparison.OrdinalIgnoreCase)
                        || (string.Equals(session.Status, "complete", StringComparison.OrdinalIgnoreCase)
                            && !string.Equals(session.PaymentStatus, "paid", StringComparison.OrdinalIgnoreCase)))
                    {
                        await MarkOrderFailedFromStripeAsync(
                            order,
                            PaymentStatuses.Declined,
                            $"Reconcile: session {session.Id} status={session.Status} payment_status={session.PaymentStatus}");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Stripe reconcile failed for order {OrderId}", order.OrderId);
                }
            }
        }

        /// <summary>
        /// Session checkout shows the package and the fixed PKR 200 platform charge as separate
        /// Stripe lines. Their sum is the stored order total.
        /// </summary>
        private static List<SessionLineItemOptions> BuildStripeCheckoutLines(
            PlatformOrder order,
            string currency,
            long amountMinor)
        {
            var fee = order.PlatformFeeAmount ?? 0m;
            var isSession = string.Equals(order.OrderType, OrderTypes.Mentoring, StringComparison.OrdinalIgnoreCase);
            var feeMinor = (long)decimal.Round(fee * 100m, 0, MidpointRounding.AwayFromZero);
            if (!isSession || feeMinor <= 0 || feeMinor >= amountMinor)
            {
                return new List<SessionLineItemOptions>
                {
                    StripeLine(currency, amountMinor, string.IsNullOrWhiteSpace(order.ListingTitle)
                        ? $"Order {order.OrderNumber}"
                        : order.ListingTitle, $"Upstart Order {order.OrderNumber}")
                };
            }

            var packageMinor = amountMinor - feeMinor;
            var packageName = string.IsNullOrWhiteSpace(order.ListingTitle)
                ? $"Order {order.OrderNumber}"
                : order.ListingTitle;
            return new List<SessionLineItemOptions>
            {
                StripeLine(currency, packageMinor, packageName, $"Upstart Order {order.OrderNumber}"),
                StripeLine(currency, feeMinor, "Platform charges", "Upstart platform fee")
            };
        }

        private static SessionLineItemOptions StripeLine(string currency, long unitAmount, string name, string description) =>
            new()
            {
                Quantity = 1,
                PriceData = new SessionLineItemPriceDataOptions
                {
                    Currency = currency,
                    UnitAmount = unitAmount,
                    ProductData = new SessionLineItemPriceDataProductDataOptions
                    {
                        Name = TruncateStripeName(name),
                        Description = description
                    }
                }
            };

        private static string TruncateStripeName(string name) =>
            name.Length <= 120 ? name : name[..117] + "...";

        private async Task HandleCheckoutSessionPaidWebhookAsync(Session? session)
        {
            if (session == null)
            {
                return;
            }

            var order = await FindOrderForStripeSessionAsync(session);
            if (order == null)
            {
                _logger.LogWarning("Stripe webhook session {SessionId} matched no order.", session.Id);
                return;
            }

            if (PaymentStatuses.IsPaid(order.PaymentStatus))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(order.StripeCheckoutSessionId))
            {
                order.StripeCheckoutSessionId = session.Id;
            }

            try
            {
                StripePaymentSecurity.AssertSessionMatchesOrder(session, order, StripePaymentSecurity.Currency(_stripe));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "Stripe webhook integrity check failed for order {OrderId}", order.OrderId);
                throw;
            }

            await MarkOrderPaidFromStripeAsync(order, session);
        }

        private async Task<PlatformOrder?> FindOrderForStripeSessionAsync(Session? session)
        {
            if (session == null)
            {
                return null;
            }

            PlatformOrder? order = null;
            if (session.Metadata != null
                && session.Metadata.TryGetValue("orderId", out var orderIdStr)
                && int.TryParse(orderIdStr, out var orderId))
            {
                order = await _context.PlatformOrders
                    .Include(o => o.LineItems)
                    .Include(o => o.AuditLogs)
                    .FirstOrDefaultAsync(o => o.OrderId == orderId);
            }

            order ??= await _context.PlatformOrders
                .Include(o => o.LineItems)
                .Include(o => o.AuditLogs)
                .FirstOrDefaultAsync(o => o.StripeCheckoutSessionId == session.Id);

            return order;
        }

        private async Task<PlatformOrder?> FindOrderForPaymentIntentAsync(PaymentIntent? pi)
        {
            if (pi == null)
            {
                return null;
            }

            PlatformOrder? order = null;
            if (pi.Metadata != null
                && pi.Metadata.TryGetValue("orderId", out var orderIdStr)
                && int.TryParse(orderIdStr, out var orderId))
            {
                order = await _context.PlatformOrders
                    .Include(o => o.LineItems)
                    .Include(o => o.AuditLogs)
                    .FirstOrDefaultAsync(o => o.OrderId == orderId);
            }

            order ??= await _context.PlatformOrders
                .Include(o => o.LineItems)
                .Include(o => o.AuditLogs)
                .FirstOrDefaultAsync(o => o.StripePaymentIntentId == pi.Id);

            return order;
        }

        private async Task EnsureStripeWebhookEventsTableAsync()
        {
            try
            {
                await _context.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'dbo.STRIPE_WEBHOOK_EVENTS', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.STRIPE_WEBHOOK_EVENTS
    (
        EVENT_ID NVARCHAR(120) NOT NULL CONSTRAINT PK_STRIPE_WEBHOOK_EVENTS PRIMARY KEY,
        EVENT_TYPE NVARCHAR(120) NOT NULL,
        ORDER_ID INT NULL,
        PROCESSED_AT DATETIME2 NOT NULL CONSTRAINT DF_STRIPE_WEBHOOK_EVENTS_PROCESSED_AT DEFAULT (SYSUTCDATETIME())
    );
END");
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Ensure STRIPE_WEBHOOK_EVENTS skipped or failed.");
            }
        }

        private async Task<bool> TryClaimStripeWebhookEventAsync(string? eventId, string? eventType, int? orderId)
        {
            if (string.IsNullOrWhiteSpace(eventId))
            {
                return true;
            }

            if (!StripePaymentSecurity.TryMarkEventProcessed(eventId))
            {
                return false;
            }

            try
            {
                if (await _context.StripeWebhookEvents.AsNoTracking()
                        .AnyAsync(e => e.EventId == eventId))
                {
                    return false;
                }

                _context.StripeWebhookEvents.Add(new StripeWebhookEvent
                {
                    EventId = eventId,
                    EventType = eventType ?? "",
                    OrderId = orderId,
                    ProcessedAt = DateTime.UtcNow
                });
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException)
            {
                return false;
            }
        }

        private async Task MarkOrderPaidFromPaymentIntentAsync(PlatformOrder order, PaymentIntent pi)
        {
            if (pi.Amount != StripePaymentSecurity.AmountMinorUnits(order))
            {
                _logger.LogError(
                    "Stripe PI amount mismatch order={OrderId} pi={PiAmount} order={OrderAmount}",
                    order.OrderId, pi.Amount, StripePaymentSecurity.AmountMinorUnits(order));
                throw new InvalidOperationException("Stripe PaymentIntent amount does not match the order.");
            }

            // Synthesize a session-like mark using PI id only.
            await using var tx = await _context.BeginTransactionIfSupportedAsync();
            string? stockWarning = null;
            try
            {
                await _reservations.CommitAsync(order, "stripe");
            }
            catch (InvalidOperationException ex)
            {
                stockWarning = ex.Message;
                _logger.LogWarning(ex, "Stripe PI paid order {OrderId} but stock could not be committed.", order.OrderId);
            }

            order.PaymentStatus = PaymentStatuses.Paid;
            order.Status = OrderStatuses.Processing;
            order.FulfillmentStatus = "Ready";
            order.PaymentMethod = PaymentMethods.Stripe;
            order.StripePaymentIntentId = pi.Id;
            order.PaymentVerifiedAt = DateTime.UtcNow;
            order.ReservationExpiresAt = null;
            order.PaymentVerificationDeadline = null;
            order.UpdatedDate = DateTime.UtcNow;

            var stripeBooking = await MentorBookingOrderSync.FindBookingAsync(_context, order);
            if (stripeBooking != null && !MentorBookingStatuses.ReleasesSlot(stripeBooking.Status))
            {
                MentorBookingOrderSync.Confirm(stripeBooking, order);
            }

            _context.OrderAuditLogs.Add(new OrderAuditLog
            {
                OrderId = order.OrderId,
                Action = "StripePaid",
                Details = pi.Id,
                CreatedAt = DateTime.UtcNow
            });

            await SaveStockChangesAsync();
            if (tx != null)
            {
                await tx.CommitAsync();
            }

            await NotifyOrderPartiesAsync(order, "Payment received",
                stockWarning == null
                    ? $"Order {order.OrderNumber} · Payment received"
                    : $"Order {order.OrderNumber} · Payment received. Stock note: {stockWarning}");

            if (stripeBooking != null)
            {
                await _bookings.NotifyBookingConfirmedAsync(stripeBooking);
            }
        }

        private async Task MarkOrderFailedFromStripeAsync(PlatformOrder order, string paymentStatus, string details)
        {
            if (PaymentStatuses.IsPaid(order.PaymentStatus))
            {
                return;
            }

            if (string.Equals(order.PaymentStatus, paymentStatus, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            order.PaymentStatus = paymentStatus;
            order.UpdatedDate = DateTime.UtcNow;
            order.AuditLogs.Add(new OrderAuditLog
            {
                Action = "StripePaymentFailed",
                Details = details.Length > 1900 ? details[..1900] : details,
                CreatedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();

            await NotifyOrderPartiesAsync(order, "Card payment declined",
                $"Order {order.OrderNumber} · Card payment declined");
        }

        private async Task MarkOrderPaidFromStripeAsync(PlatformOrder order, Session session)
        {
            if (PaymentStatuses.IsPaid(order.PaymentStatus))
            {
                return;
            }

            await using var tx = await _context.BeginTransactionIfSupportedAsync();

            string? stockWarning = null;
            try
            {
                await _reservations.CommitAsync(order, "stripe");
            }
            catch (InvalidOperationException ex)
            {
                // Money was already captured: keep the order paid and flag it for manual follow-up.
                stockWarning = ex.Message;
                _logger.LogWarning(ex, "Stripe paid order {OrderId} but stock could not be committed.", order.OrderId);
            }

            order.PaymentStatus = PaymentStatuses.Paid;
            order.Status = OrderStatuses.Processing;
            order.FulfillmentStatus = "Ready";
            order.PaymentMethod = PaymentMethods.Stripe;
            order.StripeCheckoutSessionId = session.Id ?? order.StripeCheckoutSessionId;
            order.StripePaymentIntentId = session.PaymentIntentId ?? order.StripePaymentIntentId;
            order.PaymentVerifiedAt = DateTime.UtcNow;
            order.ReservationExpiresAt = null;
            order.PaymentVerificationDeadline = null;

            var stripeBooking = await MentorBookingOrderSync.FindBookingAsync(_context, order);
            if (stripeBooking != null && !MentorBookingStatuses.ReleasesSlot(stripeBooking.Status))
            {
                MentorBookingOrderSync.Confirm(stripeBooking, order);
            }
            order.UpdatedDate = DateTime.UtcNow;
            _context.OrderAuditLogs.Add(new OrderAuditLog
            {
                OrderId = order.OrderId,
                Action = "StripePaid",
                Details = session.Id,
                CreatedAt = DateTime.UtcNow
            });
            if (stockWarning != null)
            {
                _context.OrderAuditLogs.Add(new OrderAuditLog
                {
                    OrderId = order.OrderId,
                    Action = "StockUnavailableAfterPayment",
                    Details = stockWarning.Length > 1900 ? stockWarning[..1900] : stockWarning,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await SaveStockChangesAsync();
            if (tx != null)
            {
                await tx.CommitAsync();
            }

            await NotifyOrderPartiesAsync(order, "Payment received",
                stockWarning == null
                    ? $"Order {order.OrderNumber} · Payment received"
                    : $"Order {order.OrderNumber} · Payment received. Stock note: {stockWarning}");

            if (stripeBooking != null)
            {
                await _bookings.NotifyBookingConfirmedAsync(stripeBooking);
            }
        }

        private static async Task<bool> LooksLikeAllowedProofAsync(Stream stream, string extension)
        {
            var header = new byte[12];
            var read = await stream.ReadAsync(header.AsMemory(0, header.Length));
            if (read < 4)
            {
                return false;
            }

            var ext = (extension ?? string.Empty).ToLowerInvariant();
            // PNG
            if (ext is ".png" && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47)
            {
                return true;
            }

            // JPEG
            if (ext is ".jpg" or ".jpeg" && header[0] == 0xFF && header[1] == 0xD8)
            {
                return true;
            }

            // WEBP: RIFF....WEBP
            if (ext is ".webp"
                && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                && read >= 12
                && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50)
            {
                return true;
            }

            // PDF %PDF
            if (ext is ".pdf" && header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46)
            {
                return true;
            }

            return false;
        }

        public async Task ProcessPaymentVerificationRemindersAsync(CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            var cutoff24 = now.AddHours(-24);
            var cutoff48 = now.AddHours(-48);

            // 24h: proof uploaded, still PendingVerification → remind provider once.
            var overdueProviders = await _context.PlatformOrders
                .Include(o => o.PaymentProofs)
                .Where(o => o.PaymentStatus == "PendingVerification"
                            && (o.IsCancelled == null || o.IsCancelled == false)
                            && o.PaymentReminderSentAt == null
                            && o.PaymentProofs.Any(p => p.UploadedDate <= cutoff24))
                .Take(50)
                .ToListAsync(cancellationToken);

            foreach (var order in overdueProviders)
            {
                cancellationToken.ThrowIfCancellationRequested();

                await _notifications.NotifyUsersAsync(
                    new[] { order.ProviderUserId },
                    "Payment verification overdue",
                    $"Order {order.OrderNumber} · Payment verification overdue",
                    order.BuyerUserId,
                    "Payment");

                var provider = await _context.Users.AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Id == order.ProviderUserId, cancellationToken);
                if (provider?.Email != null)
                {
                    try
                    {
                        await _email.SendPlatformNotificationEmailAsync(
                            provider.Email,
                            "Payment verification overdue — Upstart",
                            $"Please verify payment for order {order.OrderNumber} (Order ID {order.OrderId}) within the platform. The 24-hour acknowledgment window has passed.");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to email payment reminder for order {OrderId}", order.OrderId);
                    }
                }

                order.PaymentReminderSentAt = now;
                order.LastPendingReminderAt = now;
                order.UpdatedDate = now;
            }

            // 48h: still pending → escalate to admins once.
            var escalate = await _context.PlatformOrders
                .Include(o => o.PaymentProofs)
                .Where(o => o.PaymentStatus == "PendingVerification"
                            && (o.IsCancelled == null || o.IsCancelled == false)
                            && o.AdminEscalationSentAt == null
                            && o.PaymentProofs.Any(p => p.UploadedDate <= cutoff48))
                .Take(50)
                .ToListAsync(cancellationToken);

            if (escalate.Count > 0)
            {
                var adminIds = await _context.SetupPlatformMaster.AsNoTracking()
                    .Where(p => p.RoleName == AppRoles.Admin)
                    .Select(p => p.UserId)
                    .ToListAsync(cancellationToken);

                var adminUsers = await _context.Users.AsNoTracking()
                    .Where(u => adminIds.Contains(u.Id) && u.Email != null)
                    .ToListAsync(cancellationToken);

                foreach (var order in escalate)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var msg =
                        $"Order {order.OrderNumber} · Escalated for payment verification";

                    if (adminIds.Count > 0)
                    {
                        await _notifications.NotifyUsersAsync(
                            adminIds,
                            "Payment verification escalation",
                            msg,
                            order.BuyerUserId,
                            "Payment");
                    }

                    foreach (var admin in adminUsers)
                    {
                        try
                        {
                            await _email.SendPlatformNotificationEmailAsync(
                                admin.Email!,
                                "Admin escalation: payment proof awaiting approval — Upstart",
                                msg);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed admin escalation email for order {OrderId}", order.OrderId);
                        }
                    }

                    order.AdminEscalationSentAt = now;
                    order.UpdatedDate = now;
                }
            }

            if (overdueProviders.Count > 0 || escalate.Count > 0)
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
        }

        public string GetInvoicePhysicalPath(string relativeUrl)
        {
            var trimmed = relativeUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            return Path.Combine(_env.WebRootPath, trimmed);
        }

        /// <summary>Rebuild invoice HTML+PDF from the current template (names only — no user IDs).</summary>
        public async Task<string> RegenerateInvoiceAsync(string userId, int orderId, bool isAdmin)
        {
            var order = await _context.PlatformOrders
                .Include(o => o.LineItems)
                .FirstOrDefaultAsync(o => o.OrderId == orderId)
                ?? throw new InvalidOperationException("Order not found.");

            if (!isAdmin
                && !string.Equals(order.BuyerUserId, userId, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(order.ProviderUserId, userId, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("You do not have access to this invoice.");
            }

            var url = await _invoicePdf.GenerateAndStoreAsync(order, _env.WebRootPath);
            await _context.SaveChangesAsync();
            return url;
        }

        private async Task NotifyOrderPartiesAsync(PlatformOrder order, string title, string message)
        {
            var recipients = new HashSet<string> { order.BuyerUserId, order.ProviderUserId };
            var admins = await _context.SetupPlatformMaster.AsNoTracking()
                .Where(p => p.RoleName == AppRoles.Admin)
                .Select(p => p.UserId)
                .ToListAsync();
            foreach (var a in admins)
            {
                recipients.Add(a);
            }

            await _notifications.NotifyUsersAsync(recipients, title, message, order.BuyerUserId, "Order");

            var users = await _context.Users.AsNoTracking()
                .Where(u => recipients.Contains(u.Id) && u.Email != null)
                .ToListAsync();

            foreach (var user in users)
            {
                try
                {
                    var body = $"{message}\n\nOrder ID: {order.OrderId}\nOrder Number: {order.OrderNumber}";
                    if (!string.IsNullOrWhiteSpace(order.InvoiceUrl))
                    {
                        body += $"\nInvoice: {order.InvoiceUrl}";
                    }
                    await _email.SendPlatformNotificationEmailAsync(user.Email!, title, body);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed order email to {Email}", user.Email);
                }
            }
        }

        /// <summary>Reserves stock for a product order. Returns true when stock was actually held.</summary>
        private async Task<bool> ReserveProductStockAsync(int productId, int qty, string actorUserId, string orderNumber)
        {
            var product = await _context.MarketplaceItems
                .FirstOrDefaultAsync(p => p.Id == productId && p.Status != ProductStatuses.Deleted)
                ?? throw new InvalidOperationException("Marketplace product not found for this order.");

            if (!product.ManageStock)
            {
                return false;
            }

            var available = product.CurrentQuantity - product.ReservedQuantity;
            if (available < qty && !product.AllowBackorders)
            {
                throw new InvalidOperationException(
                    $"Insufficient stock for '{product.Name}'. Available: {Math.Max(0, available)}, requested: {qty}.");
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

        /// <summary>
        /// Saves stock-affecting changes. MarketplaceItem.RowVersion makes concurrent reserve / commit /
        /// release attempts fail instead of silently overselling; surface that as a retryable message.
        /// </summary>
        private async Task SaveStockChangesAsync()
        {
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new InvalidOperationException(
                    "Stock for one of the products changed while this order was being processed. Please try again.");
            }
        }

        /// <summary>Prefer login username (e.g. amna.salman); fall back to email.</summary>
        private static string FormatUserHandle(string? userName, string? email)
        {
            if (!string.IsNullOrWhiteSpace(userName))
            {
                return userName.Trim();
            }

            return string.IsNullOrWhiteSpace(email) ? "" : email.Trim();
        }

        private async Task<OrderListItemDto> MapAsync(int orderId)
        {
            var order = await _context.PlatformOrders
                .AsNoTracking()
                .Include(o => o.LineItems)
                .Include(o => o.PaymentProofs)
                .FirstAsync(o => o.OrderId == orderId);

            var latestRejectedProof = order.PaymentProofs
                .Where(p => string.Equals(p.Status, "Rejected", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(p => p.ReviewedDate ?? p.UploadedDate)
                .FirstOrDefault();

            var partyIds = new[] { order.BuyerUserId, order.ProviderUserId }
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct()
                .ToList();
            var parties = await _context.Users.AsNoTracking()
                .Where(u => partyIds.Contains(u.Id))
                .Select(u => new { u.Id, u.UserName, u.Email })
                .ToListAsync();
            var buyer = parties.FirstOrDefault(u => u.Id == order.BuyerUserId);
            var provider = parties.FirstOrDefault(u => u.Id == order.ProviderUserId);

            return new OrderListItemDto
            {
                OrderId = order.OrderId,
                OrderNumber = order.OrderNumber,
                ListingTitle = order.ListingTitle,
                TotalAmount = order.TotalAmount,
                SubtotalAmount = order.SubtotalAmount
                    ?? (order.TotalAmount - (order.TaxAmount ?? 0m) - (order.PlatformFeeAmount ?? 0m)),
                TaxRate = order.TaxRate ?? 0m,
                TaxAmount = order.TaxAmount ?? 0m,
                PlatformFeeAmount = order.PlatformFeeAmount ?? 0m,
                Status = order.Status,
                PaymentStatus = order.PaymentStatus,
                PaymentStatusColor = order.PaymentStatusColor,
                PaymentMethod = order.PaymentMethod,
                InvoiceUrl = order.InvoiceUrl,
                InvoiceNumber = order.InvoiceNumber,
                CreatedDate = order.CreatedDate,
                IsCancelled = order.IsCancelled == true,
                BuyerUserId = order.BuyerUserId,
                BuyerName = FormatUserHandle(buyer?.UserName, buyer?.Email),
                BuyerEmail = buyer?.Email,
                ProviderUserId = order.ProviderUserId,
                ProviderName = FormatUserHandle(provider?.UserName, provider?.Email),
                OrderType = order.OrderType,
                MentorBookingId = order.MentorBookingId,
                ReservationState = order.ReservationState,
                ReservationExpiresAt = order.ReservationExpiresAt,
                ShippingAddress = order.ShippingAddress,
                FulfillmentStatus = order.FulfillmentStatus,
                PaymentVerifiedAt = order.PaymentVerifiedAt,
                IsOutForDelivery = order.IsOutForDelivery,
                OutForDeliveryAt = order.OutForDeliveryAt,
                OutForDeliveryByUserId = order.OutForDeliveryByUserId,
                IsReceived = order.IsReceived,
                ReceivedAt = order.ReceivedAt,
                ReceivedByUserId = order.ReceivedByUserId,
                StripePaymentIntentId = order.StripePaymentIntentId,
                StripeCheckoutSessionId = order.StripeCheckoutSessionId,
                PaymentRejectionReason = PaymentStatuses.IsRejected(order.PaymentStatus)
                    ? latestRejectedProof?.AdminComment
                    : null,
                LineItems = order.LineItems.Select(l => (object)new
                {
                    l.Id,
                    l.ProductId,
                    l.ProductName,
                    l.UnitPrice,
                    l.Quantity,
                    l.LineTotal,
                    TaxAmount = l.TaxAmount ?? 0m,
                    LinePayable = MarketplaceTax.RoundMoney(l.LineTotal + (l.TaxAmount ?? 0m)),
                    UnitOfMeasure = l.UnitOfMeasure ?? order.PriceUnit
                }).ToList(),
                PaymentProofs = order.PaymentProofs.Select(p => (object)new
                {
                    p.PaymentProofId,
                    p.FileUrl,
                    p.Status,
                    p.UploadedDate,
                    p.OriginalFileName,
                    p.ContentType,
                    p.TransactionReference,
                    p.Notes,
                    p.Amount,
                    p.AdminComment,
                    p.ReviewedByUserId,
                    p.ReviewedDate
                }).ToList()
            };
        }
    }
}