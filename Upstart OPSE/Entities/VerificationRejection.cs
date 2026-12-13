using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    /// <summary>Append-only rejection history for profile verification reviews.</summary>
    [Table("PLATFORM_VERIFICATION_REJECTIONS")]
    public class VerificationRejection
    {
        [Key]
        [MaxLength(64)]
        public string Id { get; set; } = string.Empty;

        [Required, MaxLength(450)]
        public string UserId { get; set; } = string.Empty;

        [Required, MaxLength(2000)]
        public string Reason { get; set; } = string.Empty;

        [Required, MaxLength(450)]
        public string RejectedBy { get; set; } = string.Empty;

        public DateTime RejectedAtUtc { get; set; }

        [MaxLength(500)]
        public string? CnicDocumentUrl { get; set; }

        [MaxLength(50)]
        public string? PreviousProfileStatus { get; set; }
    }
}
