using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("PRODUCT_VARIANTS")]
    public class ProductVariant
    {
        [Key]
        [Column("ID")]
        public int Id { get; set; }

        [Column("PRODUCT_ID")]
        public int ProductId { get; set; }

        [Column("SKU")]
        [MaxLength(50)]
        public string? Sku { get; set; }

        [Column("NAME")]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [Column("PRICE", TypeName = "decimal(12,2)")]
        public decimal? Price { get; set; }

        [Column("SALE_PRICE", TypeName = "decimal(12,2)")]
        public decimal? SalePrice { get; set; }

        [Column("QUANTITY")]
        public int Quantity { get; set; }

        [Column("IS_ACTIVE")]
        public bool IsActive { get; set; } = true;

        [Column("IMAGE_URL")]
        [MaxLength(500)]
        public string? ImageUrl { get; set; }

        [Column("ATTRIBUTES_JSON")]
        [MaxLength(1000)]
        public string? AttributesJson { get; set; }

        [Column("CREATED_AT")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Column("UPDATED_AT")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey(nameof(ProductId))]
        public MarketplaceItem? Product { get; set; }
    }
}
