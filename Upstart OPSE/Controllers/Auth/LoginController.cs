using Microsoft.AspNetCore.Mvc;
using Upstart.Constants;
using Upstart.Helpers;
using Upstart.Models.Auth;
using Upstart.Services.Auth;

namespace Upstart.Controllers.Auth
{
    [ApiController]
    [Route("api/auth")]
    public class LoginController : ControllerBase
    {
        private readonly ILoginService _loginService;

        public LoginController(ILoginService loginService)
        {
            _loginService = loginService;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginModel model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var ipAddress = ClientIpResolver.GetClientIp(HttpContext);
                var response = await _loginService.LoginAsync(model, ipAddress);

                var redirectTo = response.RequiresPasswordChange ? "/setup-password" : response.RequiresProfileCompletion ? "/profile/complete" : response.DashboardRoute;

                return Ok(new
                {
                    token = response.Token,
                    expiration = response.Expiration,
                    userId = response.UserId,
                    id = response.UserId,
                    role = response.Role,
                    username = response.Username,
                    isSuperAdmin = response.IsSuperAdmin,
                    dashboardRoute = response.DashboardRoute,
                    requiresProfileCompletion = response.RequiresProfileCompletion,
                    requiresPasswordChange = response.RequiresPasswordChange,
                    passwordSetupStatus = response.PasswordSetupStatus,
                    redirectTo,
                    accessibleDashboards = response.IsSuperAdmin
                        ? AppRoles.All
                        : new[] { response.Role }
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Login failed.", details = ex.Message });
            }
        }
    }
}
