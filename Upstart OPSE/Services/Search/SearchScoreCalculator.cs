namespace Upstart.Services.Search
{
    public static class SearchScoreCalculator
    {
        public static ScoredSearchHit? Score(SearchableDocument doc, NormalizedSearchQuery query, SearchWeights weights, int minFuzzyQueryLength)
        {
            if (!query.HasQuery)
            {
                var baseScore = (doc.IsBestSeller ? weights.BestSellerBonus / 2 : 0)
                                + (doc.IsAvailable ? weights.InStockBonus : 0);
                return new ScoredSearchHit
                {
                    Document = doc,
                    Score = Math.Max(1, baseScore),
                    MatchReasons = Array.Empty<string>()
                };
            }

            var score = 0;
            var reasons = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var phrase = query.Normalized;
            var title = (doc.Title ?? string.Empty).ToLowerInvariant();

            if (title == phrase)
            {
                score += weights.ExactTitle;
                reasons.Add("exact-title");
            }
            else if (title.StartsWith(phrase, StringComparison.Ordinal))
            {
                score += weights.StartsWithTitle;
                reasons.Add("title-prefix");
            }
            else if (title.Contains(phrase, StringComparison.Ordinal))
            {
                score += weights.ContainsTitle;
                reasons.Add("title-contains");
            }

            foreach (var token in query.ExpandedTokens)
            {
                foreach (var (field, value, role) in doc.EnumerateFields())
                {
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        continue;
                    }

                    var hay = value.ToLowerInvariant();
                    var weight = RoleWeight(role, weights);
                    // City / coverage matches should surface even for short place names.
                    var isLocation = field.Equals("location", StringComparison.OrdinalIgnoreCase);
                    if (isLocation)
                    {
                        weight = Math.Max(weight, weights.KeywordTag);
                    }

                    if (hay == token || (isLocation && TokenEqualsAnyCsvPart(hay, token)))
                    {
                        score += isLocation ? weights.KeywordTag + 10 : weight;
                        reasons.Add(isLocation ? "city" : field);
                    }
                    else if (hay.StartsWith(token, StringComparison.Ordinal) || hay.Contains(token, StringComparison.Ordinal))
                    {
                        score += isLocation
                            ? weights.KeywordTag
                            : Math.Max(1, weight * 3 / 4);
                        reasons.Add(isLocation ? "city" : field);
                    }
                    else if (token.Length >= minFuzzyQueryLength
                             && FuzzyMatcher.IsFuzzyMatch(hay, token, weights.MaxFuzzyDistance))
                    {
                        var sim = FuzzyMatcher.BestTokenSimilarity(hay, token);
                        var fuzzyWeight = role == SearchFieldRole.Title ? weights.FuzzyTitle : weights.FuzzyOther;
                        if (isLocation)
                        {
                            fuzzyWeight = Math.Max(fuzzyWeight, weights.FuzzyOther + 5);
                        }

                        score += (int)Math.Round(fuzzyWeight * sim);
                        reasons.Add(isLocation ? "fuzzy-city" : $"fuzzy-{field}");
                    }
                }
            }

            if (score <= 0)
            {
                return null;
            }

            // Best Seller boost only for relevant matches (already scored > 0).
            if (doc.IsBestSeller)
            {
                score += weights.BestSellerBonus;
                reasons.Add("best-seller");
            }

            if (doc.IsAvailable)
            {
                score += weights.InStockBonus;
            }

            // City-only queries (e.g. "Lahore") should still return location matches.
            var hasCityMatch = reasons.Contains("city") || reasons.Contains("fuzzy-city");
            if (score < weights.MinScore
                && !reasons.Contains("exact-title")
                && !reasons.Contains("title-prefix")
                && !hasCityMatch)
            {
                return null;
            }

            return new ScoredSearchHit
            {
                Document = doc,
                Score = score,
                MatchReasons = reasons.ToList()
            };
        }

        private static int RoleWeight(SearchFieldRole role, SearchWeights weights) => role switch
        {
            SearchFieldRole.Title => weights.TokenTitle,
            SearchFieldRole.Keyword => weights.KeywordTag,
            SearchFieldRole.Category => weights.Category,
            SearchFieldRole.Description => weights.Description,
            SearchFieldRole.Attribute => weights.Attribute,
            _ => weights.Attribute
        };

        private static bool TokenEqualsAnyCsvPart(string haystack, string token)
        {
            foreach (var part in haystack.Split([',', ';', '/', '|', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (part.Equals(token, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
