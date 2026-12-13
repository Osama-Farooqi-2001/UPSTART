using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("SETUP_PENDING_SIGNUPS")]
    public class PendingSignup
    {
        [Key]
        [MaxLength(64)]
        public string SessionId { get; set; } = string.Empty;

        [Required, MaxLength(256)]
        public string NormalizedEmail { get; set; } = string.Empty;

        [Required, MaxLength(256)]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PayloadJson { get; set; } = string.Empty;

        [Required, MaxLength(128)]
        public string OtpHash { get; set; } = string.Empty;

        public DateTime ExpiresAt { get; set; }

        public int FailedAttempts { get; set; }

        public int OtpSendCount { get; set; } = 1;

        public DateTime RateLimitWindowStart { get; set; } = DateTime.UtcNow;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [MaxLength(64)]
        public string? ClientIp { get; set; }
    }
}
