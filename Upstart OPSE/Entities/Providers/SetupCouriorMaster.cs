using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities.Providers
{
    /// <summary>Courier master + details + listings (LISTINGS_JSON) in one table.</summary>
    [Table("SETUP_COURIOR_MASTER")]
    public class SetupCouriorMaster
    {
        [Key]
        [Column("USER_ID")]
        [MaxLength(450)]
        public string UserId { get; set; } = string.Empty;

        [Required, Column("BUSINESS_NAME"), MaxLength(200)]
        public string BusinessName { get; set; } = string.Empty;

        [Column("TAGLINE"), MaxLength(500)]
        public string? Tagline { get; set; }

        [Required, Column("PRIMARY_CATEGORY"), MaxLength(100)]
        public string PrimaryCategory { get; set; } = string.Empty;

        [Column("PRIMARY_DOMAIN"), MaxLength(100)]
        public string? PrimaryDomain { get; set; }

        [Column("VERIFICATION_STATUS"), MaxLength(30)]
        public string VerificationStatus { get; set; } = Constants.VerificationStatus.Pending;

        [Column("AVERAGE_RATING", TypeName = "decimal(3,2)")]
        public decimal AverageRating { get; set; }

        [Column("REVIEW_COUNT")]
        public int ReviewCount { get; set; }

        [Column("BASE_DELIVERY_FEE", TypeName = "decimal(12,2)")]
        public decimal BaseDeliveryFee { get; set; }

        [Column("PROFILE_IMAGE_URL"), MaxLength(500)]
        public string? ProfileImageUrl { get; set; }

        [Column("COVER_IMAGE_URL"), MaxLength(500)]
        public string? CoverImageUrl { get; set; }

        [Column("CITY"), MaxLength(100)]
        public string? City { get; set; }

        [Column("COUNTRY"), MaxLength(100)]
        public string Country { get; set; } = "Pakistan";

        [Column("IS_ACTIVE")]
        public bool IsActive { get; set; } = true;

        [Column("IS_SEARCHABLE")]
        public bool IsSearchable { get; set; }

        [Column("SEARCH_KEYWORDS"), MaxLength(1000)]
        public string? SearchKeywords { get; set; }

        [Column("PROFILE_SLUG"), MaxLength(200)]
        public string? ProfileSlug { get; set; }

        [Column("ABOUT"), MaxLength(4000)]
        public string? About { get; set; }

        [Column("COVERAGE_CITIES"), MaxLength(1000)]
        public string? CoverageCities { get; set; }

        [Column("COVERAGE_AREAS"), MaxLength(1000)]
        public string? CoverageAreas { get; set; }

        [Column("VEHICLE_TYPE"), MaxLength(100)]
        public string? VehicleType { get; set; }

        [Column("MAX_WEIGHT_KG", TypeName = "decimal(12,2)")]
        public decimal? MaxWeightKg { get; set; }

        [Column("SAME_DAY_AVAILABLE")]
        public bool SameDayAvailable { get; set; }

        [Column("CNIC_DOCUMENT_URL"), MaxLength(500)]
        public string? CnicDocumentUrl { get; set; }

        [Column("VERIFIED_BY_ADMIN_ID"), MaxLength(450)]
        public string? VerifiedByAdminId { get; set; }

        [Column("VERIFIED_AT")]
        public DateTime? VerifiedAt { get; set; }

        [Column("LISTINGS_JSON")]
        public string? ListingsJson { get; set; }

        [Column("CREATED_DATE")]
        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        [Required, Column("CREATED_BY"), MaxLength(100)]
        public string CreatedBy { get; set; } = string.Empty;

        [Column("MODIFIED_DATE")]
        public DateTime? ModifiedDate { get; set; }

        [Column("MODIFIED_BY"), MaxLength(100)]
        public string? ModifiedBy { get; set; }

        [NotMapped]
        public List<ProviderListingItem> Listings
        {
            get => ProviderListingsJson.Parse(ListingsJson);
            set => ListingsJson = ProviderListingsJson.Serialize(value);
        }
    }
}
