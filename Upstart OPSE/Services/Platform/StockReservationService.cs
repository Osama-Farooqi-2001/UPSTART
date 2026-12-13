using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Helpers;

namespace Upstart.Services.Platform
{
    public interface IStockReservationService
    {
        /// <summary>How long unpaid orders hold stock before the reservation expires.</summary>
        TimeSpan ReservationWindow { get; }

        /// <summary>Stamps an order whose lines were just reserved (state + expiry).</summary>
        void MarkReserved(PlatformOrder order);

        /// <summary>
        /// Payment approved: deducts CurrentQuantity and clears the reserve. Idempotent (no-op when already
        /// committed). When the hold was already released (expired / rejected), stock is revalidated first.
        /// Requires <see cref="PlatformOrder.LineItems"/> to be loaded. Does not save.
        /// </summary>
        Task CommitAsync(PlatformOrder order, string actorUserId);

        /// <summary>
        /// Releases the reserved quantity (reject / cancel / expiry). Idempotent. Requires
        /// <see cref="PlatformOrder.LineItems"/> to be loaded. Does not save.
        /// </summary>
        Task ReleaseAsync(PlatformOrder order, string actorUserId, string reason, string notes);

        /// <summary>
        /// Restores on-hand stock for a previously committed (paid) sale when the order is cancelled.
        /// Idempotent when reservation is no longer Committed. Requires LineItems. Does not save.
        /// </summary>
        Task RestoreCommittedAsync(PlatformOrder order, string actorUserId, string reason, string notes);

        /// <summary>Expires unpaid orders whose reservation window elapsed. Returns the number expired.</summary>
        Task<int> ExpireDueReservationsAsync(CancellationToken cancellationToken);
    }

    public class StockReservationService : IStockReservationService
    {
        private const string SystemActor = "system";
        private const int BatchSize = 50;

        private readonly AppDbContext _context;
        private readonly IStockAlertService _stockAlerts;
        private readonly INotificationService _notifications;
        private readonly ILogger<StockReservationService> _logger;

        public StockReservationService(AppDbContext context,IStockAlertService stockAlerts,INotificationService notifications,IConfiguration configuration,ILogger<StockReservationService> logger)
        {
            _context = context;
            _stockAlerts = stockAlerts;
            _notifications = notifications;
            _logger = logger;

            var hours = 24d;
            if (double.TryParse(configuration["Marketplace:ReservationHours"],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var configured)&& configured > 0)
            {
                hours = Math.Min(configured, 24 * 14);
            }

            ReservationWindow = TimeSpan.FromHours(hours);
        }

        public TimeSpan ReservationWindow { get; }

        public void MarkReserved(PlatformOrder order)
        {
            order.ReservationState = OrderReservationStates.Reserved;

            // COD holds never expire — stock is committed immediately after reserve on order create.
            if (PaymentMethods.IsCashOnDelivery(order.PaymentMethod)
                || string.Equals(order.PaymentStatus, "CashOnDelivery", StringComparison.OrdinalIgnoreCase))
            {
                order.ReservationExpiresAt = null;
                return;
            }

            order.ReservationExpiresAt = DateTime.UtcNow.Add(ReservationWindow);
        }

        public async Task CommitAsync(PlatformOrder order, string actorUserId)
        {
            if (string.Equals(order.ReservationState, OrderReservationStates.Committed, StringComparison.Ordinal))
            {
                return;
            }

            var lines = ProductLines(order);
            if (lines.Count == 0)
            {
                return;
            }

            var held = IsReservationHeld(order);
            var products = await LoadProductsAsync(lines);

            // Validate every line before mutating anything.
            if (!held)
            {
                foreach (var line in lines)
                {
                    if (!products.TryGetValue(line.ProductId!.Value, out var product))
                    {
                        throw new InvalidOperationException($"Product '{line.ProductName}' no longer exists, so the order cannot be approved.");
                    }

                    if (!product.ManageStock || product.AllowBackorders)
                    {
                        continue;
                    }

                    var available = product.CurrentQuantity - product.ReservedQuantity;

                    if (available < line.Quantity)
                    {
                        throw new InvalidOperationException($"Cannot approve order {order.OrderNumber}: its stock reservation was released and only "+ $"{Math.Max(0, available)} of '{product.Name}' is available (needs {line.Quantity}).");
                    }
                }
            }

            foreach (var line in lines)
            {
                if (!products.TryGetValue(line.ProductId!.Value, out var product) || !product.ManageStock)
                {
                    continue;
                }

                var qty = line.Quantity;

                var previousCurrent = product.CurrentQuantity;

                product.CurrentQuantity = Math.Max(0, product.CurrentQuantity - qty);

                if (held)
                {
                    product.ReservedQuantity = Math.Max(0, product.ReservedQuantity - Math.Min(product.ReservedQuantity, qty));
                }

                product.UpdatedAt = DateTime.UtcNow;

                _context.InventoryTransactions.Add(new InventoryTransaction
                {
                    ProductId = product.Id,
                    VendorId = product.VendorId,
                    TransactionType = InventoryMovementTypes.Sale,
                    PreviousQuantity = previousCurrent,
                    NewQuantity = product.CurrentQuantity,
                    QuantityChanged = -qty,
                    Reason = "PaymentApproved",
                    Notes = held
                        ? $"Sale for paid order {order.OrderNumber}"
                        : $"Sale for paid order {order.OrderNumber} (stock revalidated after released reservation)",
                    ReferenceId = order.OrderNumber,
                    CreatedBy = actorUserId,
                    UnitValue = product.Price,
                    LineValue = product.Price * qty,
                    CreatedAt = DateTime.UtcNow
                });

                await _stockAlerts.EvaluateAfterStockChangeAsync(product);
            }

            order.ReservationState = OrderReservationStates.Committed;
            order.ReservationExpiresAt = null;
        }

