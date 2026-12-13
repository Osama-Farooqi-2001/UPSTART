using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("MARKETPLACE_CART_ITEMS")]
    public class MarketplaceCartItem
    {
        [Key]
        [Column("ID")]
        public int Id { get; set; }

        [Required, MaxLength(450)]
        [Column("USER_ID")]
        public string UserId { get; set; } = string.Empty;

        [Column("PRODUCT_ID")]
        public int ProductId { get; set; }

        [Column("QUANTITY")]
        public int Quantity { get; set; } = 1;

        [Column("UPDATED_AT")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
