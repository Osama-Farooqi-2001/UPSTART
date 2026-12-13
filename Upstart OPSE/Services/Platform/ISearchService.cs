using Upstart.Models.Platform;
using Upstart.Services.Search;

namespace Upstart.Services.Platform
{
    public interface ISearchService
    {
        Task<List<SearchSuggestionDto>> AutocompleteAsync(string q, string? role, string? category, string? domain);

        Task<List<SearchProviderResultDto>> SearchProvidersAsync(string q, string? role, string? category, string? domain, string? viewerUserId);

        Task<SearchFiltersDto> GetSearchFiltersAsync(string? role);

        /// <summary>Cross-entity Smart Search powered by <see cref="IUniversalSearchEngine"/>.</summary>
        Task<SmartSearchResult> UniversalSearchAsync(SmartSearchRequest request, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<SmartSearchSuggestionDto>> UniversalSuggestAsync(SmartSearchRequest request, CancellationToken cancellationToken = default);
    }
}
