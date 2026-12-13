using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Upstart.Constants;

namespace Upstart.Entities
{
    /// <summary>
    /// Marketplace inventory row mapped to VENDOR_PRODUCTS.
    /// </summary>
    [Table("VENDOR_PRODUCTS")]
    public class MarketplaceItem
    {
        [Key]
        [Column("ID")]
        public int Id { get; set; }

        [Column("VENDOR_ID")]
        [MaxLength(450)]
        public string VendorId { get; set; } = string.Empty;

        [Column("NAME")]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [Column("SLUG")]
        [MaxLength(220)]
        public string? Slug { get; set; }

        [Column("SKU")]
        [MaxLength(50)]
        public string? Sku { get; set; }

        [Column("CATEGORY_ID")]
        public int? CategoryId { get; set; }

        [Column("SUBCATEGORY_ID")]
        public int? SubcategoryId { get; set; }

        [Column("BRAND_ID")]
        public int? BrandId { get; set; }

        [Column("SHORT_DESCRIPTION")]
        [MaxLength(500)]
        public string? ShortDescription { get; set; }

        [Column("DESCRIPTION")]
        [MaxLength(4000)]
        public string? Description { get; set; }

        [Column("PRODUCT_TYPE")]
        [MaxLength(30)]
        public string ProductType { get; set; } = "Simple";

        [Column("BARCODE")]
        [MaxLength(64)]
        public string? Barcode { get; set; }

        [Column("TAGS")]
        [MaxLength(500)]
        public string? Tags { get; set; }

        [Column("SEARCH_KEYWORDS")]
        [MaxLength(500)]
        public string? SearchKeywords { get; set; }

        [Column("PRICE", TypeName = "decimal(12,2)")]
        public decimal Price { get; set; }

        [Column("SALE_PRICE", TypeName = "decimal(12,2)")]
        public decimal? SalePrice { get; set; }

        [Column("COST_PRICE", TypeName = "decimal(12,2)")]
        public decimal? CostPrice { get; set; }

        [Column("WHOLESALE_PRICE", TypeName = "decimal(12,2)")]
        public decimal? WholesalePrice { get; set; }

        [Column("CURRENCY")]
        [MaxLength(3)]
        public string Currency { get; set; } = "PKR";

        [Column("TAX_RATE", TypeName = "decimal(5,2)")]
        public decimal? TaxRate { get; set; }

        [Column("SALE_START_AT")]
        public DateTime? SaleStartAt { get; set; }

        [Column("SALE_END_AT")]
        public DateTime? SaleEndAt { get; set; }

        [Column("QUANTITY")]
        public int CurrentQuantity { get; set; }

        [Column("INITIAL_QUANTITY")]
        public int InitialQuantity { get; set; } = 100;

        [Column("RESERVED_QUANTITY")]
        public int ReservedQuantity { get; set; }

        [Column("STOCK_THRESHOLD")]
        public int StockThreshold { get; set; } = InventoryDefaults.LowStockThreshold;

        [Column("ALLOW_BACKORDERS")]
        public bool AllowBackorders { get; set; }

        [Column("MANAGE_STOCK")]
        public bool ManageStock { get; set; } = true;

        [Column("IS_BEST_SELLER")]
        public bool IsBestSeller { get; set; }

        /// <summary>UTC time the product was appointed as Best Seller (used for the weekly max-3 rule).</summary>
        [Column("BEST_SELLER_SET_AT")]
        public DateTime? BestSellerSetAt { get; set; }

        [Column("STATUS")]
        [MaxLength(20)]
        public string Status { get; set; } = ProductStatuses.Draft;

        [Column("APPROVAL_STATUS")]
        [MaxLength(30)]
        public string ApprovalStatus { get; set; } = ProductStatuses.Draft;

        [Column("REJECTION_REASON")]
        [MaxLength(1000)]
        public string? RejectionReason { get; set; }

        [Column("PUBLISHED_AT")]
        public DateTime? PublishedAt { get; set; }

