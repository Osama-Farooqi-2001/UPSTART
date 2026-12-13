using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("PLATFORM_USER_NOTIFICATIONS")]
    public class UserNotification
    {
        [Key]
        public int Id { get; set; }

        public int NotificationId { get; set; }

        [MaxLength(450)]
        public string UserId { get; set; } = string.Empty;

        public bool IsRead { get; set; }

        public DateTime? ReadAt { get; set; }

        public DateTime DeliveredAt { get; set; } = DateTime.UtcNow;

        [ForeignKey(nameof(NotificationId))]
        public PlatformNotification? Notification { get; set; }
    }
}