        public async Task ReleaseAsync(PlatformOrder order, string actorUserId, string reason, string notes)
        {
            if (!IsReservationHeld(order))
            {
                return;
            }

            var lines = ProductLines(order);
            if (lines.Count == 0)
            {
                return;
            }

            var products = await LoadProductsAsync(lines);

            foreach (var line in lines)
            {
                if (!products.TryGetValue(line.ProductId!.Value, out var product) || !product.ManageStock)
                {
                    continue;
                }

                var releaseQty = Math.Min(product.ReservedQuantity, line.Quantity);
                if (releaseQty <= 0)
                {
                    continue;
                }

                var previous = product.ReservedQuantity;
                product.ReservedQuantity -= releaseQty;
                product.UpdatedAt = DateTime.UtcNow;

                _context.InventoryTransactions.Add(new InventoryTransaction
                {
                    ProductId = product.Id,
                    VendorId = product.VendorId,
                    TransactionType = InventoryMovementTypes.Release,
                    PreviousQuantity = previous,
                    NewQuantity = product.ReservedQuantity,
                    QuantityChanged = -releaseQty,
                    Reason = reason,
                    Notes = notes,
                    ReferenceId = order.OrderNumber,
                    CreatedBy = actorUserId,
                    UnitValue = product.Price,
                    LineValue = -(product.Price * releaseQty),
                    CreatedAt = DateTime.UtcNow
                });
            }

            order.ReservationState = OrderReservationStates.Released;
            order.ReservationExpiresAt = null;
        }

        public async Task RestoreCommittedAsync(PlatformOrder order, string actorUserId, string reason, string notes)
        {
            if (!string.Equals(order.ReservationState, OrderReservationStates.Committed, StringComparison.Ordinal))
            {
                return;
            }

            var lines = ProductLines(order);
            if (lines.Count == 0)
            {
                order.ReservationState = OrderReservationStates.Released;
                order.ReservationExpiresAt = null;
                return;
            }

            var products = await LoadProductsAsync(lines);

            foreach (var line in lines)
            {
                if (!products.TryGetValue(line.ProductId!.Value, out var product) || !product.ManageStock)
                {
                    continue;
                }

                var qty = line.Quantity;
                if (qty <= 0)
                {
                    continue;
                }

                var previous = product.CurrentQuantity;
                product.CurrentQuantity += qty;
                product.UpdatedAt = DateTime.UtcNow;

                _context.InventoryTransactions.Add(new InventoryTransaction
                {
                    ProductId = product.Id,
                    VendorId = product.VendorId,
                    TransactionType = InventoryMovementTypes.Return,
                    PreviousQuantity = previous,
                    NewQuantity = product.CurrentQuantity,
                    QuantityChanged = qty,
                    Reason = reason,
                    Notes = notes,
                    ReferenceId = order.OrderNumber,
                    CreatedBy = actorUserId,
                    UnitValue = product.Price,
                    LineValue = product.Price * qty,
                    CreatedAt = DateTime.UtcNow
                });

                await _stockAlerts.EvaluateAfterStockChangeAsync(product);
            }

            order.ReservationState = OrderReservationStates.Released;
            order.ReservationExpiresAt = null;
        }

        public async Task<int> ExpireDueReservationsAsync(CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            var dueIds = await _context.PlatformOrders
                .AsNoTracking()
                .Where(o =>
                    o.ReservationState == OrderReservationStates.Reserved
                    && o.ReservationExpiresAt != null
                    && o.ReservationExpiresAt <= now
                    && (o.IsCancelled == null || o.IsCancelled == false)
                    && o.PaymentStatus != "PendingVerification"
                    && o.PaymentStatus != "Paid"
                    && o.PaymentStatus != "CashOnDelivery"
                    && o.PaymentMethod != PaymentMethods.Cod
                    && o.PaymentMethod != "Cash on Delivery"
                    && o.PaymentMethod != "CashOnDelivery")
                .OrderBy(o => o.ReservationExpiresAt)
                .Select(o => o.OrderId)
                .Take(BatchSize)
                .ToListAsync(cancellationToken);

            var expired = 0;
            foreach (var orderId in dueIds)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (await ExpireOneAsync(orderId, cancellationToken))
                {
                    expired++;
                }
            }

