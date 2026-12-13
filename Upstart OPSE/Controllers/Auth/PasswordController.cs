using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Upstart.Constants;
using Upstart.Helpers;
using Upstart.Models.Auth;
using Upstart.Services.Auth;

namespace Upstart.Controllers.Auth
{
    [ApiController]
    [Route("api/auth")]
    public class PasswordController : ControllerBase
    {
        private readonly IPasswordResetService _passwordResetService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IJwtTokenService _jwtTokenService;
        private readonly IRoleService _roleService;
        private readonly IProfileCompletionService _profileCompletion;

        public PasswordController(IPasswordResetService passwordResetService,UserManager<ApplicationUser> userManager,IJwtTokenService jwtTokenService,IRoleService roleService,IProfileCompletionService profileCompletion)
        {
            _passwordResetService = passwordResetService;
            _userManager = userManager;
            _jwtTokenService = jwtTokenService;
            _roleService = roleService;
            _profileCompletion = profileCompletion;
        }

        /// <summary>Step 1 — email a 6-digit reset OTP (same pattern as signup).</summary>
        [HttpPost("forgot-password")]
        [HttpPost("password/forgot")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest model)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState
                    .Where(kvp => kvp.Value?.Errors.Count > 0)
                    .SelectMany(kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage))
                    .Where(m => !string.IsNullOrWhiteSpace(m))
                    .Distinct()
                    .ToList();

