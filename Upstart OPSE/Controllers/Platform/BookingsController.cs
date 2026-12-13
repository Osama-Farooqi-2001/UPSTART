using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Upstart.Constants;
using Upstart.Models.Platform;
using Upstart.Services.Auth;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/bookings")]
    [Authorize]
    public class BookingsController : ControllerBase
    {
        private readonly IBookingService _bookingService;
        private readonly IRoleService _roleService;

        public BookingsController(IBookingService bookingService, IRoleService roleService)
        {
            _bookingService = bookingService;
            _roleService = roleService;
        }

        [HttpGet("me")]
        public async Task<IActionResult> GetMyBookings()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var role = await _roleService.GetUserRoleAsync(userId);

            var items = await _bookingService.GetMyBookingsAsync(userId, role);

            return Ok(new { count = items.Count, items });
        }

        [HttpPost]
        [HttpPost("mentor")]
        // Students are entrepreneurs in this platform; the Entrepreneur role covers both.
        [Authorize(Policy = "Dashboard:" + AppRoles.Entrepreneur)]
        public async Task<IActionResult> CreateBooking([FromBody] CreateBookingRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.ResolvedMentorUserId))
            {
                return BadRequest(new { message = "MentorUserId or mentorId is required." });
            }

            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var result = await _bookingService.CreateBookingAsync(userId, request);

                // `booking` kept for existing clients; `checkout` carries orderId/bookingId for the IBFT payment page.
                return Ok(new
                {
                    success = true,
                    booking = result,
                    checkout = result,
                    bookingId = result.BookingId,
                    orderId = result.OrderId
                });
            }
            catch (VerificationSafetyException ex)
            {
                return BadRequest(new
                {
                    success = false,
                    allowed = false,
                    reasonCode = ex.ReasonCode,
                    verificationStatus = ex.VerificationStatus,
                    status = "Blocked",
                    message = ex.Message
                });
            }
            catch (BookingSlotUnavailableException ex)
            {
                return Conflict(new { success = false, code = "SLOT_TAKEN", message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        /// <summary>Booking + IBFT order + mentor bank instructions for the buyer's checkout / proof-upload page.</summary>
        [HttpGet("{bookingId:int}/checkout")]
        public async Task<IActionResult> GetCheckout(int bookingId)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var checkout = await _bookingService.GetBookingCheckoutAsync(userId, bookingId);

                return checkout == null ? NotFound(new { success = false, message = "Booking not found." }) : Ok(checkout);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        /// <summary>Mentor shares or clears a video meeting link on an upcoming session.</summary>
        [HttpPut("{bookingId:int}/meeting-link")]
        [Authorize(Policy = "Dashboard:" + AppRoles.Mentor)]
        public async Task<IActionResult> SetMeetingLink(int bookingId, [FromBody] SetBookingMeetingLinkRequest request)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
                var booking = await _bookingService.SetMeetingLinkAsync(
                    userId,
                    bookingId,
                    request ?? new SetBookingMeetingLinkRequest());
                return Ok(new
                {
                    success = true,
                    message = "Meeting link saved.",
                    booking
                });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { success = false, message = ex.Message });
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Mentor (or entrepreneur) reschedules an upcoming session. Emails both parties.
        /// </summary>
        [HttpPost("{bookingId:int}/reschedule")]
        public async Task<IActionResult> RescheduleBooking(int bookingId, [FromBody] RescheduleBookingRequest request)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
                var booking = await _bookingService.RescheduleBookingAsync(userId,bookingId,request ?? new RescheduleBookingRequest());
                return Ok(new
                {
                    success = true,
                    message = "Session rescheduled. Both parties have been emailed.",
                    booking
                });
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (BookingSlotUnavailableException ex)
            {
                return Conflict(new { success = false, code = "SLOT_TAKEN", message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        /// <summary>Cancel a pending or confirmed mentor session (entrepreneur or mentor). Releases the slot.</summary>
        [HttpPost("{bookingId:int}/cancel")]
        public async Task<IActionResult> CancelBooking(int bookingId, [FromBody] CancelBookingRequest? request)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var checkout = await _bookingService.CancelBookingAsync(userId, bookingId, request);

                return Ok(new { success = true, booking = checkout, checkout });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { success = false, message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpGet("mentors/{mentorUserId}/availability")]
        [AllowAnonymous]
        public async Task<IActionResult> GetMentorAvailability(string mentorUserId)
        {
            var availability = await _bookingService.GetMentorAvailabilityAsync(mentorUserId);

            return Ok(availability);
        }

        [HttpGet("mentor/availability")]
        [Authorize(Policy = "Dashboard:" + AppRoles.Mentor)]
        public async Task<IActionResult> GetMyWeeklyAvailability()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var item = await _bookingService.GetMyWeeklyAvailabilityAsync(userId);

            return Ok(item);
        }

        [HttpPut("mentor/availability")]
        [Authorize(Policy = "Dashboard:" + AppRoles.Mentor)]
        public async Task<IActionResult> SaveMyWeeklyAvailability([FromBody] SaveMentorWeeklyAvailabilityRequest request)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var item = await _bookingService.SaveMyWeeklyAvailabilityAsync(userId, request ?? new SaveMentorWeeklyAvailabilityRequest());
            
            return Ok(new { success = true, item });
        }
    }
}
