namespace Upstart.Services.Search
{
    /// <summary>
    /// Central Smart Search Engine used by marketplace, provider discovery, dashboard, and admin UIs.
    /// </summary>
    public interface IUniversalSearchEngine
    {
        Task<SmartSearchResult> SearchAsync(SmartSearchRequest request, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<SmartSearchSuggestionDto>> SuggestAsync(
            SmartSearchRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Score an already-loaded candidate set (e.g. after SQL filters). Used by marketplace
        /// list endpoints so pagination/sort remain in those services.
        /// </summary>
        IReadOnlyList<ScoredSearchHit> RankDocuments(
            IEnumerable<SearchableDocument> documents,
            string? query,
            bool requireMatchWhenQueryPresent = true);

        /// <summary>Normalize + tokenize for shared SQL candidate filters.</summary>
        NormalizedSearchQuery Normalize(string? query);
    }
}
