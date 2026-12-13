namespace Upstart.Models.Platform
{
    public static class ServiceCompareCategories
    {
        public const string Marketing = "Marketing";
        public const string Courier = "Courier";

        public static bool IsEligible(string? value)
        {
            var n = (value ?? string.Empty).Trim();
            return n.Equals(Marketing, StringComparison.OrdinalIgnoreCase)
                   || n.Equals(Courier, StringComparison.OrdinalIgnoreCase);
        }

        public static string Normalize(string? value)
        {
            var n = (value ?? string.Empty).Trim();
            if (n.Equals(Marketing, StringComparison.OrdinalIgnoreCase)
                || n.Equals("marketingagency", StringComparison.OrdinalIgnoreCase))
            {
                return Marketing;
            }

            if (n.Equals(Courier, StringComparison.OrdinalIgnoreCase)
                || n.Equals("courior", StringComparison.OrdinalIgnoreCase))
            {
                return Courier;
            }

            return n;
        }
    }

    public class ServicePackageCardDto
    {
        public string PackageKey { get; set; } = string.Empty;
        public string ServiceType { get; set; } = string.Empty;
        public string ProviderUserId { get; set; } = string.Empty;
        public string ProviderName { get; set; } = string.Empty;
        public string? ProviderImageUrl { get; set; }
        public string PackageName { get; set; } = string.Empty;
        public string? ShortDescription { get; set; }
        public decimal Price { get; set; }
        public string Currency { get; set; } = "PKR";
        public string? PriceUnit { get; set; }
        public string? Category { get; set; }
        public string? City { get; set; }
        public List<string> Highlights { get; set; } = new();
        public Dictionary<string, string> Specs { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public decimal? AverageRating { get; set; }
        public int? ReviewCount { get; set; }
    }

    public class ServiceDiscoveryQuery
    {
        public string? ServiceType { get; set; }
        public string? Search { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public string? Category { get; set; }
        public string? Channel { get; set; }
        public string? DeliveryType { get; set; }
        public string? Coverage { get; set; }
        public string? City { get; set; }
        public int? MaxDeliveryDays { get; set; }
        public bool? SameDayOnly { get; set; }
        public int Take { get; set; } = 60;
        public int Skip { get; set; }
    }

    public class ServiceDiscoveryResultDto
    {
        public string? ServiceType { get; set; }
        public int Total { get; set; }
        public List<ServicePackageCardDto> Items { get; set; } = new();
        public List<string> Categories { get; set; } = new();
        public List<string> Channels { get; set; } = new();
        public List<string> CoverageAreas { get; set; } = new();
        public List<string> Cities { get; set; } = new();
        public string? NoResultsMessage { get; set; }
    }

    public class ComparePackagesRequest
    {
        public string ServiceType { get; set; } = string.Empty;
        public List<string> PackageKeys { get; set; } = new();
    }

    public class ComparisonAttributeDto
    {
        public string Key { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        /// <summary>Included | NotIncluded | NotAvailable | NotSpecified | Value</summary>
        public string Status { get; set; } = "Value";
        public string DisplayValue { get; set; } = string.Empty;
        public bool IsPrice { get; set; }
        public bool IsLowestPrice { get; set; }
    }

    public class ComparedPackageDto
    {
        public ServicePackageCardDto Package { get; set; } = new();
        public List<ComparisonAttributeDto> Attributes { get; set; } = new();
    }

    public class ServiceCompareResultDto
    {
        public string ServiceType { get; set; } = string.Empty;
        public List<ComparedPackageDto> Packages { get; set; } = new();
        public List<string> AttributeLabels { get; set; } = new();
        public string? LowestPricePackageKey { get; set; }
        public string? Summary { get; set; }
    }
}
