using Microsoft.AspNetCore.Mvc;
using Upstart.Constants;
using Upstart.Helpers;
using Upstart.Models.Auth;
using Upstart.Services.Auth;

namespace Upstart.Controllers.Auth
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly ISignupOtpService _signupOtpService;
        private readonly IPasswordResetService _passwordResetService;

        public AuthController(ISignupOtpService signupOtpService,IPasswordResetService passwordResetService)
        {
            _signupOtpService = signupOtpService;
            _passwordResetService = passwordResetService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterModel model)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Where(x => x.Value?.Errors.Count > 0).ToDictionary(x => x.Key, x => x.Value!.Errors.Select(e => e.ErrorMessage).ToArray());

                var firstError = errors.Values.SelectMany(v => v).FirstOrDefault()
                    ?? "Please check your registration details.";

                return BadRequest(new
                {
                    success = false,
                    message = firstError,
                    errors
                });
            }

            try
            {
                var ip = ClientIpResolver.GetClientIp(HttpContext);
                var result = await _signupOtpService.StartSignupAsync(model, ip);

                if (!result.OtpSent)
                {
                    return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                    {
                        success = false,
                        message = result.Message,
                        otpSent = false,
                        sessionId = result.SessionId,
                        email = result.Email,
                        username = result.Username,
                        expiresInMinutes = result.ExpiresInMinutes,
                        expiresAtUtc = result.ExpiresAtUtc,
                        requiresVerification = true
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = result.Message,
                    otpSent = true,
                    sessionId = result.SessionId,
                    email = result.Email,
                    username = result.Username,
                    expiresInMinutes = result.ExpiresInMinutes,
                    expiresAtUtc = result.ExpiresAtUtc,
                    requiresVerification = true
                });
            }
            catch (InvalidOperationException ex)
            {
                return ex.Message switch
                {
                    "Username is already taken." => Conflict(new { success = false, message = ex.Message }),
                    "Email is already registered." => Conflict(new { success = false, message = ex.Message }),
                    "Invalid role selected." => BadRequest(new { success = false, message = ex.Message }),
                    _ when ex.Message.Contains("valid email", StringComparison.OrdinalIgnoreCase)
                        => BadRequest(new { success = false, message = ex.Message }),
                    _ => BadRequest(new { success = false, message = ex.Message })
                };
            }
            catch (Exception)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Unable to start registration. Please try again."
                });
            }
        }

        [HttpPost("signup/verify")]
        public async Task<IActionResult> VerifySignup([FromBody] SignupVerifyRequest model)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState
                    .Where(x => x.Value?.Errors.Count > 0)
                    .SelectMany(x => x.Value!.Errors.Select(e => e.ErrorMessage))
                    .Where(m => !string.IsNullOrWhiteSpace(m))
                    .Distinct()
                    .ToList();

                return BadRequest(new
                {
                    success = false,
                    message = errors.FirstOrDefault() ?? "Please check your verification details."
                });
            }

            if (string.IsNullOrWhiteSpace(model.GetOtp()))
            {
                return BadRequest(new { success = false, message = "Verification code is required." });
            }

            try
            {
                var ip = ClientIpResolver.GetClientIp(HttpContext);
                var auth = await _signupOtpService.VerifyAndRegisterAsync(model, ip);

                // Non-admins must finish /profile/complete first; Admin / SuperAdmin skip it.
                var redirectTo = auth.RequiresProfileCompletion ? "/profile/complete" : auth.DashboardRoute;

                return Ok(new
                {
                    success = true,
                    message = auth.RequiresProfileCompletion
                        ? "Email verified and account created. Please complete your profile to continue."
                        : "Email verified and account created. Your account is ready.",
                    token = auth.Token,
                    expiration = auth.Expiration,
                    role = auth.Role,
                    userId = auth.UserId,
                    username = auth.Username,
                    isSuperAdmin = auth.IsSuperAdmin,
                    dashboardRoute = auth.DashboardRoute,
                    redirectTo,
                    requiresProfileCompletion = auth.RequiresProfileCompletion
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
            catch (Exception)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Unable to complete registration. Please try again."
                });
            }
        }

        /// <summary>Resend signup OTP, or forgot-password OTP when purpose is reset.</summary>
        [HttpPost("resend-otp")]
        public async Task<IActionResult> ResendOtp([FromBody] ResendSignupOtpRequest model)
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

            var purpose = (model.Purpose ?? "signup").Trim().ToLowerInvariant();
            var ip = ClientIpResolver.GetClientIp(HttpContext);

            try
            {
                if (purpose is "reset-password" or "forgotpassword" or "passwordreset" or "forgot-password")
                {
                    var reset = await _passwordResetService.ResendResetOtpAsync(model.Email, model.SessionId, ip);
                    if (!reset.OtpSent)
                    {
                        return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                        {
                            success = false,
                            message = reset.Message,
                            otpSent = false,
                            sessionId = reset.SessionId,
                            email = reset.Email,
                            expiresInMinutes = reset.ExpiresInMinutes,
                            expiresAtUtc = reset.ExpiresAtUtc
                        });
                    }

                    return Ok(new
                    {
                        success = true,
                        message = reset.Message,
                        otpSent = true,
                        sessionId = reset.SessionId,
                        email = reset.Email,
                        expiresInMinutes = reset.ExpiresInMinutes,
                        expiresAtUtc = reset.ExpiresAtUtc
                    });
                }

                var result = await _signupOtpService.ResendOtpAsync(model.Email, model.SessionId, ip);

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
                    expiresAtUtc = result.ExpiresAtUtc
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpGet("roles")]
        public Task<IActionResult> GetRoles()
        {
            // Always return the canonical catalog — never raw DB duplicates / casing variants.
            return Task.FromResult<IActionResult>(Ok(AppRoles.All.ToList()));
        }
    }
}
