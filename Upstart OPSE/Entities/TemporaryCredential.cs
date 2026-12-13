using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    /// <summary>
    /// One-time credentials:
    /// - ForgotPassword: 6-digit email OTP (same pattern as signup) — does not change Identity password until reset.
    /// - AdminCreate: temporary login password hash for first-time admin-created accounts.
    /// </summary>
    [Table("SETUP_TEMPORARY_CREDENTIALS")]
    public class TemporaryCredential
    {
        public const string PurposeAdminCreate = "AdminCreate";
        public const string PurposeForgotPassword = "ForgotPassword";

        [Key]
        [MaxLength(64)]
        public string Id { get; set; } = string.Empty;

        [Required, MaxLength(450)]
        public string UserId { get; set; } = string.Empty;

        [Required, MaxLength(256)]
        public string Email { get; set; } = string.Empty;

        [Required, MaxLength(256)]
        public string NormalizedEmail { get; set; } = string.Empty;

        [Required, MaxLength(128)]
        public string CredentialHash { get; set; } = string.Empty;

        [Required, MaxLength(40)]
        public string Purpose { get; set; } = string.Empty;

        public DateTime ExpiresAtUtc { get; set; }

        /// <summary>Set when the forgot-password OTP was successfully verified.</summary>
        public DateTime? VerifiedAtUtc { get; set; }

        public DateTime? ConsumedAtUtc { get; set; }

        public int FailedAttempts { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        [MaxLength(64)]
        public string? ClientIp { get; set; }

        [NotMapped]
        public bool IsConsumed => ConsumedAtUtc.HasValue;

        [NotMapped]
        public bool IsExpired => DateTime.UtcNow > ExpiresAtUtc;

        [NotMapped]
        public bool IsOtpVerified => VerifiedAtUtc.HasValue;
    }
}
