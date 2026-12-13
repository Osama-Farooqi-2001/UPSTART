namespace Upstart.Models.Platform
{
    public class ProviderListingDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string? Domain { get; set; }
        public decimal Price { get; set; }
        public string PriceUnit { get; set; } = "project";
        public int? DeliveryDays { get; set; }
        public int? SessionMinutes { get; set; }
        public int? EstimatedHours { get; set; }
        public string? SearchTags { get; set; }
        public List<SearchPricingTierDto> PricingTiers { get; set; } = new();
    }

    public class AdminServiceOfferingDto
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string OwnerName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public bool IsActive { get; set; }
        public bool SavedAsDraft { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class ProviderCardDto
    {
        public string UserId { get; set; } = string.Empty;
        public string? UserName { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string? Tagline { get; set; }
        public string Category { get; set; } = string.Empty;
        public string? Domain { get; set; }
        public decimal AverageRating { get; set; }
        public int ReviewCount { get; set; }
        public decimal MinPrice { get; set; }
        public string? ProfileImageUrl { get; set; }
        public string? CoverImageUrl { get; set; }
        public string? City { get; set; }
        public string? Country { get; set; }
        public string? ProfileSlug { get; set; }
        public string VerificationStatus { get; set; } = string.Empty;
        public bool IsVerified { get; set; }
        public bool IsBookmarked { get; set; }
        public string ConnectionStatus { get; set; } = "None";
        public List<string> MatchReasons { get; set; } = new();
        public List<ProviderListingDto> Listings { get; set; } = new();
        public List<ProviderListingDto> MatchedListings { get; set; } = new();
    }

    public class ProviderDetailDto : ProviderCardDto
    {
        public string? About { get; set; }

        // Vendor
        public string? NtnNumber { get; set; }
        public decimal? MinOrderValue { get; set; }
        public string? ProductTypes { get; set; }
        public string? DeliveryAreas { get; set; }
        public string? ReturnPolicy { get; set; }
        public string? WebsiteUrl { get; set; }
        public string? PortfolioUrl { get; set; }

        // Mentor
        public decimal? HourlyRate { get; set; }
        public int? SessionDurationMin { get; set; }
        public string? ExpertiseAreas { get; set; }
        public string? IndustriesServed { get; set; }
        public string? Languages { get; set; }
        public string? AvailabilityNotes { get; set; }
        public string? LinkedInUrl { get; set; }

        // Marketing
        public decimal? StartingPrice { get; set; }
        public string? MarketingChannels { get; set; }
        public string? CampaignTypes { get; set; }
        public string? TargetIndustries { get; set; }

        // Courier
        public decimal? BaseDeliveryFee { get; set; }
        public string? CoverageCities { get; set; }
        public string? CoverageAreas { get; set; }
        public string? VehicleType { get; set; }
        public decimal? MaxWeightKg { get; set; }
        public bool? SameDayAvailable { get; set; }
    }

    public class BookmarkItemDto
    {
        public int BookmarkId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string? UserName { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string? Domain { get; set; }
        public decimal AverageRating { get; set; }
        public decimal MinPrice { get; set; }
        public string? ProfileImageUrl { get; set; }
        public string? Tagline { get; set; }
        public DateTime BookmarkedAt { get; set; }
    }
}
