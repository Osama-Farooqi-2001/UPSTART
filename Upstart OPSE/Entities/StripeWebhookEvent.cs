using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    /// <summary>
    /// Durable Stripe webhook idempotency log — prevents duplicate processing across process restarts.
    /// </summary>
    [Table("STRIPE_WEBHOOK_EVENTS")]
    public class StripeWebhookEvent
    {
        [Key]
        [Column("EVENT_ID")]
        [MaxLength(120)]
        public string EventId { get; set; } = string.Empty;

        [Column("EVENT_TYPE")]
        [MaxLength(120)]
        public string EventType { get; set; } = string.Empty;

        [Column("ORDER_ID")]
        public int? OrderId { get; set; }

        [Column("PROCESSED_AT")]
        public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
    }
}
