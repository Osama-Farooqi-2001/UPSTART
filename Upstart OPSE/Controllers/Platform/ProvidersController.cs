using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Upstart.Constants;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/providers")]
    public class ProvidersController : ControllerBase
    {
        private readonly IProviderCatalogService _catalog;
        private readonly ISearchService _searchService;

        public ProvidersController(IProviderCatalogService catalog, ISearchService searchService)
        {
            _catalog = catalog;
            _searchService = searchService;
        }

        [HttpGet("browse")]
        [AllowAnonymous]
        public async Task<IActionResult> Browse([FromQuery] string? role,[FromQuery] string? category,[FromQuery] string? domain)
        {
            var viewerId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var results = await _searchService.SearchProvidersAsync(string.Empty, role, category, domain, viewerId);

            return Ok(new
            {
                count = results.Count,
                searchableRoles = ServiceProviderRoles.All,
                filters = new { role, category, domain },
                results
            });
        }

        [HttpGet("{userId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetProvider(string userId)
        {
            var viewerId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var detail = await _catalog.GetProviderDetailAsync(userId, viewerId);

            if (detail == null)
            {
                return NotFound(new { message = "Provider not found." });
            }

            return Ok(detail);
        }

        [HttpGet("{userId}/listings")]
        [AllowAnonymous]
        public async Task<IActionResult> GetListings(string userId)
        {
            var listings = await _catalog.GetProviderListingsAsync(userId);

            if (listings.Count == 0)
            {
                var exists = await _catalog.GetProviderDetailAsync(userId, null);
                if (exists == null)
                {
                    return NotFound(new { message = "Provider not found." });
                }
            }

            return Ok(new { userId, count = listings.Count, listings });
        }
    }
}
