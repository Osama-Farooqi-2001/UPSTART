namespace Upstart.Constants
{
    /// <summary>
    /// Standard units of measure for marketplace products. Vendors pick from this list
    /// (stored in VENDOR_PRODUCTS.UNIT_OF_MEASURE) instead of typing free text.
    /// </summary>
    public static class ProductUnits
    {
        public static readonly IReadOnlyList<string> All =
        [
            "Piece", "Pack", "Set", "Pair", "Box", "Dozen", "Bottle", "ml", "L", "kg",
            "g", "lb", "Packet", "Jar", "Can", "Unit", "Meter", "cm", "Roll", "Bundle"
        ];

        private static readonly Dictionary<string, string> Canonical = All.ToDictionary(u => u, u => u, StringComparer.OrdinalIgnoreCase);

        /// <summary>Legacy free-text values that map cleanly to a standard unit.</summary>
        private static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase)
        {
            ["pc"] = "Piece",
            ["pcs"] = "Piece",
            ["piece(s)"] = "Piece",
            ["pieces"] = "Piece",
            ["pkt"] = "Packet",
            ["packets"] = "Packet",
            ["packs"] = "Pack",
            ["sets"] = "Set",
            ["pairs"] = "Pair",
            ["boxes"] = "Box",
            ["dozens"] = "Dozen",
            ["bottles"] = "Bottle",
            ["liter"] = "L",
            ["litre"] = "L",
            ["liters"] = "L",
            ["litres"] = "L",
            ["kgs"] = "kg",
            ["kilogram"] = "kg",
            ["kilograms"] = "kg",
            ["gram"] = "g",
            ["grams"] = "g",
            ["gm"] = "g",
            ["lbs"] = "lb",
            ["pound"] = "lb",
            ["pounds"] = "lb",
            ["jars"] = "Jar",
            ["cans"] = "Can",
            ["units"] = "Unit",
            ["m"] = "Meter",
            ["meters"] = "Meter",
            ["metre"] = "Meter",
            ["metres"] = "Meter",
            ["rolls"] = "Roll",
            ["bundles"] = "Bundle"
        };

        /// <summary>
        /// Returns the canonical unit name, or null when empty. Throws when the value is not a standard unit.
        /// </summary>
        public static string? NormalizeOrThrow(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var trimmed = value.Trim();
            
            if (Canonical.TryGetValue(trimmed, out var unit) || Aliases.TryGetValue(trimmed, out unit))
            {
                return unit;
            }

            throw new InvalidOperationException($"Unit of measure '{trimmed}' is not supported. Choose one of: {string.Join(", ", All)}.");
        }
    }
}
