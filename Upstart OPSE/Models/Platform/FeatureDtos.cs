namespace Upstart.Models.Platform
{
    public class CreateMarketplaceItemRequest
    {
        public string Name { get; set; } = string.Empty;
        public string? Sku { get; set; }
        public int? CategoryId { get; set; }
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public decimal? WholesalePrice { get; set; }
        public int InitialQuantity { get; set; } = 100;
        public int CurrentQuantity { get; set; } = 100;
        public string? UnitOfMeasure { get; set; }
        public bool IsBestSeller { get; set; }
        public List<string>? ImageUrls { get; set; }
    }

    public class UpdateMarketplaceItemRequest
    {
        public string Name { get; set; } = string.Empty;
        public string? Sku { get; set; }
        public int? CategoryId { get; set; }
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public decimal? WholesalePrice { get; set; }
        public string? UnitOfMeasure { get; set; }
        public bool? IsBestSeller { get; set; }
        public bool? IsActive { get; set; }
        public string? Status { get; set; }
        public List<string>? ImageUrls { get; set; }
    }

    public class AdjustInventoryRequest
    {
        public int QuantityDelta { get; set; }
        public string TransactionType { get; set; } = "Adjust";
        public string? Notes { get; set; }
    }

    public class CreateOrderRequest
    {
        /// <summary>
        /// Optional when <see cref="ProductId"/> is set — OrderService resolves the vendor from the product.
        /// </summary>
        public string? ProviderUserId { get; set; }
        public string ProviderRole { get; set; } = string.Empty;
        public int ListingId { get; set; }
        public string ListingTitle { get; set; } = string.Empty;
        public string? ListingDescription { get; set; }
        public decimal UnitPrice { get; set; }
        public string? PriceUnit { get; set; }
        public int Quantity { get; set; } = 1;
        /// <summary>COD | IBFT | Stripe | ManualProof (legacy → IBFT).</summary>
        public string PaymentMethod { get; set; } = "IBFT";
        public string OrderType { get; set; } = "Listing";
        /// <summary>Optional. Use "Draft" for cart/checkout drafts; otherwise Pending.</summary>
        public string? Status { get; set; }
        public string? ShippingAddress { get; set; }
        public string? Notes { get; set; }
        public int? ProductId { get; set; }
        public string? SuccessUrl { get; set; }
        public string? CancelUrl { get; set; }
    }

    public class CartItemDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public string? ImageUrl { get; set; }
        public int Quantity { get; set; }
        public int AvailableQuantity { get; set; }
        public decimal LineTotal { get; set; }
        public bool IsPurchasable { get; set; }
        public string VendorId { get; set; } = string.Empty;
        public string? VendorName { get; set; }
        public string? UnitOfMeasure { get; set; }
        /// <summary>Explains why the line cannot be bought as-is (out of stock, quantity above stock, hidden...).</summary>
        public string? StockMessage { get; set; }
    }

    public class CartDto
    {
        public List<CartItemDto> Items { get; set; } = new();
        public decimal GrandTotal { get; set; }
        public int ItemCount { get; set; }
        /// <summary>Single vendor locked to this cart; null when empty.</summary>
        public string? VendorId { get; set; }
        public string? VendorName { get; set; }
        public bool IsSingleVendor { get; set; } = true;
    }

    public class CartAddOrUpdateRequest
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; } = 1;

        /// <summary>When true, Quantity is added to the quantity already in the cart instead of replacing it.</summary>
        public bool Increment { get; set; }
    }

    public class CartCheckoutRequest
    {
        public string? ShippingAddress { get; set; }
    }

    public class CartCheckoutResultDto
    {
        public List<OrderListItemDto> Orders { get; set; } = new();
        public int OrderCount { get; set; }
    }

    public class CancelOrderRequest
    {
        public string Reason { get; set; } = string.Empty;
    }

    public class VerifyPaymentRequest
    {
        public bool Approved { get; set; }
        public string? AdminComment { get; set; }
    }

    public class SendMessageRequest
    {
        public string Content { get; set; } = string.Empty;
    }

    public class StartConversationRequest
    {
        public string OtherUserId { get; set; } = string.Empty;
        public string? InitialMessage { get; set; }
    }

    public class YutaChatRequest
    {
        public string Message { get; set; } = string.Empty;

        /// <summary>Ignored. Role is resolved server-side from auth.</summary>
        public string? RoleContext { get; set; }

        /// <summary>Recent turns (oldest first). Server keeps only the last few and trims each turn.</summary>
        public List<YutaChatTurn>? History { get; set; }
    }

    public class YutaChatTurn
    {
        /// <summary>"user" or "assistant". Anything else is dropped.</summary>
        public string Role { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
    }

    public class YutaChatResponse
    {
        public bool Blocked { get; set; }
        public string? Warning { get; set; }
        public string Reply { get; set; } = string.Empty;
        public string? Intent { get; set; }
        public string? RoleUsed { get; set; }
        public List<object>? Matches { get; set; }
        public List<YutaSourceDto>? Sources { get; set; }

        /// <summary>True when the reply was generated by the LLM from retrieved facts.</summary>
        public bool UsedLlm { get; set; }

        /// <summary>True when facts existed but the LLM was unavailable, so a deterministic fallback was returned.</summary>
        public bool Degraded { get; set; }
    }

    public class YutaSourceDto
    {
        public string Kind { get; set; } = string.Empty;
        public string? Role { get; set; }
        public string? RecordId { get; set; }
        public string? SourceType { get; set; }
        public string? Title { get; set; }
        public string? Summary { get; set; }
    }

    public class YutaReindexResponse
    {
        public int ChunksTotal { get; set; }
        public int ChunksAdded { get; set; }
        public int ChunksUpdated { get; set; }
        public int ChunksRemoved { get; set; }
        public int ChunksEmbedded { get; set; }
        public bool EmbeddingsEnabled { get; set; }
    }

    public class OrderListItemDto
    {
        public int OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public string ListingTitle { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        /// <summary>Pre-tax merchandise total (marketplace). Same as TotalAmount when tax does not apply.</summary>
        public decimal SubtotalAmount { get; set; }
        /// <summary>Applied tax rate snapshot (0 when none).</summary>
        public decimal TaxRate { get; set; }
        /// <summary>Tax amount included in TotalAmount.</summary>
        public decimal TaxAmount { get; set; }
        /// <summary>Platform fee included in TotalAmount (marketplace products).</summary>
        public decimal PlatformFeeAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? PaymentStatus { get; set; }
        public string PaymentStatusColor { get; set; } = "Neutral";
        public string PaymentMethod { get; set; } = string.Empty;
        public string? InvoiceUrl { get; set; }
        public string? InvoiceNumber { get; set; }
        public DateTime CreatedDate { get; set; }
        public bool IsCancelled { get; set; }
        public string BuyerUserId { get; set; } = string.Empty;
        public string BuyerName { get; set; } = string.Empty;
        public string? BuyerEmail { get; set; }
        public string ProviderUserId { get; set; } = string.Empty;
        public string ProviderName { get; set; } = string.Empty;
        public string OrderType { get; set; } = "Listing";

        /// <summary>Set for mentoring-session orders (see <c>PlatformOrder.MentorBookingId</c>).</summary>
        public int? MentorBookingId { get; set; }
        public string? ReservationState { get; set; }
        public DateTime? ReservationExpiresAt { get; set; }
        public string? ShippingAddress { get; set; }
        public string? FulfillmentStatus { get; set; }
        public DateTime? PaymentVerifiedAt { get; set; }
        public bool IsOutForDelivery { get; set; }
        public DateTime? OutForDeliveryAt { get; set; }
        public string? OutForDeliveryByUserId { get; set; }
        public bool IsReceived { get; set; }
        public DateTime? ReceivedAt { get; set; }
        public string? ReceivedByUserId { get; set; }
        public string? StripePaymentIntentId { get; set; }
        public string? StripeCheckoutSessionId { get; set; }
        /// <summary>Latest proof rejection comment (visible to the buyer).</summary>
        public string? PaymentRejectionReason { get; set; }
        public List<object> LineItems { get; set; } = new();
        public List<object> PaymentProofs { get; set; } = new();
    }

    public class ConversationListItemDto
    {
        public int Id { get; set; }
        public string OtherUserId { get; set; } = string.Empty;
        public string OtherDisplayName { get; set; } = string.Empty;
        public string? OtherRole { get; set; }
        public string? Title { get; set; }
        public bool IsPinned { get; set; }
        public bool IsSupportThread { get; set; }
        /// <summary>True when an admin is viewing a user's thread with the Upstart Support account.</summary>
        public bool ViewedAsSupport { get; set; }
        public DateTime? LastMessageAt { get; set; }
        public string? LastMessagePreview { get; set; }
        public int UnreadCount { get; set; }
        public bool HasUnreadOverOneHour { get; set; }
    }

    public class MarketplaceItemDto
    {
        public int Id { get; set; }
        public string VendorId { get; set; } = string.Empty;
        public string? VendorName { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Sku { get; set; }
        public string? ShortDescription { get; set; }
        public string? Description { get; set; }
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public int? SubcategoryId { get; set; }
        public string? SubcategoryName { get; set; }
        public string? BrandName { get; set; }
        public decimal Price { get; set; }
        public decimal? SalePrice { get; set; }
        public decimal EffectivePrice { get; set; }
        public decimal? DiscountPercent { get; set; }
        public decimal? WholesalePrice { get; set; }
        public string Currency { get; set; } = "PKR";
        public string? UnitOfMeasure { get; set; }
        public int InitialQuantity { get; set; }
        public int CurrentQuantity { get; set; }
        /// <summary>Quantity a buyer can still add (current minus reserved). Null when stock is not limited.</summary>
        public int? AvailableQuantity { get; set; }
        public bool ManageStock { get; set; }
        public bool AllowBackorders { get; set; }
        public bool InStock { get; set; }
        public bool IsLowStock { get; set; }
        public bool IsOutOfStock { get; set; }
        public string InventoryStatus { get; set; } = "In Stock";
        public bool IsBestSeller { get; set; }
        /// <summary>Units sold across paid orders — used to rank best sellers.</summary>
        public int SoldQuantity { get; set; }
        public bool IsActive { get; set; }
        public string Status { get; set; } = string.Empty;
        public string ApprovalStatus { get; set; } = string.Empty;
        public List<string> ImageUrls { get; set; } = new();
        public List<MarketplaceItemImageDto> Images { get; set; } = new();
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class MarketplaceItemImageDto
    {
        public int Id { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public bool IsFeatured { get; set; }
        public int SortOrder { get; set; }
        public string? AltText { get; set; }
    }

    /// <summary>Public marketplace browse query. All filtering and sorting is applied server side.</summary>
    public class MarketplaceBrowseQuery
    {
        /// <summary>Matches name, short description, description, SKU, tags, search keywords, category, brand.</summary>
        public string? Search { get; set; }

        /// <summary>newest | oldest | price_asc | price_desc | relevant | bestsellers | name</summary>
        public string? Sort { get; set; }

        /// <summary>Filters on a category (children of a parent category are included).</summary>
        public int? CategoryId { get; set; }

        public bool LowStockOnly { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 200;
    }

    public class MarketplaceBrowseResultDto
    {
        public int Count { get; set; }
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public List<MarketplaceItemDto> Items { get; set; } = new();
    }

    public class MarketplaceCategoryDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int? ParentId { get; set; }
        public int ProductCount { get; set; }
    }

    public class RunningTotalRowDto
    {
        public int TransactionId { get; set; }
        public int ProductId { get; set; }
        public DateTime CreatedAt { get; set; }
        public decimal LineValue { get; set; }
        public decimal RunningTotal { get; set; }
    }

    public class StripeSettings
    {
        /// <summary>Prefer env STRIPE_SECRET_KEY. Must be sk_test_ when RequireTestMode is true.</summary>
        public string SecretKey { get; set; } = string.Empty;
        /// <summary>Prefer env STRIPE_PUBLISHABLE_KEY (pk_test_). Safe to expose to the browser.</summary>
        public string PublishableKey { get; set; } = string.Empty;
        /// <summary>Prefer env STRIPE_WEBHOOK_SECRET (whsec_…). Required for signed webhooks.</summary>
        public string WebhookSecret { get; set; } = string.Empty;
        public string Currency { get; set; } = "pkr";
        public string SuccessUrl { get; set; } = "http://localhost:5173/dashboard?view=orders&payment=success";
        public string CancelUrl { get; set; } = "http://localhost:5173/dashboard?view=orders&payment=cancelled";

        /// <summary>Reject live sk_live_/pk_live_ keys (FYP sandbox default).</summary>
        public bool RequireTestMode { get; set; } = true;

        /// <summary>Fail closed if WebhookSecret is missing outside Development.</summary>
        public bool RequireWebhookInProduction { get; set; } = true;

        /// <summary>Hosts allowed in success/cancel URLs (open-redirect protection).</summary>
        public string[] AllowedReturnUrlHosts { get; set; } =
        {
            "localhost",
            "127.0.0.1"
        };

        /// <summary>Return URLs must stay under /dashboard.</summary>
        public bool RequireDashboardReturnPath { get; set; } = true;

        /// <summary>Checkout Session lifetime in minutes (Stripe max 24h).</summary>
        public int CheckoutExpiresMinutes { get; set; } = 30;
    }

    public class StripeCheckoutRequest
    {
        public string? SuccessUrl { get; set; }
        public string? CancelUrl { get; set; }
    }

    public class OpenRouterSettings
    {
        /// <summary>Prefer env OPENROUTER_API_KEY. Do not commit real keys.</summary>
        public string ApiKey { get; set; } = string.Empty;
        public string Model { get; set; } = "openai/gpt-4o-mini";
        public string BaseUrl { get; set; } = "https://openrouter.ai/api/v1";
        public string SiteUrl { get; set; } = "http://localhost:5173";
        public string AppName { get; set; } = "Upstart Yuta";
        public int MaxTokens { get; set; } = 100;
        public int TimeoutSeconds { get; set; } = 60;

        /// <summary>OpenRouter embeddings model used for the Yuta knowledge index.</summary>
        public string EmbeddingModel { get; set; } = "openai/text-embedding-3-small";

        /// <summary>Minimum cosine similarity for a chunk to count as a semantic hit.</summary>
        public double MinSimilarity { get; set; } = 0.30;

        /// <summary>Background refresh interval for the knowledge index. 0 disables the worker.</summary>
        public int ReindexIntervalMinutes { get; set; } = 30;
    }
}
