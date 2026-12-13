using Upstart.Constants;

namespace Upstart.Models.Platform
{
    public class PagedResultDto<T>
    {
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public List<T> Items { get; set; } = new();
    }

    public class VendorProductListQuery
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? Search { get; set; }
        public int? CategoryId { get; set; }
        public int? BrandId { get; set; }
        public string? Status { get; set; }
        public string? ApprovalStatus { get; set; }
        public string? StockStatus { get; set; } // in_stock | low_stock | out_of_stock
        public string? SortBy { get; set; } // name | price | stock | created | updated
        public string? SortDir { get; set; } // asc | desc
    }

    public class UpsertVendorProductRequest
    {
        public string Name { get; set; } = string.Empty;
        public string? Slug { get; set; }
        public string? ShortDescription { get; set; }
        public string? Description { get; set; }
        public string ProductType { get; set; } = "Simple";
        public int? CategoryId { get; set; }
        public int? SubcategoryId { get; set; }
        public int? BrandId { get; set; }
        public string? Sku { get; set; }
        public string? Barcode { get; set; }
        public string? Tags { get; set; }
        public string? SearchKeywords { get; set; }

        public decimal Price { get; set; }
        public decimal? SalePrice { get; set; }
        public decimal? CostPrice { get; set; }
        public decimal? WholesalePrice { get; set; }
        public string Currency { get; set; } = "PKR";
        public decimal? TaxRate { get; set; }
        public DateTime? SaleStartAt { get; set; }
        public DateTime? SaleEndAt { get; set; }

        public int? InitialQuantity { get; set; }
        public int? CurrentQuantity { get; set; }
        public int StockThreshold { get; set; } = InventoryDefaults.LowStockThreshold;
        public bool AllowBackorders { get; set; }
        public bool ManageStock { get; set; } = true;
        /// <summary>Must be one of <c>ProductUnits.All</c> (case-insensitive).</summary>
        public string? UnitOfMeasure { get; set; }
        public bool IsBestSeller { get; set; }

        public decimal? Weight { get; set; }
        public string? WeightUnit { get; set; }
        public decimal? Length { get; set; }
        public decimal? Width { get; set; }
        public decimal? Height { get; set; }
        public string? DimensionUnit { get; set; }
        public bool ShippingRequired { get; set; } = true;
        public bool FreeShipping { get; set; }
        public string? ShippingClass { get; set; }
        public int? ProcessingTimeDays { get; set; }

        public string? SeoTitle { get; set; }
        public string? SeoDescription { get; set; }
        public string? SeoKeywords { get; set; }
        public string? CanonicalUrl { get; set; }
        public string? SpecificationsJson { get; set; }

        public List<VendorProductImageInput>? Images { get; set; }
        public List<VendorProductVariantInput>? Variants { get; set; }
    }

    public class VendorProductImageInput
    {
        public int? Id { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public bool IsFeatured { get; set; }
        public string? AltText { get; set; }
    }

    public class VendorProductVariantInput
    {
        public int? Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Sku { get; set; }
        public decimal? Price { get; set; }
        public decimal? SalePrice { get; set; }
        public int Quantity { get; set; }
        public bool IsActive { get; set; } = true;
        public string? ImageUrl { get; set; }
        public string? AttributesJson { get; set; }
    }

    public class VendorProductImageDto
    {
        public int Id { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public bool IsFeatured { get; set; }
        public string? AltText { get; set; }
    }

    public class VendorProductVariantDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Sku { get; set; }
        public decimal? Price { get; set; }
        public decimal? SalePrice { get; set; }
        public int Quantity { get; set; }
        public bool IsActive { get; set; }
        public string? ImageUrl { get; set; }
        public string? AttributesJson { get; set; }
    }

    public class VendorProductDto
    {
        public int Id { get; set; }
        public string VendorId { get; set; } = string.Empty;
        public string? VendorName { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Slug { get; set; }
        public string? ShortDescription { get; set; }
        public string? Description { get; set; }
        public string ProductType { get; set; } = "Simple";
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public int? SubcategoryId { get; set; }
        public string? SubcategoryName { get; set; }
        public int? BrandId { get; set; }
        public string? BrandName { get; set; }
        public string? Sku { get; set; }
        public string? Barcode { get; set; }
        public string? Tags { get; set; }
        public string? SearchKeywords { get; set; }

        public decimal Price { get; set; }
        public decimal? SalePrice { get; set; }
        public decimal? CostPrice { get; set; }
        public decimal? WholesalePrice { get; set; }
        public decimal? DiscountPercent { get; set; }
        public string Currency { get; set; } = "PKR";
        public decimal? TaxRate { get; set; }
        public DateTime? SaleStartAt { get; set; }
        public DateTime? SaleEndAt { get; set; }

        public int InitialQuantity { get; set; }
        public int CurrentQuantity { get; set; }
        public int ReservedQuantity { get; set; }
        public int AvailableQuantity { get; set; }
        public int StockThreshold { get; set; }
        public bool AllowBackorders { get; set; }
        public bool ManageStock { get; set; }
        public bool IsLowStock { get; set; }
        public bool IsOutOfStock { get; set; }
        public string InventoryStatus { get; set; } = "In Stock";
        public int UnitsSold { get; set; }
        public string? UnitOfMeasure { get; set; }
        public bool IsBestSeller { get; set; }

        public bool IsActive { get; set; }
        public string Status { get; set; } = string.Empty;
        public string ApprovalStatus { get; set; } = string.Empty;
        public string? RejectionReason { get; set; }
        public DateTime? PublishedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string? RowVersion { get; set; }

        public decimal? Weight { get; set; }
        public string? WeightUnit { get; set; }
        public decimal? Length { get; set; }
        public decimal? Width { get; set; }
        public decimal? Height { get; set; }
        public string? DimensionUnit { get; set; }
        public bool ShippingRequired { get; set; }
        public bool FreeShipping { get; set; }
        public string? ShippingClass { get; set; }
        public int? ProcessingTimeDays { get; set; }

        public string? SeoTitle { get; set; }
        public string? SeoDescription { get; set; }
        public string? SeoKeywords { get; set; }
        public string? CanonicalUrl { get; set; }
        public string? SpecificationsJson { get; set; }

        public List<VendorProductImageDto> Images { get; set; } = new();
        public List<string> ImageUrls { get; set; } = new();
        public List<VendorProductVariantDto> Variants { get; set; } = new();
        public List<ProductApprovalHistoryDto>? ApprovalHistory { get; set; }
        public List<ProductActivityLogDto>? ActivityLogs { get; set; }
        public List<InventoryMovementDto>? InventoryMovements { get; set; }
    }

    public class ProductApprovalHistoryDto
    {
        public int Id { get; set; }
        public string? FromStatus { get; set; }
        public string ToStatus { get; set; } = string.Empty;
        public string ActorUserId { get; set; } = string.Empty;
        public string? Reason { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class ProductActivityLogDto
    {
        public int Id { get; set; }
        public string Action { get; set; } = string.Empty;
        public string? Summary { get; set; }
        public string ActorUserId { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class InventoryMovementDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string? ProductName { get; set; }
        public string? Sku { get; set; }
        public string VendorId { get; set; } = string.Empty;
        public string TransactionType { get; set; } = string.Empty;
        public int PreviousQuantity { get; set; }
        public int NewQuantity { get; set; }
        public int QuantityChanged { get; set; }
        public string? Reason { get; set; }
        public string? Notes { get; set; }
        public string? ReferenceId { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class TypedInventoryAdjustRequest
    {
        public int ProductId { get; set; }
        /// <summary>Add | Remove | Correct | Return | Reserve | Release</summary>
        public string MovementType { get; set; } = "Add";
        public int Quantity { get; set; }
        public string? Reason { get; set; }
        public string? Notes { get; set; }
        public string? ReferenceId { get; set; }
        public string? RowVersion { get; set; }
    }

    public class RejectProductRequest
    {
        public string Reason { get; set; } = string.Empty;
    }

    public class BulkProductIdsRequest
    {
        public List<int> ProductIds { get; set; } = new();
    }

    public class VendorDashboardSummaryDto
    {
        public int TotalProducts { get; set; }
        public int ActiveProducts { get; set; }
        public int DraftProducts { get; set; }
        public int PendingApproval { get; set; }
        public int RejectedProducts { get; set; }
        public int OutOfStock { get; set; }
        public int LowStock { get; set; }
        public decimal TotalInventoryValue { get; set; }
    }

    public class VendorProductAnalyticsDto
    {
        public VendorDashboardSummaryDto Summary { get; set; } = new();
        public List<StatusCountDto> StatusDistribution { get; set; } = new();
        public List<BestSellerDto> BestSellers { get; set; } = new();
        public List<DayCountDto> ProductsCreatedOverTime { get; set; } = new();
    }

    public class StatusCountDto
    {
        public string Status { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class BestSellerDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int UnitsSold { get; set; }
        public decimal Revenue { get; set; }
    }

    public class DayCountDto
    {
        public string Date { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class VendorDashboardActivityDto
    {
        public List<VendorProductDto> RecentlyCreated { get; set; } = new();
        public List<VendorProductDto> RecentlyUpdated { get; set; } = new();
        public List<VendorProductDto> AwaitingApproval { get; set; } = new();
        public List<InventoryMovementDto> RecentInventoryChanges { get; set; } = new();
    }

    public class CategoryLookupDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Slug { get; set; }
        public int? ParentId { get; set; }
        public int SortOrder { get; set; }
        public List<CategoryLookupDto> Children { get; set; } = new();
    }

    public class BrandLookupDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Slug { get; set; }
    }

    public class UpdateImageMetaRequest
    {
        public bool? IsFeatured { get; set; }
        public string? AltText { get; set; }
        public int? SortOrder { get; set; }
    }

    public class ReorderImagesRequest
    {
        public List<int> ImageIdsInOrder { get; set; } = new();
    }
}
