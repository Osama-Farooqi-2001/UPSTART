namespace Upstart.Middleware
{
    /// <summary>
    /// Blocks normal business APIs while the JWT indicates password setup is still required.
    /// Auth endpoints for setup/change/reset remain allowed.
    /// </summary>
    public class PasswordSetupMiddleware
    {
        private static readonly string[] ExemptPrefixes =
        {
            "/api/auth",
            "/api/public",
            "/api/health",
            "/api/test",
            "/swagger",
            "/uploads"
        };

        private readonly RequestDelegate _next;

        public PasswordSetupMiddleware(RequestDelegate next) => _next = next;

        public async Task InvokeAsync(HttpContext context)
        {
            var path = context.Request.Path.Value ?? string.Empty;

            // Catalog browse stays open (same as guests); writes still require a finished password setup.
            var marketplaceBrowse =
                HttpMethods.IsGet(context.Request.Method)
                && path.StartsWith("/api/marketplace", StringComparison.OrdinalIgnoreCase);

            if (context.User.Identity?.IsAuthenticated != true
                || marketplaceBrowse
                || ExemptPrefixes.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
            {
                await _next(context);
                return;
            }

            var setupRequired = string.Equals(context.User.FindFirst("PasswordSetupRequired")?.Value, "true", StringComparison.OrdinalIgnoreCase) || string.Equals(context.User.FindFirst("MustChangePassword")?.Value, "true", StringComparison.OrdinalIgnoreCase);

            if (!setupRequired)
            {
                await _next(context);
                return;
            }

            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new
            {
                message = "Please set a new permanent password before using the platform.",
                requiresPasswordChange = true,
                passwordSetupStatus = "PASSWORD_SETUP_REQUIRED",
                redirectTo = "/setup-password"
            });
        }
    }
}
