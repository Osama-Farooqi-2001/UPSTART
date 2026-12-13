using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("MARKETPLACE_PRODUCT_CATEGORIES")]
    public class MarketplaceProductCategory
    {
        [Key]
        [Column("ID")]
        public int Id { get; set; }

        [Column("NAME")]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Column("IS_ACTIVE")]
        public bool IsActive { get; set; } = true;

        [Column("PARENT_ID")]
        public int? ParentId { get; set; }

        [Column("SLUG")]
        [MaxLength(120)]
        public string? Slug { get; set; }

        [Column("SORT_ORDER")]
        public int SortOrder { get; set; }

        [ForeignKey(nameof(ParentId))]
        public MarketplaceProductCategory? Parent { get; set; }

        public ICollection<MarketplaceProductCategory> Children { get; set; } = new List<MarketplaceProductCategory>();
    }
}
