namespace Upstart.Entities.Providers
{
    /// <summary>Serialized into LISTINGS_JSON on each role master table.</summary>
    public class ProviderListingItem
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string? Domain { get; set; }
        public decimal BasePrice { get; set; }
        public string PriceUnit { get; set; } = "project";
        public int DeliveryDays { get; set; }
        public int SessionMinutes { get; set; }
        public int EstimatedHours { get; set; }
        public bool IsActive { get; set; } = true;
        public string? SearchTags { get; set; }
    }
}
