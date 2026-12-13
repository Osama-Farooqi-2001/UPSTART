namespace Upstart.Constants
{
    public static class CartRules
    {
        public const string SingleVendorConflictMessage =
            "Your cart already contains products from another vendor. Please complete your current order or clear your cart before adding products from this vendor.";

        public const string MultiVendorCheckoutMessage =
            "Checkout requires all products in your cart to belong to the same vendor. Please remove items from other vendors or clear your cart.";
    }
}
