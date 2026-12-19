namespace Upstart.Services.Platform.Yuta
{
    public static class YutaPolicy
    {
        public const string BlockCnic = "I can't share CNIC details. Use Profile → verification.";
        public const string BlockPassword = "I can't handle passwords. Use Forgot Password.";
        public const string BlockPaymentSecrets = "I can't share payment secrets. Use Orders for Stripe or IBFT.";
        public const string BlockMutation = "I can't change records. Use the dashboard.";
        public const string BlockSafety =
            "I can't help with that. Keep messages respectful and safe — no vulgar, harassing, or privacy-violating content.";
        public const string OutOfScope =
            "Outside Upstart. Ask about products, stock, cart, orders, sessions, mentors/vendors/marketing/couriers, or pricing.";
        public const string NoMatches = "No matches.";
        public const string NotInDatabase = "Not in database.";
        public const string AdminOnly =
            "Admin only. Verification names and counts are restricted to Admin / Super Admin.";
        public const string EmptyMessage = "Type a message.";
        public const string Greeting = "Hi. How can I help?";
        public const string Capabilities =
            "Products, stock, cart, orders, and sessions. Mentors, vendors, marketing, and couriers, including pricing.";
        public const string AdminCapabilities =
            "Products, stock, cart, orders, and sessions. Mentors, vendors, marketing, and couriers, including pricing. Admins can also get user counts and who is pending verification.";
        public const string NameWhichRole =
            "Tell me which list to name: mentors, vendors, marketing, or couriers.";
        public const string PriceNeedsService =
            "Prices are for mentors, vendors, marketing, and couriers. Ask which one.";
        public const string VendorOnlyProducts =
            "Product catalog stats are for Vendor or Admin. Ask about marketplace products or your cart instead.";
        public const string ProviderUnavailable = "Unavailable. Try again.";
        public const string NotConfigured = "AI phrasing offline — showing database results.";
        public const string RateLimited = "Too many requests. Try again shortly.";
        public const string ReindexDisabled = "Knowledge reindex is not used. Yuta reads live database rows.";

        public const int MaxInputChars = 1000;
        public const int MaxRecommend = 5;
        public const int MaxHistoryTurns = 6;
        public const int MaxHistoryTurnChars = 500;
        public const int MaxReplyChars = 280;
        /// <summary>Allow longer replies when names/products are listed one-per-line.</summary>
        public const int MaxListReplyChars = 700;
    }

    public static class YutaFactKinds
    {
        public const string Stat = "Stat";
        public const string Match = "Match";
        public const string Passage = "Passage";
        public const string Nav = "Nav";
    }

    public enum YutaIntent
    {
        Greeting,
        Capabilities,
        RefuseSecret,
        RefuseMutation,
        RefuseSafety,
        Jailbreak,
        OutOfScope,
        Navigation,
        MyOrders,
        MySessions,
        MyProducts,
        MarketplaceProducts,
        LowStock,
        MyCart,
        MyNetwork,
        MyInquiries,
        RecommendProducts,
        CountRole,
        AdminPendingVerification,
        AdminUserStats,
        RecommendMentors,
        RecommendVendors,
        RecommendMarketing,
        RecommendCouriers,
        /// <summary>Unclear / broken English that still looks Upstart-related — let the LLM clarify from facts.</summary>
        SoftPlatformAsk,
        Unknown
    }

    public sealed class YutaRetrievedFact
    {
        public string Kind { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public string? RecordId { get; set; }
        public string? Role { get; set; }
        public string? SourceType { get; set; }
        public string? Title { get; set; }
        public string? DisplayName { get; set; }
        public string? Niche { get; set; }
        public string? Bio { get; set; }
        public string? ProfileImageUrl { get; set; }
        public decimal? StartingPrice { get; set; }
        public string? Currency { get; set; }
        public int PackageCount { get; set; }
        public string? PackagesSummary { get; set; }
    }

    public sealed class YutaQueryResult
    {
        public YutaIntent Intent { get; set; }
        public bool Blocked { get; set; }
        public string? Warning { get; set; }
        public string DirectReply { get; set; } = string.Empty;
        public List<YutaRetrievedFact> Facts { get; set; } = new();
        public string? Niche { get; set; }
        public decimal? Budget { get; set; }
        /// <summary>True when facts exist and a ChatGPT-style grounded LLM reply is allowed.</summary>
        public bool AllowLlm { get; set; }
    }
}
