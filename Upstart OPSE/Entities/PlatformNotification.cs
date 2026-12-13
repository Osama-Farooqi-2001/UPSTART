using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Upstart.Constants;

namespace Upstart.Entities
{
    [Table("PLATFORM_NOTIFICATIONS")]
    public class PlatformNotification
    {
        [Key]
        public int Id { get; set; }

        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(4000)]
        public string Message { get; set; } = string.Empty;

        [MaxLength(50)]
        public string Type { get; set; } = NotificationTypes.Platform;

        [MaxLength(50)]
        public string? TargetRole { get; set; }

        [MaxLength(450)]
        public string? TargetUserId { get; set; }

        [MaxLength(450)]
        public string CreatedByUserId { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
