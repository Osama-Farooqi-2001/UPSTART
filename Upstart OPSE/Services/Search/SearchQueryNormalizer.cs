using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Upstart.Services.Search
{
    public sealed class NormalizedSearchQuery
    {
        public string Raw { get; init; } = string.Empty;
        public string Normalized { get; init; } = string.Empty;
        public IReadOnlyList<string> Tokens { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> ExpandedTokens { get; init; } = Array.Empty<string>();
        public bool HasQuery => Tokens.Count > 0;
    }

    public static class SearchQueryNormalizer
    {
        private static readonly Regex MultiSpace = new(@"\s+", RegexOptions.Compiled);
        private static readonly Dictionary<string, string> SimpleVariants = new(StringComparer.OrdinalIgnoreCase)
        {
            ["headphones"] = "headphone",
            ["headphone"] = "headphones",
            ["laptops"] = "laptop",
            ["laptop"] = "laptops",
            ["mentors"] = "mentor",
            ["mentor"] = "mentors",
            ["vendors"] = "vendor",
            ["vendor"] = "vendors",
            ["services"] = "service",
            ["service"] = "services",
            ["programming"] = "programing",
            ["programing"] = "programming",
            ["wireless"] = "wireles",
            ["bottle"] = "bottles",
            ["bottles"] = "bottle",
            ["bottel"] = "bottle",
            ["bottels"] = "bottles",
            ["jar"] = "jars",
            ["jars"] = "jar",
            ["box"] = "boxes",
            ["boxes"] = "box",
            ["pack"] = "packs",
            ["packs"] = "pack"
        };

        public static NormalizedSearchQuery Normalize(string? raw, int maxTokens = 8)
        {
            var trimmed = (raw ?? string.Empty).Trim();
            if (trimmed.Length == 0)
            {
                return new NormalizedSearchQuery { Raw = raw ?? string.Empty };
            }

            var lowered = trimmed.ToLowerInvariant();
            lowered = MultiSpace.Replace(lowered, " ");
            lowered = RemoveDiacritics(lowered);

            var tokens = lowered
                .Split([' ', '\t', ',', ';', '|', '/', '\\'], StringSplitOptions.RemoveEmptyEntries)
                .Select(t => t.Trim('.', '-', '_', '\'', '"'))
                .Where(t => t.Length > 0)
                .Select(t => t.Length > 64 ? t[..64] : t)
                .Distinct(StringComparer.Ordinal)
                .Take(maxTokens)
                .ToList();

            var expanded = new HashSet<string>(tokens, StringComparer.Ordinal);
            foreach (var token in tokens)
            {
                if (SimpleVariants.TryGetValue(token, out var variant))
                {
                    expanded.Add(variant);
                }

                // Light singular/plural: strip trailing 's' when length allows.
                if (token.Length > 4 && token.EndsWith('s') && !token.EndsWith("ss"))
                {
                    expanded.Add(token[..^1]);
                }
                else if (token.Length > 3 && !token.EndsWith('s'))
                {
                    expanded.Add(token + "s");
                }
            }

            return new NormalizedSearchQuery
            {
                Raw = raw ?? string.Empty,
                Normalized = string.Join(' ', tokens),
                Tokens = tokens,
                ExpandedTokens = expanded.ToList()
            };
        }

        private static string RemoveDiacritics(string text)
        {
            var normalized = text.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(normalized.Length);
            foreach (var c in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(c);
                }
            }

            return sb.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}
