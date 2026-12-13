namespace Upstart.Constants
{
    /// <summary>
    /// Mentor booking lifecycle. Cancelled / Rejected / Expired release the slot
    /// (they are excluded from the filtered unique index UX_PLATFORM_MENTOR_BOOKINGS_ActiveSlot).
    /// </summary>
    public static class MentorBookingStatuses
    {
        /// <summary>Slot held; waiting for the IBFT payment proof / mentor-or-admin payment decision.</summary>
        public const string Pending = "Pending";

        /// <summary>Payment approved; the session is booked.</summary>
        public const string Confirmed = "Confirmed";

        public const string Completed = "Completed";
        public const string Cancelled = "Cancelled";

        /// <summary>Payment proof rejected by the mentor/admin.</summary>
        public const string Rejected = "Rejected";

        /// <summary>Payment hold lapsed without a payment proof.</summary>
        public const string Expired = "Expired";

        public static bool ReleasesSlot(string? status) => string.Equals(status, Cancelled, StringComparison.OrdinalIgnoreCase) || string.Equals(status, Rejected, StringComparison.OrdinalIgnoreCase) || string.Equals(status, Expired, StringComparison.OrdinalIgnoreCase);
    }

    public static class OrderTypes
    {
        /// <summary>Order for a 1-on-1 mentor session (PlatformOrder.MentorBookingId is set).</summary>
        public const string Mentoring = "Mentoring";

        /// <summary>Marketplace product order (taxable at <see cref="MarketplaceTax.ProductTaxRate"/>).</summary>
        public const string Marketplace = "Marketplace";

        /// <summary>Legacy / generic listing order.</summary>
        public const string Listing = "Listing";
    }
}
