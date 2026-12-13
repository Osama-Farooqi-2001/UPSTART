using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Upstart.Constants;
using Upstart.Models.Platform;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/marketplace")]
    public class MarketplaceController : ControllerBase
    {
        private readonly IMarketplaceService _marketplace;
        private readonly IWebHostEnvironment _env;

        public MarketplaceController(IMarketplaceService marketplace, IWebHostEnvironment env)
        {
            _marketplace = marketplace;
            _env = env;
        }

        /// <summary>
        /// Public catalog for entrepreneurs and guests — published products from all vendors.
        /// Query: search, categoryId, sort (Newest | Oldest | PriceLowHigh | PriceHighLow | MostRelevant | BestSellers | Name),
        /// lowStockOnly, page, pageSize.
        /// </summary>
        [HttpGet("items")]
        [AllowAnonymous]
        public async Task<IActionResult> List([FromQuery] string? search,[FromQuery] string? sort,[FromQuery] int? categoryId,[FromQuery] bool lowStockOnly = false,[FromQuery] int page = 1,[FromQuery] int pageSize = 200)
        {
            var result = await _marketplace.BrowseAsync(new MarketplaceBrowseQuery
            {
                Search = search,
                Sort = sort,
                CategoryId = categoryId,
                LowStockOnly = lowStockOnly,
                Page = page,
                PageSize = pageSize
            });
            return Ok(new
            {
                count = result.Count,
                totalCount = result.TotalCount,
                page = result.Page,
                pageSize = result.PageSize,
                items = result.Items
            });
        }

        /// <summary>Standard units of measure vendors can choose from.</summary>
        [HttpGet("units")]
        [AllowAnonymous]
        public IActionResult Units() => Ok(new { units = ProductUnits.All });

        /// <summary>Categories that currently contain published products (for the catalog filter).</summary>
        [HttpGet("categories")]
        [AllowAnonymous]
        public async Task<IActionResult> Categories()
        {
            var categories = await _marketplace.GetCategoriesAsync();

            return Ok(new { count = categories.Count, categories });
        }

        /// <summary>Vendor/Admin inventory management list (includes inactive for owners).</summary>
        [HttpGet("items/manage")]
        [Authorize(Roles = "Admin,Vendor")]
        public async Task<IActionResult> ListManaged([FromQuery] string? search,[FromQuery] string? sort,[FromQuery] bool lowStockOnly = false)
        {
            try
            {
                var userId = CurrentUserId();

                var items = await _marketplace.ListManagedItemsAsync(userId, search, sort, lowStockOnly);

                return Ok(new { count = items.Count, items });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("items/low-stock")]
        [Authorize(Roles = "Admin,Vendor")]
        public async Task<IActionResult> LowStock()
        {
            try
            {
                var items = await _marketplace.GetLowStockItemsAsync(CurrentUserId());

                return Ok(new { count = items.Count, items });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("items/{id:int}")]
        [AllowAnonymous]
        public async Task<IActionResult> Get(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var item = await _marketplace.GetByIdAsync(id, userId);

            return item == null ? NotFound(new { success = false, message = "Item not found." }) : Ok(item);
        }

        [HttpGet("running-totals")]
        [Authorize(Roles = "Admin,Vendor")]
        public async Task<IActionResult> RunningTotals([FromQuery] int? productId, [FromQuery] int take = 100)
        {
            try
            {
                var rows = await _marketplace.GetRunningTotalsAsync(CurrentUserId(), productId, take);

                return Ok(new { count = rows.Count, items = rows });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("items")]
        [Authorize(Roles = "Admin,Vendor")]
        public async Task<IActionResult> Create([FromBody] CreateMarketplaceItemRequest request)
        {
            if (!ModelState.IsValid)
            {
                return ProductValidationError();
            }

            try
            {
                var item = await _marketplace.CreateItemAsync(CurrentUserId(), request);
                return Ok(new
                {
                    success = true,
                    message = "Product listed on the marketplace.",
                    alert = "Product listed on the marketplace.",
                    item
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpPut("items/{id:int}")]
        [Authorize(Roles = "Admin,Vendor")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateMarketplaceItemRequest request)
        {
            if (!ModelState.IsValid)
            {
                return ProductValidationError();
            }

            try
            {
                var item = await _marketplace.UpdateItemAsync(CurrentUserId(), id, request);
                return Ok(new
                {
                    success = true,
                    message = "Product updated.",
                    alert = "Product updated.",
                    item
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("items/{id:int}/adjust")]
        [Authorize(Roles = "Admin,Vendor")]
        public async Task<IActionResult> Adjust(int id, [FromBody] AdjustInventoryRequest request)
        {
            try
            {
                var item = await _marketplace.AdjustStockAsync(CurrentUserId(), id, request);
                return Ok(new
                {
                    success = true,
                    message = "Stock updated.",
                    alert = "Stock updated.",
                    item
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("items/{id:int}/images")]
        [Authorize(Roles = "Admin,Vendor")]
        [RequestSizeLimit(40 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 40 * 1024 * 1024, ValueCountLimit = 256)]
        public async Task<IActionResult> UploadImages(int id, [FromForm] List<IFormFile>? files)
        {
            try
            {
                var collection = new FormFileCollection();
                if (Request.HasFormContentType && Request.Form.Files.Count > 0)
                {
                    foreach (var f in Request.Form.Files)
                    {
                        if (f != null && f.Length > 0)
                        {
                            collection.Add(f);
                        }
                    }
                }
                else if (files is { Count: > 0 })
                {
                    foreach (var f in files)
                    {
                        if (f != null && f.Length > 0)
                        {
                            collection.Add(f);
                        }
                    }
                }

                var item = await _marketplace.AddImagesAsync(CurrentUserId(), id, collection, _env);

                return Ok(new
                {
                    success = true,
                    message = collection.Count == 1 ? "Image uploaded." : $"{collection.Count} images uploaded.",
                    alert = collection.Count == 1 ? "Image uploaded." : $"{collection.Count} images uploaded.", item
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpDelete("items/{id:int}")]
        [Authorize(Roles = "Admin,Vendor")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                await _marketplace.DeactivateItemAsync(CurrentUserId(), id);
                return Ok(new
                {
                    success = true,
                    message = "Product removed from the marketplace.",
                    alert = "Product removed from the marketplace."
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        private string CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException("Please sign in.");

        private IActionResult ProductValidationError()
        {
            var first = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage) .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m)) ?? "Please check the product details.";
            
            return BadRequest(new { success = false, message = first });
        }
    }
}
