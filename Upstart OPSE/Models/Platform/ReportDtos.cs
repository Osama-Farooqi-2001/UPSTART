namespace Upstart.Models.Platform
{
    public sealed class ReportCatalogItemDto
    {
        public string Key { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool Monthly { get; set; }
        public bool UsernameFilter { get; set; }
        public bool UsernameRequired { get; set; }
        public string UsernameLabel { get; set; } = "Username";
        public string UsernamePlaceholder { get; set; } = "amna.salman";
        public List<ReportFilterDto> Filters { get; set; } = new();
    }

    public sealed class ReportFilterDto
    {
        public string Key { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string Type { get; set; } = "text";
        public List<string> Options { get; set; } = new();
    }

    public sealed class ReportResultDto
    {
        public string Key { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int Count { get; set; }
        public List<string> Columns { get; set; } = new();
        public List<Dictionary<string, object?>> Rows { get; set; } = new();
    }

    public sealed class ReportQuery
    {
        public string? Username { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? RoleName { get; set; }
        public string? Status { get; set; }
        public string? OrderStatus { get; set; }
        public string? PaymentStatus { get; set; }
        public string? OrderType { get; set; }
        public string? PaymentMethod { get; set; }
        public string? StockStatus { get; set; }
        public string? VerificationStatus { get; set; }
        public bool? IsActive { get; set; }
        public bool? PaidOnly { get; set; }
        public bool? ShowReviewDetails { get; set; }
        public bool? SummaryOnly { get; set; }
    }
}
