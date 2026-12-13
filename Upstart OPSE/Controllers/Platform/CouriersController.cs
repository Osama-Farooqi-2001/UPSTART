using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/couriers")]
    [Authorize]
    public class CouriersController : ControllerBase
    {
        private readonly ICourierCompareService _compareService;

        public CouriersController(ICourierCompareService compareService)
        {
            _compareService = compareService;
        }

        [HttpGet("compare")]
        public async Task<IActionResult> Compare([FromQuery] string? fromCity,[FromQuery] string? toCity,[FromQuery] decimal? weightKg,[FromQuery] bool sameDay = false)
        {
            if (string.IsNullOrWhiteSpace(fromCity) || string.IsNullOrWhiteSpace(toCity))
            {
                return BadRequest(new { success = false, message = "fromCity and toCity are required." });
            }

            var items = await _compareService.CompareAsync(fromCity, toCity, weightKg, sameDay);

            return Ok(new
            {
                success = true,
                count = items.Count,
                items,
                message = items.Count == 0 ? "No couriers match this weight or same-day filter." : null
            });
        }
    }
}
