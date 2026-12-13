namespace Upstart.Constants
{
    /// <summary>Stock reservation lifecycle for a platform order (ORDER_MASTER.RESERVATION_STATE).</summary>
    public static class OrderReservationStates
    {
        /// <summary>Stock is held in VENDOR_PRODUCTS.RESERVED_QUANTITY for this order.</summary>
        public const string Reserved = "Reserved";

        /// <summary>Payment approved: CURRENT_QUANTITY was deducted and the hold cleared.</summary>
        public const string Committed = "Committed";

        /// <summary>Hold released (reject, cancel or expiry). Stock must be revalidated before approving.</summary>
        public const string Released = "Released";
    }

    public static class OrderStatuses
    {
        public const string Draft = "Draft";
        public const string Pending = "Pending";

        /// <summary>Payment confirmed (card / IBFT) — order may proceed toward fulfillment.</summary>
        public const string Processing = "Processing";

        /// <summary>Legacy paid marker; treated as processing-ready.</summary>
        public const string Paid = "Paid";

        /// <summary>Vendor/admin marked the order as out for delivery.</summary>
        public const string OutForDelivery = "OutForDelivery";

        /// <summary>Buyer confirmed receipt.</summary>
        public const string Completed = "Completed";

        public const string Cancelled = "Cancelled";
        public const string Expired = "Expired";
    }

    /// <summary>Canonical <c>ORDER_MASTER.FULFILLMENT_STATUS</c> values.</summary>
    public static class FulfillmentStatuses
    {
        public const string Pending = "Pending";
        public const string Ready = "Ready";
        public const string OutForDelivery = "OutForDelivery";
        public const string Delivered = "Delivered";
    }
}

