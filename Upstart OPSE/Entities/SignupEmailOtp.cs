using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    /// <summary>
    /// Legacy signup OTP table. New signup flow uses <see cref="PendingSignup"/>
    /// so user masters are created only after OTP verification.
    /// </summary>
    [Table("SETUP_SIGNUP_EMAIL_OTPS")]
    public class SignupEmailOtp
    {
        [Key]
        [MaxLength(64)]
        public string SessionId { get; set; } = string.Empty;

        [Required, MaxLength(450)]
        public string UserId { get; set; } = string.Empty;

        [Required, MaxLength(256)]
        public string Email { get; set; } = string.Empty;

        [Required, MaxLength(256)]
        public string NormalizedEmail { get; set; } = string.Empty;

        [Required, MaxLength(128)]
        public string OtpHash { get; set; } = string.Empty;

        public DateTime ExpiresAtUtc { get; set; }

        public int FailedAttempts { get; set; }

        public int SendCount { get; set; } = 1;

        public DateTime RateLimitWindowStartUtc { get; set; } = DateTime.UtcNow;

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        /// <summary>Held only until verify succeeds so we can send the welcome credentials email.</summary>
        [MaxLength(256)]
        public string? TempPassword { get; set; }

        [MaxLength(50)]
        public string? FirstName { get; set; }

        [MaxLength(256)]
        public string? RoleName { get; set; }

        [MaxLength(256)]
        public string? PlatformUserName { get; set; }

        [MaxLength(64)]
        public string? ClientIp { get; set; }
    }
}
