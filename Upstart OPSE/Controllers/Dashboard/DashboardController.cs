using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Upstart.Constants;
using Upstart.Services.Auth;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Dashboard
{
    [ApiController]
    [Route("api/dashboard")]
    [Authorize]
    public class DashboardController : ControllerBase
    {
        private readonly IRoleService _roleService;
        private readonly IDashboardService _dashboardService;
        private readonly IProfileCompletionService _profileCompletion;

        public DashboardController(IRoleService roleService,IDashboardService dashboardService,IProfileCompletionService profileCompletion)
        {
            _roleService = roleService;
            _dashboardService = dashboardService;
            _profileCompletion = profileCompletion;
        }

        [HttpGet("me")]
        public async Task<IActionResult> GetMyDashboard()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { message = "User ID not found in token." });
            }

            var role = await _roleService.GetUserRoleAsync(userId);
            var isSuperAdmin = await _roleService.IsSuperAdminAsync(userId);
            var effectiveRole = isSuperAdmin ? AppRoles.Admin : role;
            var stats = await _dashboardService.GetRoleDashboardStatsAsync(userId, effectiveRole);
            var requiresProfileCompletion = await _profileCompletion.RequiresProfileCompletionAsync(userId);
            var dashboardRoute = isSuperAdmin ? "/dashboard/admin" : _roleService.GetDashboardRoute(role);

            return Ok(new
            {
                role,
                isSuperAdmin,
                requiresProfileCompletion,
                dashboardRoute = requiresProfileCompletion ? "/profile/complete" : dashboardRoute,
                redirectTo = requiresProfileCompletion ? "/profile/complete" : dashboardRoute,
                accessibleDashboards = isSuperAdmin ? AppRoles.All : new[] { role },
                frame = GetDashboardFrame(effectiveRole),
                stats
            });
        }

        [HttpGet("admin")]
        [Authorize(Policy = "Dashboard:admin")]
        public async Task<IActionResult> AdminDashboard()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var stats = await _dashboardService.GetRoleDashboardStatsAsync(userId, AppRoles.Admin);
            return Ok(BuildPayload(AppRoles.Admin, "Admin Dashboard", "Manage users, roles, approvals, and platform settings.", stats));
        }

        [HttpGet("entrepreneur")]
        [Authorize(Policy = "Dashboard:Entrepreneur")]
        public async Task<IActionResult> EntrepreneurDashboard()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var stats = await _dashboardService.GetRoleDashboardStatsAsync(userId, AppRoles.Entrepreneur);
            return Ok(BuildPayload(AppRoles.Entrepreneur, "Entrepreneur Dashboard", "Track startups, funding, mentors, and business milestones.", stats));
        }

        [HttpGet("mentor")]
        [Authorize(Policy = "Dashboard:mentor")]
        public async Task<IActionResult> MentorDashboard()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var stats = await _dashboardService.GetRoleDashboardStatsAsync(userId, AppRoles.Mentor);
            return Ok(BuildPayload(AppRoles.Mentor, "Mentor Dashboard", "View assigned entrepreneurs, sessions, and feedback requests.", stats));
        }

        [HttpGet("vendor")]
        [Authorize(Policy = "Dashboard:vendor")]
        public async Task<IActionResult> VendorDashboard()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var stats = await _dashboardService.GetRoleDashboardStatsAsync(userId, AppRoles.Vendor);
            return Ok(BuildPayload(AppRoles.Vendor, "Vendor Dashboard", "Manage catalog, orders, and vendor performance metrics.", stats));
        }

        [HttpGet("courier")]
        [Authorize(Policy = "Dashboard:courior")]
        public async Task<IActionResult> CourierDashboard()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var stats = await _dashboardService.GetRoleDashboardStatsAsync(userId, AppRoles.Courier);
            return Ok(BuildPayload(AppRoles.Courier, "Courier Dashboard", "Track deliveries, routes, and shipment statuses.", stats));
        }

        [HttpGet("marketing")]
        [Authorize(Policy = "Dashboard:markerting")]
        public async Task<IActionResult> MarketingDashboard()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var stats = await _dashboardService.GetRoleDashboardStatsAsync(userId, AppRoles.Marketing);
            return Ok(BuildPayload(AppRoles.Marketing, "Marketing Dashboard", "Manage campaigns, leads, analytics, and outreach.", stats));
        }

        private static object BuildPayload(string role, string title, string description, object stats) => new
        {
            role,
            title,
            description,
            frame = GetDashboardFrame(role),
            stats
        };

        private static object GetDashboardFrame(string role) => role switch
        {
            AppRoles.Admin => new
            {
                widgets = new[] { "users", "approvals", "payments", "notifications", "favorites" },
                layout = "admin-grid"
            },
            AppRoles.Entrepreneur => new
            {
                widgets = new[] { "my-startups", "mentors", "funding", "tasks", "search", "favorites", "bookings" },
                layout = "entrepreneur-grid"
            },
            AppRoles.Mentor => new
            {
                widgets = new[] { "sessions", "mentees", "feedback", "calendar", "pricing", "favorites" },
                layout = "mentor-grid"
            },
            AppRoles.Vendor => new
            {
                widgets = new[] { "products", "orders", "inventory", "reviews", "pricing", "favorites" },
                layout = "vendor-grid"
            },
            AppRoles.Courier => new
            {
                widgets = new[] { "deliveries", "routes", "status", "earnings", "pricing", "favorites" },
                layout = "courier-grid"
            },
            AppRoles.Marketing => new
            {
                widgets = new[] { "campaigns", "leads", "analytics", "content", "pricing", "favorites" },
                layout = "marketing-grid"
            },
            _ => new
            {
                widgets = Array.Empty<string>(),
                layout = "default"
            }
        };
    }
}
