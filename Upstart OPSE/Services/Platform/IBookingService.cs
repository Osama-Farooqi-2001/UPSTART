using Upstart.Entities;
using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public interface IBookingService
    {
        Task<List<object>> GetMyBookingsAsync(string userId, string role);

        /// <summary>
        /// Reserves the slot (Pending booking with <c>ReservationExpiresAt</c>) and creates the IBFT payment
        /// order linked through <c>PlatformOrder.MentorBookingId</c>, atomically. The result carries the order
        /// and booking ids so the client can open the checkout / proof-upload page.
        /// </summary>
        Task<BookingCheckoutDto> CreateBookingAsync(string userId, CreateBookingRequest request);

        /// <summary>
        /// Mentor (or entrepreneur) moves an upcoming Confirmed/Pending session to a new free slot.
        /// Emails both parties that the session was rescheduled.
        /// </summary>
        Task<object> RescheduleBookingAsync(string userId, int bookingId, RescheduleBookingRequest request);

        /// <summary>
        /// Mentor sets or clears the shared video meeting URL on an upcoming session.
        /// </summary>
        Task<object> SetMeetingLinkAsync(string mentorUserId, int bookingId, SetBookingMeetingLinkRequest request);

        /// <summary>
        /// Checkout details (booking, order, mentor bank instructions) for the booking's buyer; null when the
        /// booking does not exist. Throws <see cref="UnauthorizedAccessException"/> for anyone else.
        /// </summary>
        Task<BookingCheckoutDto?> GetBookingCheckoutAsync(string userId, int bookingId);

        /// <summary>
        /// Cancels a Pending or Confirmed mentor session for either party. Releases the slot and cancels any
        /// linked unpaid/paid mentoring order. Throws <see cref="KeyNotFoundException"/> when missing.
        /// </summary>
        Task<BookingCheckoutDto> CancelBookingAsync(string userId, int bookingId, CancelBookingRequest? request);

        Task<MentorAvailabilityDto> GetMentorAvailabilityAsync(string mentorUserId);

        Task<MentorWeeklyAvailabilityDto> GetMyWeeklyAvailabilityAsync(string mentorUserId);

        Task<MentorWeeklyAvailabilityDto> SaveMyWeeklyAvailabilityAsync(string mentorUserId, SaveMentorWeeklyAvailabilityRequest request);

        /// <summary>
        /// Marks Pending bookings whose <c>ReservationExpiresAt</c> has passed as Expired, releasing
        /// their slots (and expiring their unpaid payment orders). Pass a mentor id to limit the sweep;
        /// returns the number released.
        /// </summary>
        Task<int> ReleaseExpiredReservationsAsync(string? mentorUserId = null);

        Task NotifyBookingConfirmedAsync(MentorBooking booking);

        /// <summary>
        /// Emails both parties that the mentoring session was cancelled (skips @test.com / @example.com).
        /// </summary>
        Task NotifyBookingCancelledAsync(MentorBooking booking);
    }
}
