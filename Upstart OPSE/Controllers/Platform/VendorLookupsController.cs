using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/vendor/lookups")]
    [Authorize(Roles = "Admin,Vendor")]
    public class VendorLookupsController : ControllerBase
    {
        private readonly IVendorProductService _products;

        public VendorLookupsController(IVendorProductService products) => _products = products;

        [HttpGet("categories")]
        public async Task<IActionResult> Categories()
        {
            var items = await _products.GetCategoriesAsync();
            return Ok(new { count = items.Count, items });
        }

        [HttpGet("brands")]
        public async Task<IActionResult> Brands()
        {
            var items = await _products.GetBrandsAsync();
            return Ok(new { count = items.Count, items });
        }
    }
}
