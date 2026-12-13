using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Upstart.Models.Platform;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/vendor/products")]
    [Authorize(Roles = "Admin,Vendor")]
    public class VendorProductsController : ControllerBase
    {
        private readonly IVendorProductService _products;
        private readonly IWebHostEnvironment _env;

        public VendorProductsController(IVendorProductService products, IWebHostEnvironment env)
        {
            _products = products;
            _env = env;
        }

        [HttpGet]
        public async Task<IActionResult> List([FromQuery] VendorProductListQuery query)
        {
            try
            {
                var result = await _products.ListAsync(CurrentUserId(), query);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return ForbidBody(ex);
            }
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id)
        {
            try
            {
                var item = await _products.GetAsync(CurrentUserId(), id);
                return item == null ? NotFound(new { success = false, message = "Product not found." }) : Ok(item);
            }
            catch (UnauthorizedAccessException ex)
            {
                return ForbidBody(ex);
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] UpsertVendorProductRequest request)
        {
            return await ExecuteAsync(async () =>
            {
                var item = await _products.CreateAsync(CurrentUserId(), request);

                return Ok(new { success = true, message = "Product saved as draft.", item });
            });
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpsertVendorProductRequest request)
        {
            return await ExecuteAsync(async () =>
            {
                var item = await _products.UpdateAsync(CurrentUserId(), id, request);

                return Ok(new { success = true, message = "Product updated.", item });
            });
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            return await ExecuteAsync(async () =>
            {
                await _products.DeleteAsync(CurrentUserId(), id);
                return Ok(new { success = true, message = "Product deleted." });
            });
        }

        [HttpPost("{id:int}/duplicate")]
        public async Task<IActionResult> Duplicate(int id)
        {
            return await ExecuteAsync(async () =>
            {
                var item = await _products.DuplicateAsync(CurrentUserId(), id);
                return Ok(new { success = true, message = "Product duplicated as draft.", item });
            });
        }

        [HttpPost("{id:int}/submit-for-approval")]
        public async Task<IActionResult> Submit(int id)
        {
            return await ExecuteAsync(async () =>
            {
                var item = await _products.SubmitForApprovalAsync(CurrentUserId(), id);
                return Ok(new { success = true, message = "Submitted for approval.", item });
            });
        }

        [HttpPost("{id:int}/publish")]
        public async Task<IActionResult> Publish(int id)
        {
            return await ExecuteAsync(async () =>
            {
                var item = await _products.PublishAsync(CurrentUserId(), id);
                return Ok(new { success = true, message = "Product published.", item });
            });
        }

        [HttpPost("{id:int}/archive")]
        public async Task<IActionResult> Archive(int id)
        {
            return await ExecuteAsync(async () =>
            {
                await _products.ArchiveAsync(CurrentUserId(), id);
                return Ok(new { success = true, message = "Product archived." });
            });
        }

        [HttpPost("{id:int}/activate")]
        public async Task<IActionResult> Activate(int id)
        {
            return await ExecuteAsync(async () =>
            {
                await _products.ActivateAsync(CurrentUserId(), id, true);
                return Ok(new { success = true, message = "Product activated." });
            });
        }

        [HttpPost("{id:int}/deactivate")]
        public async Task<IActionResult> Deactivate(int id)
        {
            return await ExecuteAsync(async () =>
            {
                await _products.ActivateAsync(CurrentUserId(), id, false);
                return Ok(new { success = true, message = "Product deactivated." });
            });
        }

        [HttpPost("bulk/activate")]
        public async Task<IActionResult> BulkActivate([FromBody] BulkProductIdsRequest request)
        {
            return await ExecuteAsync(async () =>
            {
                await _products.BulkSetActiveAsync(CurrentUserId(), request.ProductIds, true);
                return Ok(new { success = true, message = "Products activated." });
            });
        }

        [HttpPost("bulk/deactivate")]
        public async Task<IActionResult> BulkDeactivate([FromBody] BulkProductIdsRequest request)
        {
            return await ExecuteAsync(async () =>
            {
                await _products.BulkSetActiveAsync(CurrentUserId(), request.ProductIds, false);
                return Ok(new { success = true, message = "Products deactivated." });
            });
        }

        [HttpPost("bulk/archive")]
        public async Task<IActionResult> BulkArchive([FromBody] BulkProductIdsRequest request)
        {
            return await ExecuteAsync(async () =>
            {
                await _products.BulkArchiveAsync(CurrentUserId(), request.ProductIds);
                return Ok(new { success = true, message = "Products archived." });
            });
        }

        [HttpPost("{id:int}/images")]
        [RequestSizeLimit(40 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 40 * 1024 * 1024, ValueCountLimit = 256)]
        public async Task<IActionResult> UploadImages(int id, [FromForm] List<IFormFile>? files)
        {
            return await ExecuteAsync(async () =>
            {
                var collection = new FormFileCollection();

                // Prefer the raw multipart file collection so every selected
                // file is received (model binding can drop siblings if names differ).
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
                else if (files != null)
                {
                    foreach (var f in files)
                    {
                        if (f != null && f.Length > 0)
                        {
                            collection.Add(f);
                        }
                    }
                }

                var item = await _products.AddImagesAsync(CurrentUserId(), id, collection, _env);
                return Ok(new
                {
                    success = true,
                    message = collection.Count == 1
                        ? "Image uploaded."
                        : $"{collection.Count} images uploaded.",
                    item
                });
            });
        }

        [HttpDelete("{id:int}/images/{imageId:int}")]
        public async Task<IActionResult> DeleteImage(int id, int imageId)
        {
            return await ExecuteAsync(async () =>
            {
                await _products.DeleteImageAsync(CurrentUserId(), id, imageId);
                return Ok(new { success = true, message = "Image removed." });
            });
        }

        [HttpPatch("{id:int}/images/{imageId:int}")]
        public async Task<IActionResult> UpdateImage(int id, int imageId, [FromBody] UpdateImageMetaRequest request)
        {
            return await ExecuteAsync(async () =>
            {
                await _products.UpdateImageMetaAsync(CurrentUserId(), id, imageId, request);
                return Ok(new { success = true, message = "Image updated." });
            });
        }

        [HttpPut("{id:int}/images/reorder")]
        public async Task<IActionResult> ReorderImages(int id, [FromBody] ReorderImagesRequest request)
        {
            return await ExecuteAsync(async () =>
            {
                await _products.ReorderImagesAsync(CurrentUserId(), id, request);
                return Ok(new { success = true, message = "Images reordered." });
            });
        }

        [HttpGet("export.csv")]
        public async Task<IActionResult> ExportCsv([FromQuery] VendorProductListQuery query)
        {
            try
            {
                var bytes = await _products.ExportCsvAsync(CurrentUserId(), query);
                return File(bytes, "text/csv", $"products-{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
            }
            catch (UnauthorizedAccessException ex)
            {
                return ForbidBody(ex);
            }
        }

        [HttpGet("{productId:int}/variants")]
        public async Task<IActionResult> ListVariants(int productId)
        {
            return await ExecuteAsync(async () =>
            {
                var items = await _products.ListVariantsAsync(CurrentUserId(), productId);
                return Ok(new { count = items.Count, items });
            });
        }

        [HttpPost("{productId:int}/variants")]
        public async Task<IActionResult> UpsertVariant(int productId, [FromBody] VendorProductVariantInput input)
        {
            return await ExecuteAsync(async () =>
            {
                var item = await _products.UpsertVariantAsync(CurrentUserId(), productId, input);
                return Ok(new { success = true, message = "Variant saved.", item });
            });
        }

        [HttpPut("{productId:int}/variants/{variantId:int}")]
        public async Task<IActionResult> UpdateVariant(int productId, int variantId, [FromBody] VendorProductVariantInput input)
        {
            input.Id = variantId;
            return await ExecuteAsync(async () =>
            {
                var item = await _products.UpsertVariantAsync(CurrentUserId(), productId, input);
                return Ok(new { success = true, message = "Variant updated.", item });
            });
        }

        [HttpDelete("{productId:int}/variants/{variantId:int}")]
        public async Task<IActionResult> DeleteVariant(int productId, int variantId)
        {
            return await ExecuteAsync(async () =>
            {
                await _products.DeleteVariantAsync(CurrentUserId(), productId, variantId);
                return Ok(new { success = true, message = "Variant deleted." });
            });
        }

        private async Task<IActionResult> ExecuteAsync(Func<Task<IActionResult>> action)
        {
            try
            {
                return await action();
            }
            catch (UnauthorizedAccessException ex)
            {
                return ForbidBody(ex);
            }
            catch (InvalidOperationException ex)
            {
                var status = ex.Message.Contains("concurrency", StringComparison.OrdinalIgnoreCase)
                    ? StatusCodes.Status409Conflict
                    : StatusCodes.Status400BadRequest;
                return StatusCode(status, new { success = false, message = ex.Message });
            }
        }

        private IActionResult ForbidBody(UnauthorizedAccessException ex) =>
            StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ex.Message });

        private string CurrentUserId() =>
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("Not signed in.");
    }
}
