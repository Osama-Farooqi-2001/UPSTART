namespace Upstart.Constants
{
    public static class InventoryDefaults
    {
        /// <summary>Fixed low-stock threshold for the current FYP implementation.</summary>
        public const int LowStockThreshold = 10;

        public static string InventoryStatus(int availableOrCurrent, bool manageStock, int threshold = LowStockThreshold)
        {
            if (!manageStock)
            {
                return "In Stock";
            }

            if (availableOrCurrent <= 0)
            {
                return "Out of Stock";
            }

            if (availableOrCurrent <= threshold)
            {
                return "Low Stock";
            }

            return "In Stock";
        }
    }
}
