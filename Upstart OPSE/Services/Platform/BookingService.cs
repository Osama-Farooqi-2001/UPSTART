using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Helpers;
using Upstart.Models;
using Upstart.Models.Platform;
using Upstart.Services.Email;

namespace Upstart.Services.Platform
{
    /// <summary>
    /// Raised when the requested mentor slot is already held by another active booking.
    /// </summary>
    public class BookingSlotUnavailableException : InvalidOperationException
    {
        public const string DefaultMessage =
            "This time slot has already been booked. Please select another available time.";

        public BookingSlotUnavailableException() : base(DefaultMessage) { }
    }

    /// <summary>
    /// Mentor sessions are six fixed 45 minute slots per day, starting 10:00 AM Pakistan Standard
    /// Time (PKT, UTC+5, no DST). Schedule (PKT → UTC):
    /// 10:00–10:45 (05:00 UTC), 10:45–11:30 (05:45), 11:30–12:15 (06:30),
    /// 12:15–13:00 (07:15), 13:00–13:45 (08:00), 13:45–14:30 (08:45).
    /// <c>ScheduledAt</c> is always persisted as UTC.
    /// </summary>
    public class BookingService : IBookingService
    {
        private const int SlotMinutes = 45;
        private const int MaxSlotsPerDay = 6;
        private const int AvailabilityDays = 14;

        private const string StatusPending = "Pending";
        private const string StatusExpired = "Expired";

        /// <summary>Pakistan Standard Time is a fixed UTC+5 (no daylight saving).</summary>
        private static readonly TimeSpan PktOffset = TimeSpan.FromHours(5);

        /// <summary>Sessions cannot be placed on the current PKT calendar day.</summary>
        private static void EnsureBookableFromTomorrow(DateTime scheduledAtUtc)
        {
            var pktDay = (scheduledAtUtc + PktOffset).Date;
            var pktToday = (DateTime.UtcNow + PktOffset).Date;
            if (pktDay <= pktToday)
            {
                throw new InvalidOperationException(
                    "Sessions start from tomorrow. Today is not available.");
            }
        }

        private static readonly TimeSpan FirstSlotPkt = new(10, 0, 0);

        /// <summary>Slot start times as PKT time-of-day: 10:00, 10:45, 11:30, 12:15, 13:00, 13:45.</summary>
        private static readonly TimeSpan[] SlotStartsPkt = Enumerable.Range(0, MaxSlotsPerDay).Select(i => FirstSlotPkt + TimeSpan.FromMinutes(i * SlotMinutes)).ToArray();

        /// <summary>Same slots as UTC time-of-day: 05:00, 05:45, 06:30, 07:15, 08:00, 08:45.</summary>
        private static readonly TimeSpan[] SlotStartsUtc = SlotStartsPkt.Select(s => s - PktOffset).ToArray();

        /// <summary>Statuses that release the slot (also excluded by the filtered unique index).</summary>
        private static readonly string[] ReleasedStatuses = { "Cancelled", "Rejected", StatusExpired };

        /// <summary>Fallback session price (PKR) when the mentor has no offering / hourly rate. Set <c>Bookings:DefaultSessionPrice</c>.</summary>
        private const decimal FallbackSessionPrice = 1500m;

        private readonly AppDbContext _context;
        private readonly IVerificationStatusService _verificationStatus;
        private readonly IStockReservationService _reservations;
        private readonly IInvoicePdfService _invoicePdf;
        private readonly IOrderNumberService _orderNumbers;
        private readonly IWebHostEnvironment _env;
        private readonly IConfiguration _configuration;
        private readonly ILogger<BookingService> _logger;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailService _emailService;
        private readonly INotificationService _notificationService;

        public BookingService(
            AppDbContext context,
            IVerificationStatusService verificationStatus,
            IStockReservationService reservations,
            IInvoicePdfService invoicePdf,
            IOrderNumberService orderNumbers,
            IWebHostEnvironment env,
            IConfiguration configuration,
            ILogger<BookingService> logger,
            UserManager<ApplicationUser> userManager,
            IEmailService emailService,
            INotificationService notificationService)
        {
            _context = context;
            _verificationStatus = verificationStatus;
            _reservations = reservations;
            _invoicePdf = invoicePdf;
            _orderNumbers = orderNumbers;
            _env = env;
            _configuration = configuration;
            _logger = logger;
            _userManager = userManager;
            _emailService = emailService;
            _notificationService = notificationService;
        }

        private static int _meetingUrlColumnEnsured;

        private async Task EnsureMeetingUrlColumnAsync()
        {
            if (Interlocked.Exchange(ref _meetingUrlColumnEnsured, 1) == 1)
            {
                return;
            }

            try
            {
                await _context.Database.ExecuteSqlRawAsync(@"
IF COL_LENGTH(N'dbo.PLATFORM_MENTOR_BOOKINGS', N'MeetingUrl') IS NULL
BEGIN
    ALTER TABLE dbo.PLATFORM_MENTOR_BOOKINGS ADD MeetingUrl nvarchar(500) NULL;
END");
            }
            catch
            {
                Interlocked.Exchange(ref _meetingUrlColumnEnsured, 0);
            }
        }

        public async Task<List<object>> GetMyBookingsAsync(string userId, string role)
        {
            await EnsureMeetingUrlColumnAsync();

            var isMentor = RoleNormalizer.Normalize(role) == AppRoles.Mentor;

            var bookings = await _context.MentorBookings
                .AsNoTracking()
                .Where(b => isMentor ? b.MentorUserId == userId : b.EntrepreneurUserId == userId)
                .OrderByDescending(b => b.ScheduledAt)
                .Take(200)
                .ToListAsync();

            if (bookings.Count == 0)
            {
                return new List<object>();
            }

            var counterpartIds = bookings
                .Select(b => isMentor ? b.EntrepreneurUserId : b.MentorUserId)
                .Distinct()
                .ToList();

            var counterparts = await _context.Users
                .AsNoTracking()
                .Where(u => counterpartIds.Contains(u.Id))
                .Select(u => new { u.Id, u.UserName, u.FirstName, u.LastName })
                .ToListAsync();

            var lookup = counterparts.ToDictionary(u => u.Id);

            var bookingIds = bookings.Select(b => (int?)b.Id).ToList();
            var orderRows = await _context.PlatformOrders
                .AsNoTracking()
                .Where(o => bookingIds.Contains(o.MentorBookingId))
                .Select(o => new
                {
                    o.OrderId,
                    o.OrderNumber,
                    o.MentorBookingId,
                    o.PaymentStatus,
                    o.Status,
                    o.TotalAmount
                })
                .ToListAsync();
            var ordersByBooking = orderRows
                .GroupBy(o => o.MentorBookingId!.Value)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(o => o.OrderId).First());

            return bookings.Select(b =>
            {
                var counterpartId = isMentor ? b.EntrepreneurUserId : b.MentorUserId;
                lookup.TryGetValue(counterpartId, out var counterpart);
                ordersByBooking.TryGetValue(b.Id, out var payOrder);

                return (object)new
                {
                    orderId = payOrder?.OrderId,
                    orderNumber = payOrder?.OrderNumber,
                    paymentStatus = payOrder?.PaymentStatus,
                    amount = payOrder?.TotalAmount,
                    id = b.Id,
                    mentorUserId = b.MentorUserId,
                    entrepreneurUserId = b.EntrepreneurUserId,
                    scheduledAt = AsUtc(b.ScheduledAt),
                    endsAt = AsUtc(b.ScheduledAt).AddMinutes(SlotMinutes),
                    durationMinutes = SlotMinutes,
                    status = b.Status,
                    notes = b.Notes,
                    meetingUrl = b.MeetingUrl,
                    createdAt = AsUtc(b.CreatedAt),
                    reservationExpiresAt = b.ReservationExpiresAt.HasValue
                        ? AsUtc(b.ReservationExpiresAt.Value)
                        : (DateTime?)null,
                    counterpartUserId = counterpartId,
                    counterpartUserName = counterpart?.UserName,
                    counterpartName = counterpart == null
                        ? null
                        : string.Join(' ', new[] { counterpart.FirstName, counterpart.LastName }
                            .Where(part => !string.IsNullOrWhiteSpace(part)))
                };
            }).ToList();
        }

