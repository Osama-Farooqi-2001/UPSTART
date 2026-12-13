using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("PLATFORM_SERVICE_OFFERINGS")]
    public class ServiceOffering
    {
        [Key]
        public int Id { get; set; }

        [MaxLength(450)]
        public string UserId { get; set; } = string.Empty;

        [MaxLength(50)]
        public string Role { get; set; } = string.Empty;

        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(4000)]
        public string Description { get; set; } = string.Empty;

        [MaxLength(100)]
        public string Category { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? Domain { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal BasePrice { get; set; }

        [MaxLength(30)]
        public string PriceUnit { get; set; } = "project";

        public bool IsActive { get; set; } = true;

        /// <summary>1 = draft (bypass publish rules), 0 = published (requires 2–4 tiers).</summary>
        [Column("saved_asdraft")]
        public bool SavedAsDraft { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<ServicePricingTier> PricingTiers { get; set; } = new List<ServicePricingTier>();
    }
}
