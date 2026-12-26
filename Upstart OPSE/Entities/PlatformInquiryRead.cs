using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("PLATFORM_INQUIRY_READS")]
    public class PlatformInquiryRead
    {
        [Column("INQUIRY_ID")]
        public int InquiryId { get; set; }

        [Required]
        [MaxLength(128)]
        [Column("USER_ID")]
        public string UserId { get; set; } = string.Empty;

        [Column("LAST_READ_AT")]
        public DateTime LastReadAt { get; set; } = DateTime.UtcNow;
    }
}
