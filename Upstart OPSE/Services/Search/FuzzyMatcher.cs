namespace Upstart.Services.Search
{
    /// <summary>Damerau–Levenshtein distance and similarity helpers for typo-tolerant matching.</summary>
    public static class FuzzyMatcher
    {
        public static int DamerauLevenshtein(string? a, string? b)
        {
            a ??= string.Empty;
            b ??= string.Empty;
            var n = a.Length;
            var m = b.Length;
            if (n == 0)
            {
                return m;
            }

            if (m == 0)
            {
                return n;
            }

            var d = new int[n + 1, m + 1];
            for (var i = 0; i <= n; i++)
            {
                d[i, 0] = i;
            }

            for (var j = 0; j <= m; j++)
            {
                d[0, j] = j;
            }

            for (var i = 1; i <= n; i++)
            {
                for (var j = 1; j <= m; j++)
                {
                    var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                    d[i, j] = Math.Min(
                        Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                        d[i - 1, j - 1] + cost);

                    if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                    {
                        d[i, j] = Math.Min(d[i, j], d[i - 2, j - 2] + cost);
                    }
                }
            }

            return d[n, m];
        }

        /// <summary>0..1 similarity (1 = identical).</summary>
        public static double Similarity(string? a, string? b)
        {
            a = (a ?? string.Empty).ToLowerInvariant();
            b = (b ?? string.Empty).ToLowerInvariant();
            if (a.Length == 0 && b.Length == 0)
            {
                return 1;
            }

            var max = Math.Max(a.Length, b.Length);
            if (max == 0)
            {
                return 1;
            }

            var distance = DamerauLevenshtein(a, b);
            return 1.0 - (double)distance / max;
        }

        public static bool IsFuzzyMatch(string? candidate, string token, int maxDistance)
        {
            if (string.IsNullOrWhiteSpace(candidate) || string.IsNullOrWhiteSpace(token))
            {
                return false;
            }

            candidate = candidate.ToLowerInvariant();
            token = token.ToLowerInvariant();

            if (candidate.Contains(token, StringComparison.Ordinal))
            {
                return true;
            }

            // Compare against whole string and each whitespace token.
            var parts = candidate.Split([' ', '-', '_', '/', ','], StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in parts.Prepend(candidate))
            {
                // Scale allowance with token length so "Headfone"≈"Headphones" still matches.
                var allowed = Math.Max(
                    maxDistance,
                    Math.Max(1, token.Length / 3));
                if (Math.Abs(part.Length - token.Length) > allowed + 2)
                {
                    continue;
                }

                if (DamerauLevenshtein(part, token) <= allowed)
                {
                    return true;
                }

                if (Similarity(part, token) >= 0.68)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Best similarity of token against candidate words.</summary>
        public static double BestTokenSimilarity(string? candidate, string token)
        {
            if (string.IsNullOrWhiteSpace(candidate) || string.IsNullOrWhiteSpace(token))
            {
                return 0;
            }

            candidate = candidate.ToLowerInvariant();
            token = token.ToLowerInvariant();
            if (candidate.Contains(token, StringComparison.Ordinal))
            {
                return 1;
            }

            var best = Similarity(candidate, token);
            foreach (var part in candidate.Split([' ', '-', '_', '/', ','], StringSplitOptions.RemoveEmptyEntries))
            {
                best = Math.Max(best, Similarity(part, token));
            }

            return best;
        }
    }
}
