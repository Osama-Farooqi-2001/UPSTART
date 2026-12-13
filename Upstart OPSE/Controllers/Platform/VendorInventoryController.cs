using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Upstart.Models.Platform;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/vendor/inventory")]
    [Authorize(Roles = "Admin,Vendor")]
    public class VendorInventoryController : ControllerBase
    {
        private readonly IVendorProductService _products;

        public VendorInventoryController(IVendorProductService products) => _products = products;

        [HttpGet]
        public async Task<IActionResult> List([FromQuery] VendorProductListQuery query)
        {
            try
            {
                var result = await _products.ListInventoryAsync(CurrentUserId(), query);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("low-stock")]
        public async Task<IActionResult> LowStock()
        {
            try
            {
                var items = await _products.GetLowStockAsync(CurrentUserId());
             
                return Ok(new { count = items.Count, items });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("movements")]
        public async Task<IActionResult> Movements([FromQuery] int? productId,[FromQuery] int page = 1,[FromQuery] int pageSize = 50)
        {
            try
            {
                var result = await _products.ListMovementsAsync(CurrentUserId(), productId, page, pageSize);

                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("{productId:int}")]
        public async Task<IActionResult> Get(int productId)
        {
            try
            {
                var item = await _products.GetAsync(CurrentUserId(), productId, includeHistory: true);
                return item == null ? NotFound(new { success = false, message = "Product not found." }) : Ok(item);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { success = false, message = ex.Message });
            }
        }

        [HttpPost("adjustments")]
        public async Task<IActionResult> Adjust([FromBody] TypedInventoryAdjustRequest request)
        {
            try
            {
                var item = await _products.AdjustInventoryAsync(CurrentUserId(), request);

                return Ok(new { success = true, message = "Inventory adjusted.", item });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { success = false, message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                var status = ex.Message.Contains("concurrency", StringComparison.OrdinalIgnoreCase) ? 409 : 400;

                return StatusCode(status, new { success = false, message = ex.Message });
            }
        }

        private string CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException("Not signed in.");
    }
}
