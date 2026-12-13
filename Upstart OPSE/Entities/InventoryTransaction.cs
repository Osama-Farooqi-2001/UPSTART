using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("INVENTORY_TRANSACTIONS")]
    public class InventoryTransaction
    {
        [Key]
        [Column("ID")]
        public int Id { get; set; }

        [Column("PRODUCT_ID")]
        public int ProductId { get; set; }

        [Column("VENDOR_ID")]
        [MaxLength(450)]
        public string VendorId { get; set; } = string.Empty;

        [Column("TRANSACTION_TYPE")]
        [MaxLength(20)]
        public string TransactionType { get; set; } = string.Empty;

        [Column("PREVIOUS_QUANTITY")]
        public int PreviousQuantity { get; set; }

        [Column("NEW_QUANTITY")]
        public int NewQuantity { get; set; }

        [Column("QUANTITY_CHANGED")]
        public int QuantityChanged { get; set; }

        [Column("NOTES")]
        [MaxLength(1000)]
        public string? Notes { get; set; }

        [Column("REASON")]
        [MaxLength(100)]
        public string? Reason { get; set; }

        [Column("CREATED_BY")]
        [MaxLength(450)]
        public string? CreatedBy { get; set; }

        [Column("REFERENCE_ID")]
        [MaxLength(100)]
        public string? ReferenceId { get; set; }

        [Column("UNIT_VALUE", TypeName = "decimal(12,2)")]
        public decimal? UnitValue { get; set; }

        [Column("LINE_VALUE", TypeName = "decimal(12,2)")]
        public decimal? LineValue { get; set; }

        [Column("CREATED_AT")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey(nameof(ProductId))]
        public MarketplaceItem? Product { get; set; }
    }
}