                return BadRequest(new
                {
                    success = false,
                    message = errors.FirstOrDefault() ?? "A valid email is required."
                });
            }

            try
            {
                var ip = ClientIpResolver.GetClientIp(HttpContext);
                var result = await _passwordResetService.SendResetOtpAsync(model.Email, ip);

                if (!result.OtpSent)
                {
                    return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                    {
                        success = false,
                        message = result.Message,
                        otpSent = false,
                        sessionId = result.SessionId,
                        email = result.Email,
                        expiresInMinutes = result.ExpiresInMinutes,
                        expiresAtUtc = result.ExpiresAtUtc
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = result.Message,
                    otpSent = true,
                    sessionId = result.SessionId,
                    email = result.Email,
                    expiresInMinutes = result.ExpiresInMinutes,
                    expiresAtUtc = result.ExpiresAtUtc,
                    nextStep = "Enter the 6-digit code from your email to continue."
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, otpSent = false, message = ex.Message });
            }
        }

        /// <summary>Step 2 — verify the emailed reset OTP.</summary>
        [HttpPost("password/verify-otp")]
        [HttpPost("verify-otp")]
        public async Task<IActionResult> VerifyResetOtp([FromBody] VerifyOtpRequest model)
        {
            if (string.IsNullOrWhiteSpace(model?.Email))
            {
                return BadRequest(new { success = false, message = "Email is required." });
            }

            var otp = model.GetOtp();
            if (string.IsNullOrWhiteSpace(otp))
            {
                return BadRequest(new { success = false, message = "Verification code is required." });
            }

            var purpose = (model.Purpose ?? "reset-password").Trim().ToLowerInvariant();

            if (purpose is "signup" or "register")
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Use /api/auth/signup/verify for signup verification."
                });
            }

            try
            {
                var ip = ClientIpResolver.GetClientIp(HttpContext);

                var result = await _passwordResetService.VerifyResetOtpAsync(model.Email, model.SessionId, otp, ip);

                return Ok(new
                {
                    success = true,
                    resetAllowed = result.ResetAllowed,
                    sessionId = result.SessionId,
                    email = result.Email,
                    message = result.Message,
                    redirectTo = $"/reset-password?email={Uri.EscapeDataString(result.Email)}&sessionId={Uri.EscapeDataString(result.SessionId)}"
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        /// <summary>Step 3 — set a new permanent password after OTP verification.</summary>
        [HttpPost("reset-password")]
        [HttpPost("password/reset")]
        public async Task<IActionResult> ResetPasswordAfterOtp([FromBody] ResetPasswordRequest model)
        {
            if (model == null)
            {
                return BadRequest(new { success = false, message = "Request body is required." });
            }

            try
            {
                var ip = ClientIpResolver.GetClientIp(HttpContext);
                await _passwordResetService.ResetPasswordAfterOtpAsync(model, ip);

                return Ok(new
                {
                    success = true,
                    message = "Password updated. You can now sign in with your new password.",
                    requiresPasswordChange = false
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// First-login permanent password. Caller must already be authenticated with the
        /// temporary password (JWT). Body is new + confirm only — never currentPassword.
        /// </summary>
        [Authorize]
        [HttpPost("setup-password")]
        [HttpPost("password/setup")]
        public async Task<IActionResult> SetupPassword([FromBody] SetupPasswordRequest model)
        {
            if (!ModelState.IsValid)
            {
                var message = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m))
                    ?? "Please check your password details.";

                return BadRequest(new { success = false, message });
            }

            try
            {
                var user = await GetAuthenticatedUserAsync();
                if (user == null)
                {
                    return Unauthorized(new { success = false, message = "Please log in first." });
                }

                // Temp password was already verified at login; do not re-check it here.
                var ip = ClientIpResolver.GetClientIp(HttpContext);

                await _passwordResetService.SetupPasswordAsync(user, model, ip);

                return Ok(await BuildPasswordUpdatedResponseAsync(user.Id,"Permanent password set. You can continue using the platform."));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [Authorize]
        [HttpPost("change-password")]
        [HttpPost("password/change")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest model)
        {
            if (!ModelState.IsValid)
            {
                var message = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m))
                    ?? "Please check your password details.";

                return BadRequest(new { success = false, message });
            }

            try
            {
                var user = await GetAuthenticatedUserAsync();
                if (user == null)
                {
                    return Unauthorized(new { success = false, message = "Please log in first." });
                }

                var ip = ClientIpResolver.GetClientIp(HttpContext);

                await _passwordResetService.ChangePasswordAsync(user, model, ip);

                return Ok(await BuildPasswordUpdatedResponseAsync(user.Id,"Password updated. You can keep using the app with your new password."));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        private async Task<ApplicationUser?> GetAuthenticatedUserAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return null;
            }

            return await _userManager.FindByIdAsync(userId);
        }

        /// <summary>
        /// Issues a fresh JWT with passwordSetupRequired=false so the client is not stuck
        /// on the setup page with a stale MustChangePassword claim from the login token.
        /// </summary>
        private async Task<object> BuildPasswordUpdatedResponseAsync(string userId, string message)
        {
            var freshUser = await _userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("Account not found.");

            var isSuperAdmin = await _roleService.IsSuperAdminAsync(freshUser.Id);

            var role = await _roleService.GetUserRoleAsync(freshUser.Id);

            if (string.IsNullOrWhiteSpace(role) && isSuperAdmin)
            {
                role = AppRoles.Admin;
            }

            var (token, expiration) = await _jwtTokenService.CreateTokenAsync(freshUser, role, isSuperAdmin, passwordSetupRequired: false);

            var requiresProfileCompletion = !isSuperAdmin && await _profileCompletion.RequiresProfileCompletionAsync(freshUser.Id);

            var dashboardRoute = isSuperAdmin ? "/dashboard/admin" : requiresProfileCompletion ? "/profile/complete" : _roleService.GetDashboardRoute(role);

            return new
            {
                success = true,
                message,
                token,
                expiration,
                role,
                userId = freshUser.Id,
                username = freshUser.UserName ?? string.Empty,
                isSuperAdmin,
                dashboardRoute,
                requiresPasswordChange = false,
                passwordSetupRequired = false,
                requiresProfileCompletion,
                profileCompletionRequired = requiresProfileCompletion
            };
        }
    }
}
