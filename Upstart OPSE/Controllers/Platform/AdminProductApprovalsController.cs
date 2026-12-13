using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Upstart.Models.Platform;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/admin/products")]
    [Authorize(Roles = "Admin")]
    public class AdminProductApprovalsController : ControllerBase
    {
        private readonly IVendorProductService _products;

        public AdminProductApprovalsController(IVendorProductService products) => _products = products;

        [HttpGet("pending")]
        public async Task<IActionResult> Pending([FromQuery] int page = 1,[FromQuery] int pageSize = 20,[FromQuery] string? search = null)
        {
            var result = await _products.ListPendingApprovalsAsync(page, pageSize, search);
            return Ok(result);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id)
        {
            var item = await _products.GetAsync(CurrentUserId(), id);
            return item == null ? NotFound(new { success = false, message = "Product not found." }) : Ok(item);
        }

        [HttpPost("{id:int}/approve")]
        public async Task<IActionResult> Approve(int id)
        {
            try
            {
                var item = await _products.ApproveAsync(CurrentUserId(), id, autoPublish: true);

                return Ok(new { success = true, message = "Product approved and published.", item });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { success = false, message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("{id:int}/reject")]
        public async Task<IActionResult> Reject(int id, [FromBody] RejectProductRequest request)
        {
            try
            {
                var item = await _products.RejectAsync(CurrentUserId(), id, request.Reason);

                return Ok(new { success = true, message = "Product rejected.", item });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { success = false, message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        /// <summary>Admin: show product on the public marketplace.</summary>
        [HttpPost("{id:int}/activate")]
        public async Task<IActionResult> Activate(int id)
        {
            try
            {
                await _products.ActivateAsync(CurrentUserId(), id, active: true);

                return Ok(new { success = true, message = "Product activated." });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { success = false, message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        /// <summary>Admin: hide product from the public marketplace.</summary>
        [HttpPost("{id:int}/deactivate")]
        public async Task<IActionResult> Deactivate(int id)
        {
            try
            {
                await _products.ActivateAsync(CurrentUserId(), id, active: false);

                return Ok(new { success = true, message = "Product deactivated." });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { success = false, message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("bulk/activate")]
        public async Task<IActionResult> BulkActivate([FromBody] BulkProductIdsRequest request)
        {
            try
            {
                await _products.BulkSetActiveAsync(CurrentUserId(), request.ProductIds, active: true);

                return Ok(new { success = true, message = "Products activated." });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { success = false, message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("bulk/deactivate")]
        public async Task<IActionResult> BulkDeactivate([FromBody] BulkProductIdsRequest request)
        {
            try
            {
                await _products.BulkSetActiveAsync(CurrentUserId(), request.ProductIds, active: false);

                return Ok(new { success = true, message = "Products deactivated." });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { success = false, message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        private string CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException("Not signed in.");
    }
}