            return expired;
        }

        private async Task<bool> ExpireOneAsync(int orderId, CancellationToken cancellationToken)
        {
            await using var tx = await _context.BeginTransactionIfSupportedAsync(cancellationToken);
            try
            {
                var now = DateTime.UtcNow;
                var order = await _context.PlatformOrders
                    .Include(o => o.LineItems)
                    .Include(o => o.AuditLogs)
                    .FirstOrDefaultAsync(o => o.OrderId == orderId, cancellationToken);

                // Re-check under the transaction: payment proof may have arrived since the scan.
                if (order == null
                    || order.ReservationState != OrderReservationStates.Reserved
                    || order.ReservationExpiresAt == null
                    || order.ReservationExpiresAt > now
                    || order.IsCancelled == true
                    || order.PaymentStatus is "PendingVerification" or "Paid" or "CashOnDelivery"
                    || PaymentMethods.IsCashOnDelivery(order.PaymentMethod))
                {
                    return false;
                }

                await ReleaseAsync(
                    order,
                    SystemActor,
                    "ReservationExpired",
                    $"Reservation expired for unpaid order {order.OrderNumber}");

                order.Status = OrderStatuses.Expired;
                order.PaymentStatus = "Expired";
                order.UpdatedDate = now;

                // Mentoring order: the slot hold lapses with the order (Expired frees the slot).
                var booking = await MentorBookingOrderSync.FindBookingAsync(_context, order, cancellationToken);
                if (booking != null
                    && string.Equals(booking.Status, MentorBookingStatuses.Pending, StringComparison.OrdinalIgnoreCase))
                {
                    MentorBookingOrderSync.Release(booking, order, MentorBookingStatuses.Expired);
                }

                order.AuditLogs.Add(new OrderAuditLog
                {
                    Action = "ReservationExpired",
                    Details = booking != null
                        ? $"Mentor session slot hold expired after {ReservationWindow.TotalHours:0.##}h without payment proof."
                        : $"Stock reservation expired after {ReservationWindow.TotalHours:0.##}h without payment proof.",
                    ActorUserId = SystemActor,
                    CreatedAt = now
                });

                await _context.SaveChangesAsync(cancellationToken);
                if (tx != null)
                {
                    await tx.CommitAsync(cancellationToken);
                }

                await NotifyBuyerAsync(order);
                return true;
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(ex, "Stock changed while expiring order {OrderId}; will retry next cycle.", orderId);
                _context.ChangeTracker.Clear();
                return false;
            }
        }

        private async Task NotifyBuyerAsync(PlatformOrder order)
        {
            try
            {
                var message = order.MentorBookingId != null
                    ? $"Order {order.OrderNumber} was not paid in time, so your mentoring session slot was released. "
                      + "Book a new slot if you still want this session."
                    : $"Order {order.OrderNumber} was not paid in time, so its reserved stock was released. "
                      + "Place a new order if you still want these items.";

                await _notifications.NotifyUsersAsync(
                    new[] { order.BuyerUserId },
                    "Order reservation expired",
                    message,
                    order.ProviderUserId,
                    "Order");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to notify buyer about expired order {OrderId}", order.OrderId);
            }
        }

        private static List<OrderLineItem> ProductLines(PlatformOrder order) =>
            order.LineItems.Where(l => l.ProductId is > 0 && l.Quantity > 0).ToList();

        /// <summary>
        /// True while stock is held for the order. Legacy orders created before RESERVATION_STATE existed
        /// are treated as held when they are still open and unpaid.
        /// </summary>
        private static bool IsReservationHeld(PlatformOrder order)
        {
            if (string.Equals(order.ReservationState, OrderReservationStates.Reserved, StringComparison.Ordinal))
            {
                return true;
            }

            if (order.ReservationState != null)
            {
                return false;
            }

            return order.IsCancelled != true && order.Status is not (OrderStatuses.Paid or OrderStatuses.Cancelled or OrderStatuses.Expired) && order.PaymentStatus is not ("Paid" or "Rejected" or "Expired");
        }

        private async Task<Dictionary<int, MarketplaceItem>> LoadProductsAsync(List<OrderLineItem> lines)
        {
            var ids = lines.Select(l => l.ProductId!.Value).Distinct().ToList();
            return await _context.MarketplaceItems
                .Where(p => ids.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);
        }
    }
}
