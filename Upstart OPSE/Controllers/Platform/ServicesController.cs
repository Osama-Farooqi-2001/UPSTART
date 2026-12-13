using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Upstart.Constants;
using Upstart.Models.Platform;
using Upstart.Services.Auth;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/services")]
    [Authorize]
    public class ServicesController : ControllerBase
    {
        private readonly IServiceOfferingService _serviceOfferingService;
        private readonly IRoleService _roleService;

        public ServicesController(IServiceOfferingService serviceOfferingService, IRoleService roleService)
        {
            _serviceOfferingService = serviceOfferingService;
            _roleService = roleService;
        }

        [HttpGet("me")]
        public async Task<IActionResult> GetMyServices()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var role = await _roleService.GetUserRoleAsync(userId);
            if (!ServiceOfferingService.IsServiceProviderRole(role))
            {
                return Ok(new { count = 0, items = Array.Empty<object>(), allowed = false, message = "Entrepreneurs do not have service offerings." });
            }

            var items = await _serviceOfferingService.GetMyOfferingsAsync(userId);
            return Ok(new { count = items.Count, items, allowed = true });
        }

        [HttpPost]
        public async Task<IActionResult> CreateService([FromBody] CreateServiceOfferingRequest request)
        {
            // FluentValidation (CreateServiceOfferingRequestValidator) enforces:
            // published (savedAsDraft=false) => 2–4 tiers + required fields; drafts bypass completion rules.
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
                var role = await _roleService.GetUserRoleAsync(userId);
                if (!ServiceOfferingService.IsServiceProviderRole(role))
                {
                    return Forbid();
                }

                var result = await _serviceOfferingService.CreateOrUpdateOfferingAsync(userId, role, request);
                var msg = request.SavedAsDraft == true
                    ? "Draft saved."
                    : "Service published successfully.";
                return Ok(new
                {
                    success = true,
                    message = msg,
                    alert = msg,
                    offering = result,
                    result
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("{id:int}/archive")]
        public async Task<IActionResult> Archive(int id)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
                
                var isAdmin = User.IsInRole(AppRoles.Admin) || string.Equals(User.FindFirstValue("is_super_admin"), "true", StringComparison.OrdinalIgnoreCase);
                
                await _serviceOfferingService.ArchiveOfferingAsync(id, userId, isAdmin);

                return Ok(new { success = true, message = "Offering archived." });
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

        [HttpGet("admin")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AdminList()
        {
            var items = await _serviceOfferingService.ListAdminOfferingsAsync();

            return Ok(new { count = items.Count, items });
        }
    }
}
