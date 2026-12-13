using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("PLATFORM_INQUIRIES")]
    public class PlatformInquiry
    {
        [Key]
        [Column("INQUIRY_ID")]
        public int InquiryId { get; set; }

        /// <summary>Authenticated sender, or <c>guest</c> for anonymous landing-form submissions.</summary>
        [Required]
        [MaxLength(450)]
        [Column("FROM_USER_ID")]
        public string FromUserId { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        [Column("SUBJECT")]
        public string Subject { get; set; } = string.Empty;

        [Required]
        [MaxLength(4000)]
        [Column("MESSAGE")]
        public string Message { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        [Column("CATEGORY")]
        public string Category { get; set; } = string.Empty;

        [Required]
        [MaxLength(2000)]
        [Column("TO_USER_IDS")]
        public string ToUserIds { get; set; } = string.Empty;

        [MaxLength(2000)]
        [Column("CC_ADMIN_USER_IDS")]
        public string? CcAdminUserIds { get; set; }

        [MaxLength(2000)]
        [Column("TO_EMAILS")]
        public string? ToEmails { get; set; }

        [MaxLength(2000)]
        [Column("CC_EMAILS")]
        public string? CcEmails { get; set; }

        [Required]
        [MaxLength(30)]
        [Column("STATUS")]
        public string Status { get; set; } = "Open";

        [Column("CREATED_AT")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
