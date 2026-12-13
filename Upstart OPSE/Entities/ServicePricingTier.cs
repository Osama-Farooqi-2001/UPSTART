using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("PLATFORM_SERVICE_PRICING")]
    public class ServicePricingTier
    {
        [Key]
        public int Id { get; set; }

        public int ServiceOfferingId { get; set; }

        [MaxLength(100)]
        public string TierName { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Column(TypeName = "decimal(10,2)")]
        public decimal Price { get; set; }

        public int DeliveryDays { get; set; }

        /// <summary>JSON array of feature strings, e.g. ["Revisions","Source files"].</summary>
        [MaxLength(4000)]
        public string? FeaturesJson { get; set; }

        [ForeignKey(nameof(ServiceOfferingId))]
        public ServiceOffering? ServiceOffering { get; set; }
    }
}
