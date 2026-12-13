using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("PRODUCT_APPROVAL_HISTORY")]
    public class ProductApprovalHistory
    {
        [Key]
        [Column("ID")]
        public int Id { get; set; }

        [Column("PRODUCT_ID")]
        public int ProductId { get; set; }

        [Column("FROM_STATUS")]
        [MaxLength(30)]
        public string? FromStatus { get; set; }

        [Column("TO_STATUS")]
        [MaxLength(30)]
        public string ToStatus { get; set; } = string.Empty;

        [Column("ACTOR_USER_ID")]
        [MaxLength(450)]
        public string ActorUserId { get; set; } = string.Empty;

        [Column("REASON")]
        [MaxLength(1000)]
        public string? Reason { get; set; }

        [Column("CREATED_AT")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey(nameof(ProductId))]
        public MarketplaceItem? Product { get; set; }
    }
}
