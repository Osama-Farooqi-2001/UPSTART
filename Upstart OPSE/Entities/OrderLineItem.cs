using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("ORDER_LINE_ITEMS")]
    public class OrderLineItem
    {
        [Key]
        [Column("ID")]
        public int Id { get; set; }

        [Column("ORDER_ID")]
        public int OrderId { get; set; }

        [Column("PRODUCT_ID")]
        public int? ProductId { get; set; }

        [Column("PRODUCT_NAME")]
        [MaxLength(200)]
        public string ProductName { get; set; } = string.Empty;

        [Column("SKU")]
        [MaxLength(50)]
        public string? Sku { get; set; }

        [Column("UNIT_PRICE", TypeName = "decimal(12,2)")]
        public decimal UnitPrice { get; set; }

        [Column("UNIT_OF_MEASURE")]
        [MaxLength(30)]
        public string? UnitOfMeasure { get; set; }

        [Column("QUANTITY")]
        public int Quantity { get; set; }

        /// <summary>Line merchandise subtotal (qty × unit), before tax.</summary>
        [Column("LINE_TOTAL", TypeName = "decimal(12,2)")]
        public decimal LineTotal { get; set; }

        /// <summary>Tax on this line (marketplace products). Null/0 for services/sessions.</summary>
        [Column("TAX_AMOUNT", TypeName = "decimal(12,2)")]
        public decimal? TaxAmount { get; set; }

        [Column("LISTING_ID")]
        public int? ListingId { get; set; }

        [Column("PACKAGE_ID")]
        public int? PackageId { get; set; }

        [ForeignKey(nameof(OrderId))]
        public PlatformOrder? Order { get; set; }
    }
}
