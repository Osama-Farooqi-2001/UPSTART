namespace Upstart.Models.Platform
{
    public class CourierCompareResultDto
    {
        public string ProviderId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal Rate { get; set; }
        public int DeliveryDays { get; set; }
        public bool SameDay { get; set; }
        public string? VehicleType { get; set; }
        public decimal AverageRating { get; set; }
        public int ReviewCount { get; set; }
        public bool CoverageMatch { get; set; }
        public int RankScore { get; set; }
        public string? City { get; set; }
        public string? ProfileImageUrl { get; set; }
    }
}
