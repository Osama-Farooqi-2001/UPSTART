using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("PLATFORM_MENTOR_BOOKINGS")]
    public class MentorBooking
    {
        [Key]
        public int Id { get; set; }

        [MaxLength(450)]
        public string EntrepreneurUserId { get; set; } = string.Empty;

        [MaxLength(450)]
        public string MentorUserId { get; set; } = string.Empty;

        /// <summary>Slot start, always stored as UTC (slots are defined in PKT = UTC+5).</summary>
        public DateTime ScheduledAt { get; set; }

        /// <summary>
        /// Pending | Confirmed | Completed | Cancelled | Rejected | Expired.
        /// Cancelled, Rejected and Expired release the slot (see filtered unique index).
        /// </summary>
        [MaxLength(30)]
        public string Status { get; set; } = "Pending";

        /// <summary>
        /// UTC time after which a Pending booking (e.g. awaiting payment) no longer holds the slot.
        /// Null = no expiry. Expired holds are flipped to "Expired" by <c>BookingService</c>.
        /// </summary>
        public DateTime? ReservationExpiresAt { get; set; }

        [MaxLength(1000)]
        public string? Notes { get; set; }

        /// <summary>Mentor-shared video call URL (Meet, Zoom, Jitsi, etc.).</summary>
        [MaxLength(500)]
        public string? MeetingUrl { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
