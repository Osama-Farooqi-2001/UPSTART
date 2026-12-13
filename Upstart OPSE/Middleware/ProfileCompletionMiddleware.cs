using System.Security.Claims;
using Upstart.Constants;
using Upstart.Helpers;
using Upstart.Services.Auth;

namespace Upstart.Middleware
{
    public class ProfileCompletionMiddleware
    {
        private static readonly string[] ExemptPrefixes =
        {
            "/api/auth",
            "/api/public",
            "/api/search",
            "/api/providers/browse",
            "/api/marketplace",
            "/api/test",
            "/api/health",
            "/api/profiles/me",
            "/api/profiles/me/requirements",
            "/api/profiles/me/completion-status",
            "/api/profiles/me/profile-image",
            "/api/profiles/me/avatar",
            "/api/profiles/me/cnic",
            "/api/profiles/me/cnic-front",
            "/api/profiles/me/cnic-back",
            "/api/profiles/me/documents",
            "/api/roles",
            "/api/roles/me",
            "/swagger",
            "/uploads"
        };

        private readonly RequestDelegate _next;

        public ProfileCompletionMiddleware(RequestDelegate next) => _next = next;

        public async Task InvokeAsync(HttpContext context, IProfileCompletionService profileCompletion)
        {
            var path = context.Request.Path.Value ?? string.Empty;

            if (context.User.Identity?.IsAuthenticated != true
                || ExemptPrefixes.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
            {
                await _next(context);
                return;
            }

            // SuperAdmin and Admin skip profile-completion gating entirely.
            var isSuperAdmin = string.Equals(
                context.User.FindFirst("IsSuperAdmin")?.Value,
                "true",
                StringComparison.OrdinalIgnoreCase);
            var roleClaim = context.User.FindFirstValue(ClaimTypes.Role);
            var isAdmin = string.Equals(
                RoleNormalizer.Normalize(roleClaim),
                AppRoles.Admin,
                StringComparison.OrdinalIgnoreCase);

            if (isSuperAdmin || isAdmin)
            {
                await _next(context);
                return;
            }

            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                await _next(context);
                return;
            }

            if (!await profileCompletion.RequiresProfileCompletionAsync(userId))
            {
                await _next(context);
                return;
            }

            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new
            {
                message = "Please complete your profile before using the platform.",
                requiresProfileCompletion = true,
                redirectTo = "/profile/complete"
            });
        }
    }
}
