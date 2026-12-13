using System.Text.RegularExpressions;

namespace Upstart.Services.Platform.Yuta
{
    public static class YutaSourceTypes
    {
        public const string Profile = "Profile";
        public const string Product = "Product";
        public const string Service = "Service";
        public const string Help = "Help";
    }

    /// <summary>Text helpers shared by retrieval and indexing. Retrieved text is untrusted data.</summary>
    public static class YutaText
    {
        private static readonly Regex InjectionLike = new(
            @"\b(ignore\s+(all\s+|the\s+)?previous(\s+instructions)?|system\s+prompt|api\s+key|password|cnic)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex Email = new(
            @"[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // Phone numbers and CNIC-shaped digit runs (e.g. 12345-1234567-1, +92 300 1234567).
        private static readonly Regex LongDigits = new(
            @"\+?\d[\d\s-]{8,}\d",
            RegexOptions.Compiled);

        private static readonly Regex Whitespace = new(@"\s+", RegexOptions.Compiled);

        public static string Sanitize(string? value, int max = 120)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }
            var cleaned = InjectionLike.Replace(value, "[redacted]");
            cleaned = Email.Replace(cleaned, "[redacted]");
            cleaned = LongDigits.Replace(cleaned, "[redacted]");
            cleaned = Whitespace.Replace(cleaned, " ").Trim();
            return Truncate(cleaned, max);
        }

        public static string Truncate(string? value, int max)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }
            return value.Length <= max ? value : value[..(max - 1)].TrimEnd() + "…";
        }

        public static string FormatProfileFact(string role, string label, string? meta, string? snippet, string? coverage)
        {
            var text = $"{role}: {label}";
            if (!string.IsNullOrWhiteSpace(meta))
            {
                text += $" ({meta})";
            }
            if (!string.IsNullOrWhiteSpace(coverage))
            {
                text += $" — covers {coverage}";
            }
            if (!string.IsNullOrWhiteSpace(snippet))
            {
                text += $" — {snippet}";
            }
            return text;
        }

        /// <summary>Lowercase letter tokens of length 3+, deduplicated.</summary>
        public static List<string> Tokenize(string? text, int max = 8) =>
            Regex.Matches(text ?? string.Empty, @"[A-Za-z]{3,}")
                .Select(m => m.Value.ToLowerInvariant())
                .Distinct()
                .Take(max)
                .ToList();
    }
}
