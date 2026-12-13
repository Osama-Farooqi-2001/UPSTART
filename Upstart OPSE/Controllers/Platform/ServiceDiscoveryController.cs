using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Upstart.Models.Platform;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/services")]
    public class ServiceDiscoveryController : ControllerBase
    {
        private readonly IServiceDiscoveryService _discovery;

        public ServiceDiscoveryController(IServiceDiscoveryService discovery)
        {
            _discovery = discovery;
        }

        /// <summary>Discover Marketing and Courier service packages (products/mentors excluded).</summary>
        [HttpGet("discover")]
        [AllowAnonymous]
        public async Task<IActionResult> Discover(
            [FromQuery] string? serviceType,
            [FromQuery] string? search,
            [FromQuery] decimal? minPrice,
            [FromQuery] decimal? maxPrice,
            [FromQuery] string? category,
            [FromQuery] string? channel,
            [FromQuery] string? deliveryType,
            [FromQuery] string? coverage,
            [FromQuery] string? city,
            [FromQuery] int? maxDeliveryDays,
            [FromQuery] bool? sameDayOnly,
            [FromQuery] int take = 60,
            [FromQuery] int skip = 0,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var result = await _discovery.DiscoverAsync(new ServiceDiscoveryQuery
                {
                    ServiceType = serviceType,
                    Search = Truncate(search, 120),
                    MinPrice = minPrice,
                    MaxPrice = maxPrice,
                    Category = Truncate(category, 100),
                    Channel = Truncate(channel, 100),
                    DeliveryType = Truncate(deliveryType, 100),
                    Coverage = Truncate(coverage, 100),
                    City = Truncate(city, 100),
                    MaxDeliveryDays = maxDeliveryDays,
                    SameDayOnly = sameDayOnly,
                    Take = take,
                    Skip = skip
                }, cancellationToken);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("packages/{*packageKey}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPackage(string packageKey, CancellationToken cancellationToken)
        {
            var key = Uri.UnescapeDataString(packageKey ?? string.Empty);
            var pkg = await _discovery.GetPackageAsync(key, cancellationToken);
            return pkg == null
                ? NotFound(new { message = "Package not found or is no longer available." })
                : Ok(pkg);
        }

        /// <summary>Compare 1–3 packages of the same eligible category (Marketing or Courier).</summary>
        [HttpPost("compare")]
        [AllowAnonymous]
        public async Task<IActionResult> Compare(
            [FromBody] ComparePackagesRequest request,
            CancellationToken cancellationToken)
        {
            try
            {
                var result = await _discovery.CompareAsync(request ?? new ComparePackagesRequest(), cancellationToken);
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        private static string? Truncate(string? value, int max)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            value = value.Trim();
            return value.Length <= max ? value : value[..max];
        }
    }
}
