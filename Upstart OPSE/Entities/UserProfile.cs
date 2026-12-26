using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Upstart.Constants;

namespace Upstart.Entities
{
    [Table("PLATFORM_USER_PROFILES")]
    public class UserProfile
    {
        [Key]
        public string UserId { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? Bio { get; set; }

        [MaxLength(30)]
        public string? DisplayPhone { get; set; }

        [MaxLength(500)]
        public string? ProfileImageUrl { get; set; }

        /// <summary>Public cover photo URL under /uploads/banners.</summary>
        [MaxLength(500)]
        public string? BannerImageUrl { get; set; }

        /// <summary>CNIC front image/document URL under /uploads/documents.</summary>
        [MaxLength(500)]
        public string? CnicDocumentUrl { get; set; }

        /// <summary>CNIC back image/document URL under /uploads/documents.</summary>
        [MaxLength(500)]
        public string? CnicBackDocumentUrl { get; set; }

        [MaxLength(50)]
        public string? NtnNumber { get; set; }

        /// <summary>Optional NTN certificate PDF/image under private uploads.</summary>
        [MaxLength(500)]
        public string? NtnDocumentUrl { get; set; }

        [MaxLength(100)]
        public string? Domain { get; set; }

        [MaxLength(100)]
        public string? Category { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal HourlyRate { get; set; }

        [Column(TypeName = "decimal(3,2)")]
        public decimal AverageRating { get; set; }

        public int ReviewCount { get; set; }

        [MaxLength(30)]
        public string VerificationStatus { get; set; } = Upstart.Constants.VerificationStatus.Pending;

        public DateTime? VerifiedAt { get; set; }

        [MaxLength(450)]
        public string? VerifiedByAdminId { get; set; }

        [MaxLength(500)]
        public string? VerificationNotes { get; set; }

        public bool IsProfileComplete { get; set; }

        /// <summary>UTC timestamp when the profile first became complete for the user's role.</summary>
        public DateTime? ProfileCompletedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
