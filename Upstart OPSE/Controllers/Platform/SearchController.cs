using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Upstart.Constants;
using Upstart.Services.Platform;
using Upstart.Services.Search;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/search")]
    public class SearchController : ControllerBase
    {
        private readonly ISearchService _searchService;

        public SearchController(ISearchService searchService)
        {
            _searchService = searchService;
        }

        /// <summary>
        /// Universal Smart Search across products, providers, services, and categories.
        /// Future modules register via ISearchEntityProvider — do not add ad-hoc search algorithms here.
        /// </summary>
        [HttpGet("universal")]
        [AllowAnonymous]

        public async Task<IActionResult> Universal(
    [FromQuery] string? q,
    [FromQuery] string? types,
    [FromQuery] string? role,
    [FromQuery] string? category,
    [FromQuery] string? domain,
    [FromQuery] int? categoryId,
    [FromQuery] int take = 50,
    [FromQuery] int skip = 0,
    CancellationToken cancellationToken = default)
        {
            var sanitized = SanitizeQuery(q);

            var viewerId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var isAdmin = User.IsInRole(AppRoles.Admin);

            var result = await _searchService.UniversalSearchAsync(
                new SmartSearchRequest
                {
                    Query = sanitized,
                    EntityTypes = ParseTypes(types),
                    Role = role,
                    Category = category,
                    Domain = domain,
                    CategoryId = categoryId,
                    ViewerUserId = viewerId,
                    AdminScope = isAdmin,
                    Take = take,
                    Skip = skip
                },
                cancellationToken
            );

            string? noResultsMessage = null;

            if (result.Total == 0 && !string.IsNullOrWhiteSpace(sanitized))
            {
                noResultsMessage = "No matching results found. Try different keywords or check your spelling.";
            }

            return Ok(new
            {
                query = result.Query,
                total = result.Total,
                count = result.Hits.Count,
                hits = result.Hits,
                suggestions = result.Suggestions,
                noResultsMessage = noResultsMessage
            });
        }


        [HttpGet("suggest")]
        [AllowAnonymous]
        public async Task<IActionResult> Suggest([FromQuery] string? q,[FromQuery] string? types,[FromQuery] string? role,[FromQuery] string? category,[FromQuery] string? domain,CancellationToken cancellationToken = default)
        {
            var sanitized = SanitizeQuery(q);

            if (sanitized.Length < 2)
            {
                return Ok(new { query = sanitized, results = Array.Empty<object>() });
            }

            var viewerId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var suggestions = await _searchService.UniversalSuggestAsync(new SmartSearchRequest
            {
                Query = sanitized,
                EntityTypes = ParseTypes(types),
                Role = role,
                Category = category,
                Domain = domain,
                ViewerUserId = viewerId,
                AdminScope = User.IsInRole(AppRoles.Admin)
            }, cancellationToken);

            return Ok(new { query = sanitized, results = suggestions });
        }

        [HttpGet("autocomplete")]
        [AllowAnonymous]
        public async Task<IActionResult> Autocomplete([FromQuery] string q,[FromQuery] string? role,[FromQuery] string? category,[FromQuery] string? domain)
        {
            var results = await _searchService.AutocompleteAsync(SanitizeQuery(q), role, category, domain);
            return Ok(new
            {
                query = q,
                searchableRoles = ServiceProviderRoles.All,
                results
            });
        }

        [HttpGet("providers")]
        [AllowAnonymous]
        public async Task<IActionResult> SearchProviders([FromQuery] string? q,[FromQuery] string? role,[FromQuery] string? category,[FromQuery] string? domain)
        {
            var viewerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var results = await _searchService.SearchProvidersAsync(SanitizeQuery(q),role,category,domain,viewerId);
            return Ok(new
            {
                query = q,
                count = results.Count,
                filters = new { role, category, domain },
                results,
                noResultsMessage = results.Count == 0 && !string.IsNullOrWhiteSpace(q)
                    ? "No matching results found. Try different keywords or check your spelling."
                    : null
            });
        }

        [HttpGet("filters")]
        [AllowAnonymous]
        public async Task<IActionResult> GetFilters([FromQuery] string? role)
        {
            var filters = await _searchService.GetSearchFiltersAsync(role);

            return Ok(filters);
        }

        private static string SanitizeQuery(string? q)
        {
            var value = (q ?? string.Empty).Trim();
            if (value.Length > 120)
            {
                value = value[..120];
            }

            return value;
        }

        private static string[]? ParseTypes(string? types)
        {
            if (string.IsNullOrWhiteSpace(types))
            {
                return null;
            }

            return types.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(t => t.Length > 0).Take(12).ToArray();
        }
    }
}
