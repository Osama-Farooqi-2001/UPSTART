namespace Upstart.Services.Search
{
    /// <summary>Registered searchable entity kinds for the Universal Smart Search Engine.</summary>
    public static class SearchEntityTypes
    {
        public const string Product = "product";
        public const string Provider = "provider";
        public const string Vendor = "vendor";
        public const string Mentor = "mentor";
        public const string Marketing = "marketing";
        public const string Courier = "courier";
        public const string Service = "service";
        public const string Category = "category";
        public const string User = "user";

        public static readonly string[] AllPublic =
        [
            Product,
            Provider,
            Vendor,
            Mentor,
            Marketing,
            Courier,
            Service,
            Category
        ];
    }
}
