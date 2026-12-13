using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("INVENTORY_IMAGES")]
    public class InventoryImage
    {
        [Key]
        [Column("ID")]
        public int Id { get; set; }

        [Column("PRODUCT_ID")]
        public int ProductId { get; set; }

        [Column("IMAGE_URL")]
        [MaxLength(500)]
        public string ImageUrl { get; set; } = string.Empty;

        [Column("SORT_ORDER")]
        public int SortOrder { get; set; }

        [Column("IS_FEATURED")]
        public bool IsFeatured { get; set; }

        [Column("ALT_TEXT")]
        [MaxLength(200)]
        public string? AltText { get; set; }

        [Column("CREATED_AT")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey(nameof(ProductId))]
        public MarketplaceItem? Product { get; set; }
    }
}
