namespace Upstart.Constants
{
    /// <summary>
    /// Fixed baseline tax + platform fee for marketplace product sales only.
    /// Never applied to mentoring sessions / service bookings.
    /// </summary>
    public static class MarketplaceTax
    {
        /// <summary>Central product tax rate (15%). Change here to adjust all new product orders.</summary>
        public const decimal ProductTaxRate = 0.15m;

        /// <summary>Fixed platform fee (PKR) charged once per marketplace product order.</summary>
        public const decimal PlatformFeeAmount = 200m;

        public static decimal PercentDisplay => ProductTaxRate * 100m;

        public static decimal RoundMoney(decimal amount) => decimal.Round(amount, 2, MidpointRounding.AwayFromZero);

        public static decimal ComputeTax(decimal taxableSubtotal) => RoundMoney(Math.Max(0m, taxableSubtotal) * ProductTaxRate);

        public static decimal ComputePayable(decimal taxableSubtotal) => RoundMoney(Math.Max(0m, taxableSubtotal) + ComputeTax(taxableSubtotal) + PlatformFeeAmount);

        /// <summary>
        /// Marketplace product orders only — requires a product id and must not be a mentoring session.
        /// </summary>
        public static bool Applies(int? productId, string? orderType, int? mentorBookingId)
        {
            if (mentorBookingId is > 0)
            {
                return false;
            }

            if (string.Equals(orderType, OrderTypes.Mentoring, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return productId is > 0;
        }
    }
}
