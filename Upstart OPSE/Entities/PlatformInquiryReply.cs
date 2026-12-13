using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("PLATFORM_INQUIRY_REPLIES")]
    public class PlatformInquiryReply
    {
        [Key]
        [Column("REPLY_ID")]
        public int ReplyId { get; set; }

        [Column("INQUIRY_ID")]
        public int InquiryId { get; set; }

        [Required]
        [MaxLength(450)]
        [Column("FROM_USER_ID")]
        public string FromUserId { get; set; } = string.Empty;

        [Required]
        [MaxLength(4000)]
        [Column("MESSAGE")]
        public string Message { get; set; } = string.Empty;

        [Column("CREATED_AT")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
