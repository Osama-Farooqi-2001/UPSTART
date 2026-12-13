namespace Upstart.Constants
{
    public static class InquiryStatuses
    {
        public const string Open = "Open";
        public const string Replied = "Replied";
        public const string Closed = "Closed";
    }

    public static class InquiryCategories
    {
        public const string General = "General";
        public const string BulkOrder = "BulkOrder";
        public const string Pricing = "Pricing";
        public const string Partnership = "Partnership";
        public const string BulkQuote = "BulkQuote";

        public static readonly string[] All =
        {
            General,
            BulkOrder,
            Pricing,
            Partnership,
            BulkQuote
        };
    }

    public static class InquiryLimits
    {
        public const string GuestUserId = "guest";
        public const int SubjectMaxLength = 200;
        public const int MessageMaxLength = 4000;
    }
}
