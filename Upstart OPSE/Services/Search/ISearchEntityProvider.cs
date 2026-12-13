namespace Upstart.Services.Search
{
    /// <summary>
    /// Pluggable source of searchable documents. Register a new provider to add Courses, etc.
    /// </summary>
    public interface ISearchEntityProvider
    {
        /// <summary>Entity type keys this provider can satisfy (e.g. product, mentor).</summary>
        IReadOnlyCollection<string> EntityTypes { get; }

        Task<IReadOnlyList<SearchableDocument>> LoadCandidatesAsync(
            SmartSearchRequest request,
            NormalizedSearchQuery query,
            int maxCandidates,
            CancellationToken cancellationToken = default);
    }
}
