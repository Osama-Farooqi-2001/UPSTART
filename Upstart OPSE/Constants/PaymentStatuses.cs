namespace Upstart.Constants
{
    /// <summary>
    /// Canonical <c>ORDER_MASTER.PAYMENT_STATUS</c> values.
    /// Order lifecycle (<see cref="OrderStatuses"/>) stays separate; payment status is source of truth for money.
    /// </summary>
    public static class PaymentStatuses
    {
        public const string Pending = "Pending";

        /// <summary>COD — collection at delivery; no proof / no card capture.</summary>
        public const string PendingCollection = "PendingCollection";

        /// <summary>Legacy COD value; treated as <see cref="PendingCollection"/>.</summary>
        public const string CashOnDelivery = "CashOnDelivery";

        /// <summary>IBFT / manual proof uploaded; awaiting vendor or admin decision.</summary>
        public const string PendingVerification = "PendingVerification";

        /// <summary>Stripe Checkout Session created; waiting for Stripe confirmation.</summary>
        public const string CheckoutStarted = "CheckoutStarted";

        public const string Paid = "Paid";
        public const string Rejected = "Rejected";
        public const string Failed = "Failed";
        public const string Declined = "Declined";
        public const string Refunded = "Refunded";

        public static bool IsPaid(string? status) =>
            string.Equals(status, Paid, StringComparison.OrdinalIgnoreCase);

        public static bool IsRejected(string? status) => string.Equals(status, Rejected, StringComparison.OrdinalIgnoreCase);

        public static bool IsCodPending(string? status) => string.Equals(status, PendingCollection, StringComparison.OrdinalIgnoreCase) || string.Equals(status, CashOnDelivery, StringComparison.OrdinalIgnoreCase);

        public static bool IsAwaitingVerification(string? status) => string.Equals(status, PendingVerification, StringComparison.OrdinalIgnoreCase);

        public static bool IsStripeInFlight(string? status) => string.Equals(status, Pending, StringComparison.OrdinalIgnoreCase) || string.Equals(status, CheckoutStarted, StringComparison.OrdinalIgnoreCase);

        public static bool IsTerminalFailure(string? status) => string.Equals(status, Failed, StringComparison.OrdinalIgnoreCase) || string.Equals(status, Declined, StringComparison.OrdinalIgnoreCase);

        public static bool BlocksFulfillment(string? status) => !IsPaid(status) && !IsCodPending(status);
    }
}
