using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("ORDER_AUDIT_LOG")]
    public class OrderAuditLog
    {
        [Key]
        [Column("ID")]
        public int Id { get; set; }

        [Column("ORDER_ID")]
        public int OrderId { get; set; }

        [Column("ACTION")]
        [MaxLength(50)]
        public string Action { get; set; } = string.Empty;

        [Column("DETAILS")]
        [MaxLength(4000)]
        public string? Details { get; set; }

        [Column("ACTOR_USER_ID")]
        [MaxLength(450)]
        public string? ActorUserId { get; set; }

        [Column("CREATED_AT")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey(nameof(OrderId))]
        public PlatformOrder? Order { get; set; }
    }
}
