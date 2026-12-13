using Microsoft.Extensions.Options;

namespace Upstart.Services.Search
{
    /// <summary>
    /// Centralized Universal Smart Search Engine. Entity providers register searchable fields;
    /// scoring (exact / partial / fuzzy / Best Seller) is shared across the application.
    /// </summary>
    public sealed class UniversalSearchEngine : IUniversalSearchEngine
    {
        private readonly IEnumerable<ISearchEntityProvider> _providers;
        private readonly SmartSearchOptions _options;

        public UniversalSearchEngine(
            IEnumerable<ISearchEntityProvider> providers,
            IOptions<SmartSearchOptions> options)
        {
            _providers = providers;
            _options = options.Value ?? new SmartSearchOptions();
        }

        public NormalizedSearchQuery Normalize(string? query) =>
            SearchQueryNormalizer.Normalize(query);

        public IReadOnlyList<ScoredSearchHit> RankDocuments(
            IEnumerable<SearchableDocument> documents,
            string? query,
            bool requireMatchWhenQueryPresent = true)
        {
            var normalized = Normalize(query);
            var weights = _options.Weights ?? new SearchWeights();
            var hits = new List<ScoredSearchHit>();

            foreach (var doc in documents)
            {
                var scored = SearchScoreCalculator.Score(
                    doc,
                    normalized,
                    weights,
                    _options.MinQueryLengthForFuzzy);

                if (scored == null)
                {
                    if (!requireMatchWhenQueryPresent || !normalized.HasQuery)
                    {
                        continue;
                    }

                    continue;
                }

                hits.Add(scored);
            }

            return hits
                .OrderByDescending(h => h.Score)
                .ThenByDescending(h => h.Document.IsBestSeller)
                .ThenBy(h => h.Document.Title, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public async Task<SmartSearchResult> SearchAsync(
            SmartSearchRequest request,
            CancellationToken cancellationToken = default)
        {
            request.Take = Math.Clamp(request.Take <= 0 ? _options.MaxResults : request.Take, 1, _options.MaxResults);
            request.Skip = Math.Max(0, request.Skip);

            var normalized = Normalize(request.Query);
            var docs = await LoadFromProvidersAsync(request, normalized, cancellationToken);
            var ranked = RankDocuments(docs, request.Query, requireMatchWhenQueryPresent: true);

            var page = ranked.Skip(request.Skip).Take(request.Take).ToList();
            var hits = page.Select(ToHitDto).ToList();
            var suggestions = ranked.Take(_options.MaxSuggestions).Select(ToSuggestionDto).ToList();

            return new SmartSearchResult
            {
                Query = normalized.Normalized,
                Total = ranked.Count,
                Hits = hits,
                Suggestions = suggestions
            };
        }

        public async Task<IReadOnlyList<SmartSearchSuggestionDto>> SuggestAsync(
            SmartSearchRequest request,
            CancellationToken cancellationToken = default)
        {
            request.SuggestionsOnly = true;
            request.Take = Math.Clamp(_options.MaxSuggestions, 1, 20);
            var result = await SearchAsync(request, cancellationToken);
            return result.Suggestions;
        }

        private async Task<List<SearchableDocument>> LoadFromProvidersAsync(
            SmartSearchRequest request,
            NormalizedSearchQuery normalized,
            CancellationToken cancellationToken)
        {
            var wanted = (request.EntityTypes ?? Array.Empty<string>())
                .Select(t => t.Trim().ToLowerInvariant())
                .Where(t => t.Length > 0)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var providers = _providers.Where(p =>
            {
                if (wanted.Count == 0 || wanted.Contains("all"))
                {
                    // Default public search: products + providers + categories (not admin users).
                    return p.EntityTypes.Any(t =>
                        t is SearchEntityTypes.Product
                            or SearchEntityTypes.Provider
                            or SearchEntityTypes.Vendor
                            or SearchEntityTypes.Mentor
                            or SearchEntityTypes.Marketing
                            or SearchEntityTypes.Courier
                            or SearchEntityTypes.Service
                            or SearchEntityTypes.Category);
                }

                return p.EntityTypes.Any(t => wanted.Contains(t));
            }).ToList();

            var bag = new List<SearchableDocument>();
            foreach (var provider in providers)
            {
                var batch = await provider.LoadCandidatesAsync(
                    request,
                    normalized,
                    _options.MaxCandidates,
                    cancellationToken);
                bag.AddRange(batch);
            }

            // Deduplicate by entity type + id.
            return bag
                .GroupBy(d => $"{d.EntityType}:{d.Id}", StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList();
        }

        private static SmartSearchHitDto ToHitDto(ScoredSearchHit hit) => new()
        {
            EntityType = hit.Document.EntityType,
            Id = hit.Document.Id,
            Title = hit.Document.Title,
            Subtitle = hit.Document.Subtitle,
            Description = Truncate(hit.Document.Description, 240),
            Category = hit.Document.Category,
            ImageUrl = hit.Document.ImageUrl,
            IsBestSeller = hit.Document.IsBestSeller,
            IsAvailable = hit.Document.IsAvailable,
            Score = hit.Score,
            MatchReasons = hit.MatchReasons,
            NavigateHint = hit.Document.NavigateHint
        };

        private static SmartSearchSuggestionDto ToSuggestionDto(ScoredSearchHit hit) => new()
        {
            EntityType = hit.Document.EntityType,
            Id = hit.Document.Id,
            Label = string.IsNullOrWhiteSpace(hit.Document.Category)
                ? $"{hit.Document.Title} ({hit.Document.EntityType})"
                : $"{hit.Document.Title} — {hit.Document.Category}",
            Category = hit.Document.Category,
            ImageUrl = hit.Document.ImageUrl,
            IsBestSeller = hit.Document.IsBestSeller,
            NavigateHint = hit.Document.NavigateHint,
            Score = hit.Score
        };

        private static string? Truncate(string? value, int max)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            value = value.Trim();
            return value.Length <= max ? value : value[..(max - 1)] + "…";
        }
    }
}
