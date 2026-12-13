using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Entities;

namespace Upstart.Helpers
{
    /// <summary>
    /// Keeps a <see cref="MentorBooking"/> and its payment <see cref="PlatformOrder"/>
    /// (<see cref="PlatformOrder.MentorBookingId"/>) in step. Methods only mutate tracked entities and
    /// never save, so callers can persist both rows in the same transaction.
    /// </summary>
    public static class MentorBookingOrderSync
    {
        /// <summary>Loads the (tracked) booking behind a mentoring order, or null for ordinary orders.</summary>
        public static async Task<MentorBooking?> FindBookingAsync(
            AppDbContext context,
            PlatformOrder order,
            CancellationToken cancellationToken = default)
        {
            if (order.MentorBookingId is not int bookingId)
            {
                return null;
            }

            return await context.MentorBookings
                .FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken);
        }

        /// <summary>
        /// True while the booking can still be paid for / confirmed: not released and, when it is a
        /// Pending hold with a deadline, the deadline has not passed.
        /// </summary>
        public static bool IsHeld(MentorBooking booking, DateTime nowUtc)
        {
            if (MentorBookingStatuses.ReleasesSlot(booking.Status))
            {
                return false;
            }

            return !(string.Equals(booking.Status, MentorBookingStatuses.Pending, StringComparison.OrdinalIgnoreCase)
                     && booking.ReservationExpiresAt != null
                     && booking.ReservationExpiresAt <= nowUtc);
        }

        /// <summary>Payment approved: the session is booked and the hold deadline is cleared.</summary>
        public static void Confirm(MentorBooking booking, PlatformOrder order)
        {
            if (string.Equals(booking.Status, MentorBookingStatuses.Pending, StringComparison.OrdinalIgnoreCase))
            {
                booking.Status = MentorBookingStatuses.Confirmed;
            }

            booking.ReservationExpiresAt = null;
            order.ReservationState = OrderReservationStates.Committed;
            order.ReservationExpiresAt = null;
        }

        /// <summary>
        /// Frees the slot (Cancelled / Rejected / Expired are excluded from the unique index).
        /// Completed sessions are never released. Returns true when the booking changed.
        /// </summary>
        public static bool Release(MentorBooking booking, PlatformOrder order, string releasedStatus)
        {
            order.ReservationState = OrderReservationStates.Released;
            order.ReservationExpiresAt = null;

            if (string.Equals(booking.Status, MentorBookingStatuses.Completed, StringComparison.OrdinalIgnoreCase)
                || string.Equals(booking.Status, releasedStatus, StringComparison.OrdinalIgnoreCase))
            {
                booking.ReservationExpiresAt = null;
                return false;
            }

            booking.Status = releasedStatus;
            booking.ReservationExpiresAt = null;
            return true;
        }

        /// <summary>Payment proof uploaded: the slot stays held until the mentor/admin decides (no deadline).</summary>
        public static void HoldForReview(MentorBooking booking, PlatformOrder order)
        {
            booking.ReservationExpiresAt = null;
            order.ReservationExpiresAt = null;
        }
    }
}
