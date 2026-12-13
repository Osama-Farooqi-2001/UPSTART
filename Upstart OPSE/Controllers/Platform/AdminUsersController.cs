using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    /// <summary>
    /// Alias route for non-admin roles that need a filtered user browse list (same LINQ source as admin).
    /// </summary>
    [ApiController]
    [Route("api/users")]
    [Authorize]
    public class AdminUsersController : ControllerBase
    {
        private readonly IUserAdminService _userAdminService;

        public AdminUsersController(IUserAdminService userAdminService) => _userAdminService = userAdminService;

        [HttpGet]
        public async Task<IActionResult> GetUsers()
        {
            var items = await _userAdminService.GetBrowseUsersAsync();

            return Ok(new { count = items.Count, items });
        }

        [HttpGet("{userId}")]
        public async Task<IActionResult> GetUserById(string userId)
        {
            var user = await _userAdminService.GetBrowseUserByIdAsync(userId);

            if (user == null)
            {
                return NotFound(new { message = "User not found." });
            }

            return Ok(user);
        }
    }
}
