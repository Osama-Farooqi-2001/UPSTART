using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("PRODUCT_ACTIVITY_LOG")]
    public class ProductActivityLog
    {
        [Key]
        [Column("ID")]
        public int Id { get; set; }

        [Column("PRODUCT_ID")]
        public int ProductId { get; set; }

        [Column("VENDOR_ID")]
        [MaxLength(450)]
        public string VendorId { get; set; } = string.Empty;

        [Column("ACTION")]
        [MaxLength(50)]
        public string Action { get; set; } = string.Empty;

        [Column("SUMMARY")]
        [MaxLength(500)]
        public string? Summary { get; set; }

        [Column("ACTOR_USER_ID")]
        [MaxLength(450)]
        public string ActorUserId { get; set; } = string.Empty;

        [Column("CREATED_AT")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey(nameof(ProductId))]
        public MarketplaceItem? Product { get; set; }
    }
}