        public async Task<BookingCheckoutDto> CreateBookingAsync(string userId, CreateBookingRequest request)
        {
            await EnsureMeetingUrlColumnAsync();
            var mentorUserId = request.ResolvedMentorUserId;
            if (mentorUserId.Length == 0)
            {
                throw new InvalidOperationException("MentorUserId or mentorId is required.");
            }

            if (string.Equals(mentorUserId, userId, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("You cannot book a session with yourself.");
            }

            var mentorRole = await _context.SetupPlatformMaster
                .AsNoTracking()
                .Where(p => p.UserId == mentorUserId)
                .Select(p => p.RoleName)
                .FirstOrDefaultAsync();

            if (mentorRole == null || RoleNormalizer.Normalize(mentorRole) != AppRoles.Mentor)
            {
                throw new InvalidOperationException("The selected user is not an available mentor.");
            }

            // Backend-enforced: bookings require an effectively verified mentor.
            await _verificationStatus.EnsureVerifiedForTransactionAsync(mentorUserId);

            var scheduledAt = ResolveScheduledAt(request);

            if (scheduledAt <= DateTime.UtcNow)
            {
                throw new InvalidOperationException("Please choose a slot in the future.");
            }

            EnsureBookableFromTomorrow(scheduledAt);

            var allowedStarts = await GetAllowedPktStartsForDayAsync(mentorUserId, (scheduledAt + PktOffset).Date);
            var scheduledPktTime = (scheduledAt + PktOffset).TimeOfDay;
            if (!allowedStarts.Any(t => t == scheduledPktTime))
            {
                throw new InvalidOperationException(
                    "Please choose one of the mentor’s available time slots for that day.");
            }

            // Day boundaries are PKT calendar days, expressed in UTC.
            var pktDate = (scheduledAt + PktOffset).Date;
            var dayStartUtc = DateTime.SpecifyKind(pktDate - PktOffset, DateTimeKind.Utc);
            var dayEndUtc = dayStartUtc.AddDays(1);

            if (string.IsNullOrWhiteSpace(request.PackageId))
            {
                var hasPackages = await _context.ServiceOfferings.AsNoTracking()
                    .AnyAsync(o => o.UserId == mentorUserId && (o.IsActive || o.BasePrice > 0));
                if (hasPackages)
                    throw new InvalidOperationException("Please select one of the mentor’s service packages.");
            }

            var pricing = await ResolveSessionPricingAsync(mentorUserId, request.PackageId);
            var requiresPayment = pricing.Price > 0;

            var createdAt = DateTime.UtcNow;
            var noteParts = new List<string>();
            if (!string.IsNullOrWhiteSpace(request.Notes))
                noteParts.Add(request.Notes.Trim());
            if (!string.IsNullOrWhiteSpace(pricing.Title))
                noteParts.Add($"Package: {pricing.Title}");
            noteParts.Add(requiresPayment
                ? $"Price: PKR {pricing.Price:0.##} + PKR {MarketplaceTax.PlatformFeeAmount:0.##} platform fee"
                : $"Price: PKR {pricing.Price:0.##}");

            var booking = new MentorBooking
            {
                EntrepreneurUserId = userId,
                MentorUserId = mentorUserId,
                ScheduledAt = scheduledAt,
                // Paid sessions hold the slot as Pending until the IBFT payment is approved; free ones are booked outright.
                Status = requiresPayment ? MentorBookingStatuses.Pending : MentorBookingStatuses.Confirmed,
                ReservationExpiresAt = requiresPayment ? createdAt.Add(_reservations.ReservationWindow) : null,
                Notes = noteParts.Count > 0 ? string.Join("\n", noteParts) : null,
                CreatedAt = createdAt
            };

            PlatformOrder? order = null;

            // Check + insert run inside one transaction guarded by a per-mentor application lock.
            // The filtered unique index (Scripts/15) is the last line of defence against races.
            var relational = _context.Database.IsRelational();
            await using var tx = relational ? await _context.Database.BeginTransactionAsync(): null;

            try
            {
                if (relational)
                {
                    await AcquireMentorLockAsync(mentorUserId);
                }

                var now = DateTime.UtcNow;
                await ReleaseExpiredReservationsInternalAsync(mentorUserId, now);

                var sameDay = await ActiveBookings(now)
                    .AsNoTracking()
                    .Where(b => b.MentorUserId == mentorUserId
                                && b.ScheduledAt >= dayStartUtc
                                && b.ScheduledAt < dayEndUtc)
                    .Select(b => b.ScheduledAt)
                    .ToListAsync();

                if (sameDay.Any(s => s == scheduledAt))
                {
                    throw new BookingSlotUnavailableException();
                }

                if (sameDay.Count >= MaxSlotsPerDay)
                {
                    throw new InvalidOperationException(
                        "This mentor is fully booked on that day. Please pick another date.");
                }

                _context.MentorBookings.Add(booking);
                await _context.SaveChangesAsync();

                // Same transaction: slot hold + payment order are created together or not at all.
                if (requiresPayment)
                {
                    order = await BuildPaymentOrderAsync(booking, pricing, userId, request.PaymentMethod);
                    _context.PlatformOrders.Add(order);
                    await _context.SaveChangesAsync();
                }

                if (tx != null)
                {
                    await tx.CommitAsync();
                }
            }
            catch (DbUpdateException ex) when (IsUniqueViolation(ex))
            {
                _context.Entry(booking).State = EntityState.Detached;
                if (order != null)
                {
                    _context.Entry(order).State = EntityState.Detached;
                }

                throw new BookingSlotUnavailableException();
            }
            catch (SqlException ex) when (ex.Number == 51000)
            {
                throw new InvalidOperationException("The booking system is busy right now. Please try again in a moment.");
            }

            if (order != null)
            {
                try
                {
                    await _invoicePdf.GenerateAndStoreAsync(order, _env.WebRootPath);
                    await _context.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    // The booking + order are already committed; the invoice can be regenerated later.
                    _logger.LogWarning(ex, "Could not generate invoice for booking order {OrderId}.", order.OrderId);
                }
            }

            await NotifyBookingPartiesAsync(booking, requiresPayment ? "Pending payment" : "Confirmed");

            return await BuildCheckoutAsync(booking);
        }

        public async Task<BookingCheckoutDto?> GetBookingCheckoutAsync(string userId, int bookingId)
        {
            await EnsureMeetingUrlColumnAsync();
            var booking = await _context.MentorBookings.AsNoTracking().FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
            {
                return null;
            }

            if (!string.Equals(booking.EntrepreneurUserId, userId, StringComparison.Ordinal))
            {
                throw new UnauthorizedAccessException("You do not have access to this booking.");
            }

            return await BuildCheckoutAsync(booking);
        }

        public async Task<BookingCheckoutDto> CancelBookingAsync(string userId, int bookingId, CancelBookingRequest? request)
        {
            await EnsureMeetingUrlColumnAsync();
            var booking = await _context.MentorBookings.FirstOrDefaultAsync(b => b.Id == bookingId)
                ?? throw new KeyNotFoundException("Booking not found.");

            var isEntrepreneur = string.Equals(booking.EntrepreneurUserId, userId, StringComparison.Ordinal);
            var isMentor = string.Equals(booking.MentorUserId, userId, StringComparison.Ordinal);
            if (!isEntrepreneur && !isMentor)
            {
                throw new UnauthorizedAccessException("You cannot cancel this booking.");
            }

            if (MentorBookingStatuses.ReleasesSlot(booking.Status))
            {
                throw new InvalidOperationException($"This session is already {booking.Status.ToLowerInvariant()}.");
            }

            if (string.Equals(booking.Status, MentorBookingStatuses.Completed, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Completed sessions cannot be cancelled.");
            }

            var isPending = string.Equals(booking.Status, MentorBookingStatuses.Pending, StringComparison.OrdinalIgnoreCase);
            var isConfirmed = string.Equals(booking.Status, MentorBookingStatuses.Confirmed, StringComparison.OrdinalIgnoreCase);
            if (!isPending && !isConfirmed)
            {
                throw new InvalidOperationException("Only pending or confirmed sessions can be cancelled.");
            }

            if (isConfirmed && AsUtc(booking.ScheduledAt) <= DateTime.UtcNow)
            {
                throw new InvalidOperationException("This session has already started and can no longer be cancelled.");
            }

            var reason = string.IsNullOrWhiteSpace(request?.Reason)
                ? (isMentor ? "Cancelled by mentor." : "Cancelled by entrepreneur.")
                : request!.Reason!.Trim();

            var relational = _context.Database.IsRelational();
            await using var tx = relational ? await _context.Database.BeginTransactionAsync() : null;

            var order = await _context.PlatformOrders
                .Include(o => o.AuditLogs)
                .Include(o => o.LineItems)
                .Where(o => o.MentorBookingId == booking.Id)
                .OrderByDescending(o => o.OrderId)
                .FirstOrDefaultAsync();

            PlatformOrder? cancelledOrder = null;

            if (order != null
                && order.IsCancelled != true
                && !string.Equals(order.Status, OrderStatuses.Cancelled, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(order.Status, OrderStatuses.Expired, StringComparison.OrdinalIgnoreCase))
            {
                order.IsCancelled = true;
                order.Status = OrderStatuses.Cancelled;
                order.CancellationReason = reason;
                order.CancelledAt = DateTime.UtcNow;
                order.CancelledByUserId = userId;
                order.UpdatedDate = DateTime.UtcNow;

                if (string.Equals(order.ReservationState, OrderReservationStates.Committed, StringComparison.Ordinal))
                {
                    await _reservations.RestoreCommittedAsync(
                        order,
                        userId,
                        "BookingCancel",
                        $"Restored reservation for cancelled mentoring order {order.OrderNumber}");
                }
                else
                {
                    await _reservations.ReleaseAsync(
                        order,
                        userId,
                        "BookingCancel",
                        $"Released reservation for cancelled mentoring order {order.OrderNumber}");
                }

                order.AuditLogs.Add(new OrderAuditLog
                {
                    Action = "Cancelled",
                    Details = reason,
                    ActorUserId = userId,
                    CreatedAt = DateTime.UtcNow
                });

                MentorBookingOrderSync.Release(booking, order, MentorBookingStatuses.Cancelled);
                cancelledOrder = order;
            }
            else
            {
                booking.Status = MentorBookingStatuses.Cancelled;
                booking.ReservationExpiresAt = null;
            }

            await _context.SaveChangesAsync();
            if (tx != null)
            {
                await tx.CommitAsync();
            }

            await NotifyBookingPartiesAsync(booking, "Cancelled");
            if (cancelledOrder != null)
            {
                await NotifyLinkedOrderCancelledAsync(cancelledOrder);
            }

            return await BuildCheckoutAsync(booking);
        }

        // -------------------------------------------------------------------------------------------
        // Pricing + payment order
        // -------------------------------------------------------------------------------------------

        private sealed record SessionPricing(decimal Price, string Title, string? Description, int? OfferingId, string Source);

        /// <summary>
        /// Order amount must match the package the buyer selected.
        /// Fallback only when no packageId is sent (legacy clients): cheapest priced offering → hourly → config default.
        /// </summary>
        private async Task<SessionPricing> ResolveSessionPricingAsync(string mentorUserId, string? packageIdRaw)
        {
            var mentorName = await _context.SetupMentorMaster.AsNoTracking()
                .Where(m => m.UserId == mentorUserId)
                .Select(m => m.DisplayName)
                .FirstOrDefaultAsync();

            if (!string.IsNullOrWhiteSpace(packageIdRaw)
                && int.TryParse(packageIdRaw.Trim(), out var packageId)
                && packageId > 0)
            {
                var selected = await _context.ServiceOfferings.AsNoTracking()
                    .Include(o => o.PricingTiers)
                    .FirstOrDefaultAsync(o =>
                        o.Id == packageId
                        && o.UserId == mentorUserId
                        && (o.IsActive || o.BasePrice > 0));

                if (selected == null)
                    throw new InvalidOperationException("The selected package is not available. Ask the mentor to publish pricing.");

                var tierPrice = selected.PricingTiers
                    .Where(t => t.Price > 0)
                    .OrderBy(t => t.Price)
                    .Select(t => t.Price)
                    .FirstOrDefault();
                var price = selected.BasePrice > 0 ? selected.BasePrice : tierPrice;
                if (price <= 0)
                    throw new InvalidOperationException("The selected package has no valid price.");

                var packageTitle = string.IsNullOrWhiteSpace(selected.Title)
                    ? "Mentorship package"
                    : selected.Title.Trim();

                return new SessionPricing(
                    decimal.Round(price, 2),
                    Truncate(packageTitle, 200),
                    Truncate(selected.Description, 4000),
                    selected.Id,
                    "SelectedPackage");
            }

            // Legacy fallback — never preferred when the UI sends packageId.
            var offerings = await _context.ServiceOfferings.AsNoTracking()
                .Include(o => o.PricingTiers)
                .Where(o => o.UserId == mentorUserId && (o.IsActive || o.BasePrice > 0))
                .ToListAsync();

            var best = offerings
                .Select(o =>
                {
                    var tierPrices = o.PricingTiers.Where(t => t.Price > 0).Select(t => t.Price).ToList();
                    var price = o.BasePrice > 0
                        ? o.BasePrice
                        : (tierPrices.Count > 0 ? tierPrices.Min() : 0m);
                    return new { Offering = o, Price = price };
                })
                .Where(x => x.Price > 0)
                .OrderBy(x => x.Price)
                .FirstOrDefault();

            if (best != null)
            {
                return new SessionPricing(
                    decimal.Round(best.Price, 2),
                    Truncate(best.Offering.Title, 200),
                    Truncate(best.Offering.Description, 4000),
                    best.Offering.Id,
                    "ServiceOffering");
            }

            var title = string.IsNullOrWhiteSpace(mentorName)
                ? "1-on-1 mentoring session"
                : $"1-on-1 mentoring session with {mentorName}";

            var hourly = await _context.SetupMentorMaster.AsNoTracking()
                .Where(m => m.UserId == mentorUserId)
                .Select(m => m.HourlyRate)
                .FirstOrDefaultAsync();
            if (hourly > 0)
            {
                return new SessionPricing(
                    decimal.Round(hourly * SlotMinutes / 60m, 2), Truncate(title, 200), null, null, "HourlyRate");
            }

            var configured = FallbackSessionPrice;
            if (decimal.TryParse(
                    _configuration["Bookings:DefaultSessionPrice"],
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out var fromConfig)
                && fromConfig >= 0)
            {
                configured = fromConfig;
            }

            return new SessionPricing(decimal.Round(configured, 2), Truncate(title, 200), null, null, "Default");
        }

        private async Task<PlatformOrder> BuildPaymentOrderAsync(
            MentorBooking booking,
            SessionPricing pricing,
            string buyerUserId,
            string? paymentMethodRaw = null)
        {
            var now = DateTime.UtcNow;
            var pkt = AsUtc(booking.ScheduledAt) + PktOffset;
            var slotText = $"{pkt:yyyy-MM-dd HH:mm}–{pkt.AddMinutes(SlotMinutes):HH:mm} PKT";
            var orderNumber = await _orderNumbers.AllocateAsync();

            // Sessions: IBFT or Card only — COD permanently disallowed.
            if (!string.IsNullOrWhiteSpace(paymentMethodRaw)
                && PaymentMethods.IsCashOnDelivery(paymentMethodRaw))
            {
                throw new InvalidOperationException(
                    "Cash on Delivery is not available for mentor sessions. Choose Bank Transfer (IBFT) or Card.");
            }

            var paymentMethod = PaymentMethods.NormalizeForSession(paymentMethodRaw);
            var paymentStatus = "Pending";
            var packagePrice = MarketplaceTax.RoundMoney(pricing.Price);
            var platformFee = MarketplaceTax.PlatformFeeAmount;
            var payable = MarketplaceTax.RoundMoney(packagePrice + platformFee);

            var order = new PlatformOrder
            {
                OrderNumber = orderNumber,
                BuyerUserId = buyerUserId,
                ProviderUserId = booking.MentorUserId,
                ProviderRole = AppRoles.Mentor,
                ListingId = pricing.OfferingId ?? 0,
                ListingTitle = pricing.Title,
                ListingDescription = Truncate(
                    string.IsNullOrWhiteSpace(pricing.Description)
                        ? $"Mentorship package — session slot: {slotText}"
                        : $"{pricing.Description}\n\nSession slot: {slotText}",
                    4000),
                PriceSnapshot = packagePrice,
                PriceUnit = "package",
                Quantity = 1,
                SubtotalAmount = packagePrice,
                PlatformFeeAmount = platformFee,
                TotalAmount = payable,
                // Awaiting payment (IBFT proof / Stripe) unless COD — no Draft step.
                Status = OrderStatuses.Pending,
                PaymentMethod = paymentMethod,
                PaymentStatus = paymentStatus,
                FulfillmentStatus = "Pending",
                OrderType = OrderTypes.Mentoring,
                MentorBookingId = booking.Id,
                Notes = booking.Notes,
                IsCancelled = false,
                CreatedDate = now,
                UpdatedDate = now,
                // Slot hold doubles as the order's reservation window (ReservationExpiryWorker expires both).
                ReservationState = OrderReservationStates.Reserved,
                ReservationExpiresAt = booking.ReservationExpiresAt,
                PaymentVerificationDeadline = PaymentMethods.RequiresProof(paymentMethod)
                    ? now.AddHours(24)
                    : null
            };

            order.LineItems.Add(new OrderLineItem
            {
                ProductId = null,
                ProductName = Truncate($"{pricing.Title} — {slotText}", 200),
                UnitPrice = packagePrice,
                UnitOfMeasure = "session",
                Quantity = 1,
                LineTotal = packagePrice,
                ListingId = pricing.OfferingId
            });

            order.AuditLogs.Add(new OrderAuditLog
            {
                Action = "Created",
                Details = $"Mentor booking {booking.Id} ({slotText}) reserved; package {packagePrice:0.00} + platform fee {platformFee:0.00} = payable {payable:0.00}.",
                ActorUserId = buyerUserId,
                CreatedAt = now
            });

            return order;
        }

        private async Task<BookingCheckoutDto> BuildCheckoutAsync(MentorBooking booking)
        {
            var order = await _context.PlatformOrders.AsNoTracking()
                .Include(o => o.PaymentProofs)
                .Where(o => o.MentorBookingId == booking.Id)
                .OrderByDescending(o => o.OrderId)
                .FirstOrDefaultAsync();

            var mentorName = await _context.SetupMentorMaster.AsNoTracking()
                .Where(m => m.UserId == booking.MentorUserId)
                .Select(m => m.DisplayName)
                .FirstOrDefaultAsync();
            if (string.IsNullOrWhiteSpace(mentorName))
            {
                mentorName = await _context.Users.AsNoTracking()
                    .Where(u => u.Id == booking.MentorUserId)
                    .Select(u => u.UserName)
                    .FirstOrDefaultAsync();
            }

            var startUtc = AsUtc(booking.ScheduledAt);
            var dto = new BookingCheckoutDto
            {
                BookingId = booking.Id,
                BookingStatus = booking.Status,
                MentorUserId = booking.MentorUserId,
                MentorName = mentorName,
                ScheduledAt = startUtc,
                EndsAt = startUtc.AddMinutes(SlotMinutes),
                DurationMinutes = SlotMinutes,
                Title = order?.ListingTitle ?? (string.IsNullOrWhiteSpace(mentorName)
                    ? "1-on-1 mentoring session"
                    : $"1-on-1 mentoring session with {mentorName}"),
                ReservationExpiresAt = booking.ReservationExpiresAt.HasValue
                    ? AsUtc(booking.ReservationExpiresAt.Value)
                    : null,
                RequiresPayment = order != null
            };

            if (order == null)
            {
                return dto;
            }

            dto.OrderId = order.OrderId;
            dto.OrderNumber = order.OrderNumber;
            dto.OrderStatus = order.Status;
            dto.PaymentStatus = order.PaymentStatus;
            dto.PaymentMethod = order.PaymentMethod;
            dto.Amount = order.TotalAmount;
            dto.PaymentProofs = order.PaymentProofs
                .OrderByDescending(p => p.UploadedDate)
                .Select(p => (object)new
                {
                    p.PaymentProofId,
                    p.FileUrl,
                    p.Status,
                    p.UploadedDate,
                    p.OriginalFileName,
                    p.TransactionReference,
                    p.AdminComment
                }).ToList();

            var bank = await _context.ProviderPaymentDetails.AsNoTracking()
                .Where(p => p.UserId == booking.MentorUserId)
                .OrderByDescending(p => p.UpdatedAt)
                .FirstOrDefaultAsync();

            dto.PaymentInstructions = new BookingPaymentInstructionsDto
            {
                AccountTitle = bank?.AccountTitle,
                BankName = bank?.BankName,
                AccountNumber = bank?.AccountNumber,
                Iban = bank?.Iban,
                Reference = order.OrderNumber,
                Message = bank == null
                    ? "The mentor has not added bank details yet. Contact support or the mentor via Messages, "
                      + "then upload your transfer proof here."
                    : $"Transfer PKR {order.TotalAmount:0.##} via IBFT to the account above, quoting {order.OrderNumber}, "
                      + "then upload a PNG, JPG or PDF of the receipt."
            };

            return dto;
        }

        private static string Truncate(string? value, int max) =>
            string.IsNullOrEmpty(value) ? string.Empty : (value.Length <= max ? value : value[..max]);

        public async Task<MentorAvailabilityDto> GetMentorAvailabilityAsync(string mentorUserId)
        {
            var now = DateTime.UtcNow;
            var pktToday = (now + PktOffset).Date;
            // Present PKT day is never offered. The window starts tomorrow.
            var firstBookableDay = pktToday.AddDays(1);
            var rangeStartUtc = DateTime.SpecifyKind(firstBookableDay - PktOffset, DateTimeKind.Utc);
            var rangeEndUtc = rangeStartUtc.AddDays(AvailabilityDays);

            var templates = await _context.MentorWeeklyTemplates.AsNoTracking()
                .Where(t => t.MentorId == mentorUserId && t.IsActive)
                .ToListAsync();
            var usingCustom = templates.Count > 0;

            var booked = await ActiveBookings(now)
                .AsNoTracking()
                .Where(b => b.MentorUserId == mentorUserId
                            && b.ScheduledAt >= rangeStartUtc
                            && b.ScheduledAt < rangeEndUtc)
                .Select(b => b.ScheduledAt)
                .ToListAsync();

            var takenSlots = booked.ToHashSet();
            var perDayCount = booked
                .GroupBy(b => (b + PktOffset).Date)
                .ToDictionary(g => g.Key, g => g.Count());

            var slots = new List<AvailabilitySlotDto>();

            for (var offset = 0; offset < AvailabilityDays; offset++)
            {
                var pktDay = firstBookableDay.AddDays(offset);
                var dayIsFull = perDayCount.TryGetValue(pktDay, out var count) && count >= MaxSlotsPerDay;
                var dayStarts = usingCustom
                    ? templates
                        .Where(t => t.Weekday == (byte)pktDay.DayOfWeek)
                        .Select(t => t.SlotTimeValue)
                        .Distinct()
                        .OrderBy(t => t)
                        .ToArray()
                    : SlotStartsPkt;

                foreach (var slotStartPkt in dayStarts)
                {
                    var startUtc = DateTime.SpecifyKind(pktDay + slotStartPkt - PktOffset, DateTimeKind.Utc);
                    var endUtc = startUtc.AddMinutes(SlotMinutes);
                    var pktStart = (startUtc + PktOffset).ToString("HH:mm", CultureInfo.InvariantCulture);
                    var pktEnd = (endUtc + PktOffset).ToString("HH:mm", CultureInfo.InvariantCulture);
                    var pktDate = pktDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

                    slots.Add(new AvailabilitySlotDto
                    {
                        StartUtc = startUtc,
                        EndUtc = endUtc,
                        Label = $"{pktDate} {pktStart}–{pktEnd} PKT",
                        PktDate = pktDate,
                        PktStart = pktStart,
                        PktEnd = pktEnd,
                        IsAvailable = startUtc > now && !dayIsFull && !takenSlots.Contains(startUtc)
                    });
                }
            }

            return new MentorAvailabilityDto
            {
                MentorUserId = mentorUserId,
                SlotMinutes = SlotMinutes,
                MaxSlotsPerDay = MaxSlotsPerDay,
                TimeZone = "PKT",
                UtcOffsetHours = (int)PktOffset.TotalHours,
                Slots = slots,
                UsingCustomTemplates = usingCustom
            };
        }

        public async Task<MentorWeeklyAvailabilityDto> GetMyWeeklyAvailabilityAsync(string mentorUserId)
        {
            var templates = await _context.MentorWeeklyTemplates.AsNoTracking()
                .Where(t => t.MentorId == mentorUserId && t.IsActive)
                .ToListAsync();

            var defaultTimes = SlotStartsPkt
                .Select(t => t.ToString(@"hh\:mm", CultureInfo.InvariantCulture))
                .ToList();

            var days = Enumerable.Range(0, 7).Select(weekday =>
            {
                var times = templates
                    .Where(t => t.Weekday == weekday)
                    .Select(t => t.SlotTime)
                    .Distinct()
                    .OrderBy(t => t)
                    .ToList();
                return new MentorWeeklyDayDto
                {
                    Weekday = weekday,
                    WeekdayName = ((DayOfWeek)weekday).ToString(),
                    Enabled = times.Count > 0,
                    Times = times
                };
            }).ToList();

            var availability = await GetMentorAvailabilityAsync(mentorUserId);
            return new MentorWeeklyAvailabilityDto
            {
                MentorUserId = mentorUserId,
                DefaultSlotTimes = defaultTimes,
                Days = days,
                UpcomingOpenSlots = availability.Slots.Where(s => s.IsAvailable).Take(20).ToList()
            };
        }

        public async Task<MentorWeeklyAvailabilityDto> SaveMyWeeklyAvailabilityAsync(
            string mentorUserId,
            SaveMentorWeeklyAvailabilityRequest request)
        {
            request ??= new SaveMentorWeeklyAvailabilityRequest();
            var existing = await _context.MentorWeeklyTemplates
                .Where(t => t.MentorId == mentorUserId)
                .ToListAsync();
            _context.MentorWeeklyTemplates.RemoveRange(existing);

            foreach (var day in request.Days ?? new List<MentorWeeklyDayDto>())
            {
                if (!day.Enabled || day.Times == null || day.Times.Count == 0)
                {
                    continue;
                }

                foreach (var time in day.Times.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (!TimeSpan.TryParse(time, CultureInfo.InvariantCulture, out var span))
                    {
                        continue;
                    }

                    _context.MentorWeeklyTemplates.Add(new MentorWeeklyTemplate
                    {
                        MentorId = mentorUserId,
                        Weekday = (byte)Math.Clamp(day.Weekday, 0, 6),
                        SlotTime = span.ToString(@"hh\:mm", CultureInfo.InvariantCulture),
                        SlotTimeValue = span,
                        IsActive = true
                    });
                }
            }

            await _context.SaveChangesAsync();
            return await GetMyWeeklyAvailabilityAsync(mentorUserId);
        }

        private async Task<TimeSpan[]> GetAllowedPktStartsForDayAsync(string mentorUserId, DateTime pktDate)
        {
            var templates = await _context.MentorWeeklyTemplates.AsNoTracking()
                .Where(t => t.MentorId == mentorUserId && t.IsActive && t.Weekday == (byte)pktDate.DayOfWeek)
                .Select(t => t.SlotTimeValue)
                .Distinct()
                .ToListAsync();

            if (templates.Count > 0)
            {
                return templates.OrderBy(t => t).ToArray();
            }

            var anyCustom = await _context.MentorWeeklyTemplates.AsNoTracking()
                .AnyAsync(t => t.MentorId == mentorUserId && t.IsActive);
            if (anyCustom)
            {
                return Array.Empty<TimeSpan>();
            }

            return SlotStartsPkt;
        }

        public Task<int> ReleaseExpiredReservationsAsync(string? mentorUserId = null) => ReleaseExpiredReservationsInternalAsync(mentorUserId, DateTime.UtcNow);

        /// <summary>
        /// Bookings that currently hold a slot: not Cancelled/Rejected/Expired, and — for Pending
        /// bookings with a payment hold — the hold has not lapsed.
        /// </summary>
        private IQueryable<MentorBooking> ActiveBookings(DateTime now) =>
            _context.MentorBookings.Where(b =>
                !ReleasedStatuses.Contains(b.Status)
                && (b.Status != StatusPending
                    || b.ReservationExpiresAt == null
                    || b.ReservationExpiresAt > now));

        /// <summary>
        /// Flips lapsed Pending holds to Expired so the slot is released (and the unique index no
        /// longer blocks a new booking). Scoped to one mentor when <paramref name="mentorUserId"/> is set.
        /// </summary>
        private async Task<int> ReleaseExpiredReservationsInternalAsync(string? mentorUserId, DateTime now)
        {
            // A booking whose payment proof awaits the mentor/admin decision keeps its slot, even if a
            // deadline was left behind.
            var query = _context.MentorBookings.Where(b =>
                b.Status == StatusPending
                && b.ReservationExpiresAt != null
                && b.ReservationExpiresAt <= now
                && !_context.PlatformOrders.Any(o =>
                    o.MentorBookingId == b.Id
                    && (o.PaymentStatus == "PendingVerification" || o.PaymentStatus == "Paid")));

            if (!string.IsNullOrEmpty(mentorUserId))
            {
                query = query.Where(b => b.MentorUserId == mentorUserId);
            }

            var expired = await query.ToListAsync();
            if (expired.Count == 0)
            {
                return 0;
            }

            foreach (var b in expired)
            {
                b.Status = StatusExpired;
            }

            // Expire the unpaid payment orders of the released bookings so the buyer cannot upload proof for a lost slot.
            var expiredIds = expired.Select(b => (int?)b.Id).ToList();
            var orders = await _context.PlatformOrders
                .Include(o => o.AuditLogs)
                .Where(o => expiredIds.Contains(o.MentorBookingId)
                            && (o.IsCancelled == null || o.IsCancelled == false)
                            && o.PaymentStatus != "PendingVerification"
                            && o.PaymentStatus != "Paid"
                            && o.Status != OrderStatuses.Expired
                            && o.Status != OrderStatuses.Cancelled)
                .ToListAsync();

            foreach (var order in orders)
            {
                order.Status = OrderStatuses.Expired;
                order.PaymentStatus = "Expired";
                order.ReservationState = OrderReservationStates.Released;
                order.ReservationExpiresAt = null;
                order.UpdatedDate = now;
                order.AuditLogs.Add(new OrderAuditLog
                {
                    Action = "ReservationExpired",
                    Details = "Mentor session slot hold expired without a payment proof.",
                    ActorUserId = "system",
                    CreatedAt = now
                });
            }

            await _context.SaveChangesAsync();
            return expired.Count;
        }

        /// <summary>Serialises booking creation per mentor for the lifetime of the current transaction.</summary>
        private async Task AcquireMentorLockAsync(string mentorUserId)
        {
            var resource = "mentor-booking:" + mentorUserId;
            if (resource.Length > 255)
            {
                resource = resource[..255];
            }

            await _context.Database.ExecuteSqlRawAsync(
                @"DECLARE @r int;
                  EXEC @r = sp_getapplock @Resource = {0}, @LockMode = N'Exclusive',
                       @LockOwner = N'Transaction', @LockTimeout = 10000;
                  IF @r < 0 THROW 51000, 'Could not acquire mentor booking lock.', 1;",
                resource);
        }

        private static bool IsUniqueViolation(DbUpdateException ex) => ex.InnerException is SqlException sql && (sql.Number == 2601 || sql.Number == 2627);

        private static DateTime AsUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);

        /// <summary>
        /// Resolves the requested slot start as UTC. <c>ScheduledAt</c> is an absolute instant
        /// (unspecified kind is treated as UTC); legacy <c>Date</c> + <c>Time</c> values are
        /// interpreted as PKT wall-clock time and converted to UTC.
        /// </summary>
        private static DateTime ResolveScheduledAt(CreateBookingRequest request)
        {
            if (request.ScheduledAt != default)
            {
                return request.ScheduledAt.Kind switch
                {
                    DateTimeKind.Utc => request.ScheduledAt,
                    DateTimeKind.Local => request.ScheduledAt.ToUniversalTime(),
                    _ => DateTime.SpecifyKind(request.ScheduledAt, DateTimeKind.Utc)
                };
            }

            if (request.Date.HasValue)
            {
                var date = request.Date.Value.Date;
                var pktTime = SlotStartsPkt[0];

                if (!string.IsNullOrWhiteSpace(request.Time))
                {
                    var raw = request.Time.Trim();
                    if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.NoCurrentDateDefault, out var parsed))
                    {
                        pktTime = parsed.TimeOfDay;
                    }
                    else if (TimeSpan.TryParse(raw, CultureInfo.InvariantCulture, out var span))
                    {
                        pktTime = span;
                    }
                }

                return DateTime.SpecifyKind(date + pktTime - PktOffset, DateTimeKind.Utc);
            }

            throw new InvalidOperationException("A scheduled date and time is required.");
        }

