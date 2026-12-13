using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Upstart.Constants;
using Upstart.Helpers;
using Upstart.Services.Auth;

namespace Upstart.Controllers.Auth
{
    [ApiController]
    [Route("api/roles")]
    public class RolesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IRoleService _roleService;
        private readonly IProfileCompletionService _profileCompletion;

        public RolesController(AppDbContext context,IRoleService roleService,IProfileCompletionService profileCompletion)
        {
            _context = context;
            _roleService = roleService;
            _profileCompletion = profileCompletion;
        }

        [HttpGet]
        public async Task<IActionResult> GetRoles()
        {
            var roles = await _context.Roles.AsNoTracking().Select(r => new { r.Id, r.Name }).ToListAsync();

            return Ok(roles);
        }

        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> GetMyRole()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { message = "User ID not found in token." });
            }

            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return NotFound(new { message = "User not found." });
            }

            var role = await _roleService.GetUserRoleAsync(userId);

            var isSuperAdmin = await _roleService.IsSuperAdminAsync(userId);

            var requiresProfileCompletion = await _profileCompletion.RequiresProfileCompletionAsync(userId);

            var dashboardRoute = isSuperAdmin ? "/dashboard/admin" : _roleService.GetDashboardRoute(role);

            var profileImageUrl = await _context.UserProfiles.AsNoTracking()
                .Where(p => p.UserId == userId)
                .Select(p => p.ProfileImageUrl)
                .FirstOrDefaultAsync();

            return Ok(new
            {
                role,
                normalizedRole = RoleNormalizer.Normalize(role),
                username = user.UserName,
                userId,
                isSuperAdmin,
                profileImageUrl,
                avatarUrl = profileImageUrl,
                requiresProfileCompletion,
                dashboardRoute = requiresProfileCompletion ? "/profile/complete" : dashboardRoute,
                redirectTo = requiresProfileCompletion ? "/profile/complete" : dashboardRoute,
                accessibleDashboards = isSuperAdmin ? AppRoles.All : new[] { role }
            });
        }
    }
}
