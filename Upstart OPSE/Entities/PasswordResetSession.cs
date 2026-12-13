using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("SETUP_PASSWORD_RESET_SESSIONS")]
    public class PasswordResetSession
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

        public DateTime OtpExpiresAt { get; set; }

        public int FailedAttempts { get; set; }

        [MaxLength(128)]
        public string? ResetToken { get; set; }

        public DateTime? ResetTokenExpiresAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