        public async Task<object> SetMeetingLinkAsync(
            string mentorUserId,
            int bookingId,
            SetBookingMeetingLinkRequest request)
        {
            await EnsureMeetingUrlColumnAsync();

            var booking = await _context.MentorBookings.FirstOrDefaultAsync(b => b.Id == bookingId)
                ?? throw new KeyNotFoundException("Booking not found.");

            if (!string.Equals(booking.MentorUserId, mentorUserId, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("Only the mentor on this session can share a meeting link.");
            }

            if (ReleasedStatuses.Any(s => string.Equals(s, booking.Status, StringComparison.OrdinalIgnoreCase))
                || string.Equals(booking.Status, MentorBookingStatuses.Completed, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("This session can no longer accept a meeting link.");
            }

            if (!string.Equals(booking.Status, MentorBookingStatuses.Confirmed, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(booking.Status, MentorBookingStatuses.Pending, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(booking.Status, StatusPending, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Only upcoming confirmed or pending sessions can get a meeting link.");
            }

            if (AsUtc(booking.ScheduledAt) <= DateTime.UtcNow)
            {
                throw new InvalidOperationException("Past sessions cannot get a meeting link.");
            }

            var raw = request?.MeetingUrl?.Trim() ?? string.Empty;
            if (raw.Length == 0)
            {
                booking.MeetingUrl = null;
            }
            else
            {
                if (raw.Length > 500)
                {
                    throw new InvalidOperationException("Meeting link is too long (max 500 characters).");
                }

                if (!Uri.TryCreate(raw, UriKind.Absolute, out var uri)
                    || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
                {
                    throw new InvalidOperationException("Please enter a valid http(s) meeting link.");
                }

                booking.MeetingUrl = uri.AbsoluteUri;
            }

            await _context.SaveChangesAsync();

            return new
            {
                id = booking.Id,
                mentorUserId = booking.MentorUserId,
                entrepreneurUserId = booking.EntrepreneurUserId,
                scheduledAt = AsUtc(booking.ScheduledAt),
                endsAt = AsUtc(booking.ScheduledAt).AddMinutes(SlotMinutes),
                durationMinutes = SlotMinutes,
                status = booking.Status,
                notes = booking.Notes,
                meetingUrl = booking.MeetingUrl,
                createdAt = AsUtc(booking.CreatedAt)
            };
        }

        public async Task<object> RescheduleBookingAsync(string userId, int bookingId, RescheduleBookingRequest request)
        {
            await EnsureMeetingUrlColumnAsync();
            var booking = await _context.MentorBookings.FirstOrDefaultAsync(b => b.Id == bookingId)
                ?? throw new InvalidOperationException("Booking not found.");

            var isMentor = string.Equals(booking.MentorUserId, userId, StringComparison.OrdinalIgnoreCase);
            var isEntrepreneur = string.Equals(booking.EntrepreneurUserId, userId, StringComparison.OrdinalIgnoreCase);
            if (!isMentor && !isEntrepreneur)
            {
                throw new UnauthorizedAccessException("Only the mentor or entrepreneur on this session can reschedule it.");
            }

            if (ReleasedStatuses.Any(s => string.Equals(s, booking.Status, StringComparison.OrdinalIgnoreCase))
                || string.Equals(booking.Status, MentorBookingStatuses.Completed, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("This session can no longer be rescheduled.");
            }

            if (!string.Equals(booking.Status, MentorBookingStatuses.Confirmed, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(booking.Status, MentorBookingStatuses.Pending, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(booking.Status, StatusPending, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Only upcoming confirmed or pending sessions can be rescheduled.");
            }

            var previousScheduledAt = AsUtc(booking.ScheduledAt);
            if (previousScheduledAt <= DateTime.UtcNow)
            {
                throw new InvalidOperationException("Past sessions cannot be rescheduled.");
            }

            var scheduledAt = ResolveRescheduleScheduledAt(request);
            if (scheduledAt <= DateTime.UtcNow)
            {
                throw new InvalidOperationException("Please choose a slot in the future.");
            }

            EnsureBookableFromTomorrow(scheduledAt);

            if (scheduledAt == previousScheduledAt)
            {
                throw new InvalidOperationException("Please choose a different time than the current session.");
            }

            var mentorUserId = booking.MentorUserId;
            var allowedStarts = await GetAllowedPktStartsForDayAsync(mentorUserId, (scheduledAt + PktOffset).Date);
            var scheduledPktTime = (scheduledAt + PktOffset).TimeOfDay;
            if (!allowedStarts.Any(t => t == scheduledPktTime))
            {
                throw new InvalidOperationException(
                    "Please choose one of the mentor’s available time slots for that day.");
            }

            var pktDate = (scheduledAt + PktOffset).Date;
            var dayStartUtc = DateTime.SpecifyKind(pktDate - PktOffset, DateTimeKind.Utc);
            var dayEndUtc = dayStartUtc.AddDays(1);

            var relational = _context.Database.IsRelational();
            await using var tx = relational ? await _context.Database.BeginTransactionAsync() : null;

            try
            {
                if (relational)
                {
                    await AcquireMentorLockAsync(mentorUserId);
                }

                var now = DateTime.UtcNow;
                await ReleaseExpiredReservationsInternalAsync(mentorUserId, now);

                var sameDay = await ActiveBookings(now)
                    .AsNoTracking()
                    .Where(b => b.MentorUserId == mentorUserId
                                && b.Id != booking.Id
                                && b.ScheduledAt >= dayStartUtc
                                && b.ScheduledAt < dayEndUtc)
                    .Select(b => b.ScheduledAt)
                    .ToListAsync();

                if (sameDay.Any(s => s == scheduledAt))
                {
                    throw new BookingSlotUnavailableException();
                }

                if (sameDay.Count >= MaxSlotsPerDay)
                {
                    throw new InvalidOperationException(
                        "This mentor is fully booked on that day. Please pick another date.");
                }

                booking.ScheduledAt = scheduledAt;

                var reason = !string.IsNullOrWhiteSpace(request.Reason)
                    ? request.Reason.Trim()
                    : request.Notes?.Trim();
                if (!string.IsNullOrWhiteSpace(reason))
                {
                    var stamp = $"Rescheduled {(previousScheduledAt + PktOffset):yyyy-MM-dd HH:mm} → {(scheduledAt + PktOffset):yyyy-MM-dd HH:mm} PKT. {reason}";
                    booking.Notes = string.IsNullOrWhiteSpace(booking.Notes)
                        ? stamp
                        : $"{booking.Notes.Trim()}\n{stamp}";
                    if (booking.Notes.Length > 1000)
                    {
                        booking.Notes = booking.Notes[^1000..];
                    }
                }

                await _context.SaveChangesAsync();
                if (tx != null)
                {
                    await tx.CommitAsync();
                }
            }
            catch (DbUpdateException ex) when (IsUniqueViolation(ex))
            {
                throw new BookingSlotUnavailableException();
            }
            catch (SqlException ex) when (ex.Number == 51000)
            {
                throw new InvalidOperationException("The booking system is busy right now. Please try again in a moment.");
            }

            await NotifyBookingRescheduledAsync(booking, previousScheduledAt, reason: request.Reason ?? request.Notes);

            return new
            {
                id = booking.Id,
                mentorUserId = booking.MentorUserId,
                entrepreneurUserId = booking.EntrepreneurUserId,
                scheduledAt = AsUtc(booking.ScheduledAt),
                previousScheduledAt,
                endsAt = AsUtc(booking.ScheduledAt).AddMinutes(SlotMinutes),
                durationMinutes = SlotMinutes,
                status = booking.Status,
                notes = booking.Notes,
                meetingUrl = booking.MeetingUrl,
                createdAt = AsUtc(booking.CreatedAt)
            };
        }

        public async Task NotifyBookingConfirmedAsync(MentorBooking booking)
        {
            await NotifyBookingPartiesAsync(booking, "Confirmed");
        }

        public async Task NotifyBookingCancelledAsync(MentorBooking booking)
        {
            await NotifyBookingPartiesAsync(booking, "Cancelled");
        }

        /// <summary>
        /// When a session cancel also cancels its payment order, email buyer / provider / admins
        /// (real addresses only — placeholders are suppressed in <see cref="IEmailService"/>).
        /// </summary>
        private async Task NotifyLinkedOrderCancelledAsync(PlatformOrder order)
        {
            try
            {
                var recipients = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    order.BuyerUserId,
                    order.ProviderUserId
                };

                var admins = await _context.SetupPlatformMaster.AsNoTracking()
                    .Where(p => p.RoleName == AppRoles.Admin)
                    .Select(p => p.UserId)
                    .ToListAsync();
                foreach (var a in admins)
                {
                    recipients.Add(a);
                }

                var title = "Order cancelled";
                var message =
                    $"Order {order.OrderNumber} (ID {order.OrderId}) was cancelled. Reason: {order.CancellationReason}";

                await _notificationService.NotifyUsersAsync(
                    recipients, title, message, order.BuyerUserId, "Order");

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

                        await _emailService.SendPlatformNotificationEmailAsync(user.Email!, title, body);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed order-cancel email to {Email}", user.Email);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Order-cancel notification failed for order {OrderId}.", order.OrderId);
            }
        }

        private async Task NotifyBookingRescheduledAsync(MentorBooking booking, DateTime previousScheduledAt, string? reason)
        {
            try
            {
                var entrepreneur = await _userManager.FindByIdAsync(booking.EntrepreneurUserId);
                var mentor = await _userManager.FindByIdAsync(booking.MentorUserId);
                var entrepreneurName = DisplayUserName(entrepreneur);
                var mentorName = DisplayUserName(mentor);
                var previous = AsUtc(previousScheduledAt);
                var scheduled = AsUtc(booking.ScheduledAt);
                var note = string.IsNullOrWhiteSpace(reason) ? booking.Notes : reason.Trim();

                await _notificationService.NotifyUsersAsync(
                    new[] { booking.MentorUserId, booking.EntrepreneurUserId },
                    "Session rescheduled",
                    $"Session moved from {(previous + PktOffset):yyyy-MM-dd HH:mm} to {(scheduled + PktOffset):yyyy-MM-dd HH:mm} PKT.",
                    booking.EntrepreneurUserId,
                    NotificationTypes.Booking);

                if (mentor?.Email != null)
                {
                    await _emailService.SendBookingRescheduledEmailAsync(
                        mentor.Email, mentorName, entrepreneurName, previous, scheduled, note);
                }

                if (entrepreneur?.Email != null)
                {
                    await _emailService.SendBookingRescheduledEmailAsync(
                        entrepreneur.Email, entrepreneurName, mentorName, previous, scheduled, note);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Reschedule notification failed for booking {BookingId}.", booking.Id);
            }
        }

        private async Task NotifyBookingPartiesAsync(MentorBooking booking, string status)
        {
            try
            {
                var entrepreneur = await _userManager.FindByIdAsync(booking.EntrepreneurUserId);
                var mentor = await _userManager.FindByIdAsync(booking.MentorUserId);
                var entrepreneurName = DisplayUserName(entrepreneur);
                var mentorName = DisplayUserName(mentor);
                var scheduled = AsUtc(booking.ScheduledAt);

                await _notificationService.NotifyUsersAsync(
                    new[] { booking.MentorUserId, booking.EntrepreneurUserId },
                    $"Booking {status}",
                    $"Session on {(scheduled + PktOffset):yyyy-MM-dd HH:mm} PKT is now {status}.",
                    booking.EntrepreneurUserId,
                    NotificationTypes.Booking);

                if (mentor?.Email != null)
                {
                    await _emailService.SendBookingStatusEmailAsync(
                        mentor.Email, mentorName, entrepreneurName, status, scheduled, booking.Notes);
                }

                if (entrepreneur?.Email != null)
                {
                    await _emailService.SendBookingStatusEmailAsync(
                        entrepreneur.Email, entrepreneurName, mentorName, status, scheduled, booking.Notes);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Booking notification failed for booking {BookingId}.", booking.Id);
            }
        }

        private static DateTime ResolveRescheduleScheduledAt(RescheduleBookingRequest request)
        {
            if (request.ScheduledAt != default)
            {
                return request.ScheduledAt.Kind switch
                {
                    DateTimeKind.Utc => request.ScheduledAt,
                    DateTimeKind.Local => request.ScheduledAt.ToUniversalTime(),
                    _ => DateTime.SpecifyKind(request.ScheduledAt, DateTimeKind.Utc)
                };
            }

            if (request.Date.HasValue)
            {
                var date = request.Date.Value.Date;
                var pktTime = SlotStartsPkt[0];

                if (!string.IsNullOrWhiteSpace(request.Time))
                {
                    var raw = request.Time.Trim();
                    if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.NoCurrentDateDefault, out var parsed))
                    {
                        pktTime = parsed.TimeOfDay;
                    }
                    else if (TimeSpan.TryParse(raw, CultureInfo.InvariantCulture, out var span))
                    {
                        pktTime = span;
                    }
                }

                return DateTime.SpecifyKind(date + pktTime - PktOffset, DateTimeKind.Utc);
            }

            throw new InvalidOperationException("A scheduled date and time is required.");
        }

        private static string DisplayUserName(ApplicationUser? user)
        {
            if (user == null) return "User";
            var name = string.Join(' ', new[] { user.FirstName, user.LastName }.Where(p => !string.IsNullOrWhiteSpace(p)));
            return name.Length == 0 ? user.UserName ?? user.Email ?? "User" : name;
        }

    }
}