        [Column("CREATED_AT")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Column("UPDATED_AT")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [Column("UNIT_OF_MEASURE")]
        [MaxLength(30)]
        public string? UnitOfMeasure { get; set; }

        [Column("IS_ACTIVE")]
        public bool IsActive { get; set; } = true;

        [Column("ADMIN_HIDDEN_AT")]
        public DateTime? AdminHiddenAt { get; set; }

        [Column("ADMIN_HIDDEN_BY")]
        [MaxLength(256)]
        public string? AdminHiddenBy { get; set; }

        [Column("ADMIN_HIDDEN_REASON")]
        [MaxLength(1000)]
        public string? AdminHiddenReason { get; set; }

        [Column("WEIGHT", TypeName = "decimal(12,3)")]
        public decimal? Weight { get; set; }

        [Column("WEIGHT_UNIT")]
        [MaxLength(10)]
        public string? WeightUnit { get; set; }

        [Column("LENGTH", TypeName = "decimal(12,3)")]
        public decimal? Length { get; set; }

        [Column("WIDTH", TypeName = "decimal(12,3)")]
        public decimal? Width { get; set; }

        [Column("HEIGHT", TypeName = "decimal(12,3)")]
        public decimal? Height { get; set; }

        [Column("DIMENSION_UNIT")]
        [MaxLength(10)]
        public string? DimensionUnit { get; set; }

        [Column("SHIPPING_REQUIRED")]
        public bool ShippingRequired { get; set; } = true;

        [Column("FREE_SHIPPING")]
        public bool FreeShipping { get; set; }

        [Column("SHIPPING_CLASS")]
        [MaxLength(50)]
        public string? ShippingClass { get; set; }

        [Column("PROCESSING_TIME_DAYS")]
        public int? ProcessingTimeDays { get; set; }

        [Column("SEO_TITLE")]
        [MaxLength(200)]
        public string? SeoTitle { get; set; }

        [Column("SEO_DESCRIPTION")]
        [MaxLength(500)]
        public string? SeoDescription { get; set; }

        [Column("SEO_KEYWORDS")]
        [MaxLength(500)]
        public string? SeoKeywords { get; set; }

        [Column("CANONICAL_URL")]
        [MaxLength(500)]
        public string? CanonicalUrl { get; set; }

        [Column("SPECIFICATIONS_JSON")]
        public string? SpecificationsJson { get; set; }

        [Timestamp]
        [Column("ROW_VERSION")]
        public byte[]? RowVersion { get; set; }

        public ICollection<InventoryImage> Images { get; set; } = new List<InventoryImage>();
        public ICollection<InventoryTransaction> Transactions { get; set; } = new List<InventoryTransaction>();
        public ICollection<ProductApprovalHistory> ApprovalHistory { get; set; } = new List<ProductApprovalHistory>();
        public ICollection<ProductActivityLog> ActivityLogs { get; set; } = new List<ProductActivityLog>();
        public ICollection<ProductVariant> Variants { get; set; } = new List<ProductVariant>();

        [ForeignKey(nameof(CategoryId))]
        public MarketplaceProductCategory? Category { get; set; }

        [ForeignKey(nameof(SubcategoryId))]
        public MarketplaceProductCategory? Subcategory { get; set; }

        [ForeignKey(nameof(BrandId))]
        public MarketplaceBrand? Brand { get; set; }

        [NotMapped]
        public int AvailableQuantity => Math.Max(0, CurrentQuantity - ReservedQuantity);

        /// <summary>Sale price when a valid sale window is active, otherwise the regular price.</summary>
        [NotMapped]
        public decimal EffectivePrice
        {
            get
            {
                var now = DateTime.UtcNow;
                return SalePrice is > 0
                       && (SaleStartAt == null || SaleStartAt <= now)
                       && (SaleEndAt == null || SaleEndAt >= now)
                    ? SalePrice.Value
                    : Price;
            }
        }

        [NotMapped]
        /// <summary>True when managed stock is above zero but at/below the low-stock threshold (not out of stock).</summary>
        public bool IsLowStock =>
            ManageStock
            && AvailableQuantity > 0
            && AvailableQuantity <= (StockThreshold > 0 ? StockThreshold : InventoryDefaults.LowStockThreshold);

        [NotMapped]
        public bool IsOutOfStock => ManageStock && AvailableQuantity <= 0;

        [NotMapped]
        public string InventoryStatusLabel =>
            InventoryDefaults.InventoryStatus(
                AvailableQuantity,
                ManageStock,
                StockThreshold > 0 ? StockThreshold : InventoryDefaults.LowStockThreshold);

        [NotMapped]
        public decimal? DiscountPercent =>
            Price > 0 && SalePrice is > 0 && SalePrice < Price
                ? Math.Round((Price - SalePrice.Value) / Price * 100m, 2)
                : null;
    }
}
