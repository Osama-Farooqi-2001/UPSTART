using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/vendor/dashboard")]
    [Authorize(Roles = "Admin,Vendor")]
    public class VendorProductDashboardController : ControllerBase
    {
        private readonly IVendorProductService _products;

        public VendorProductDashboardController(IVendorProductService products) => _products = products;

        [HttpGet("summary")]
        public async Task<IActionResult> Summary()
        {
            try
            {
                var summary = await _products.GetDashboardSummaryAsync(CurrentUserId());

                return Ok(summary);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("recent-activity")]
        public async Task<IActionResult> RecentActivity()
        {
            try
            {
                var activity = await _products.GetDashboardActivityAsync(CurrentUserId());

                return Ok(activity);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("analytics")]
        public async Task<IActionResult> Analytics()
        {
            try
            {
                var analytics = await _products.GetAnalyticsAsync(CurrentUserId());

                var activity = await _products.GetDashboardActivityAsync(CurrentUserId());

                return Ok(new { analytics, activity });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { success = false, message = ex.Message });
            }
        }

        private string CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException("Not signed in.");
    }
}
