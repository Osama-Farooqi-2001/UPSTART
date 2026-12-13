using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Upstart.Constants;
using Upstart.Models.Auth;
using Upstart.Models.Platform;
using Upstart.Services.Auth;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/admin")]
    [Authorize(Policy = "Dashboard:admin")]
    public class AdminController : ControllerBase
    {
        private readonly IProfileService _profileService;
        private readonly IUserAdminService _userAdminService;
        private readonly IPlatformStoredProcedureService _storedProcedures;
        private readonly IUserRegistrationService _registrationService;
        private readonly IWebHostEnvironment _env;

        public AdminController(IProfileService profileService,IUserAdminService userAdminService,IPlatformStoredProcedureService storedProcedures,IUserRegistrationService registrationService,IWebHostEnvironment env)
        {
            _profileService = profileService;
            _userAdminService = userAdminService;
            _storedProcedures = storedProcedures;
            _registrationService = registrationService;
            _env = env;
        }

        /// <summary>
        /// Manage Users grid — supports role filter, search, and pagination.
        /// Super Admin accounts are never returned.
        /// </summary>
        [HttpGet("users")]
        public async Task<IActionResult> GetAllUsers([FromQuery] string? role = null,[FromQuery] string? search = null,[FromQuery] string? verificationStatus = null,[FromQuery] int page = 1,[FromQuery] int pageSize = 50)
        {
            var query = new ManageUsersQuery
            {
                Role = role,
                Search = search,
                VerificationStatus = verificationStatus,
                Page = page,
                PageSize = pageSize
            };

            var (totalCount, items) = await _userAdminService.GetManageUsersAsync(query);

            var safePage = Math.Max(1, page);

            var safeSize = Math.Clamp(pageSize <= 0 ? 50 : pageSize, 1, 500);

            var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)safeSize);

            return Ok(new
            {
                count = totalCount,
                page = safePage,
                pageSize = safeSize,
                totalPages,
                items
            });
        }

        /// <summary>Export Manage Users to Excel (same filters / Super Admin visibility as the grid).</summary>
        [HttpGet("users/export")]
        public async Task<IActionResult> ExportUsers([FromQuery] string? role = null,[FromQuery] string? search = null,[FromQuery] string? verificationStatus = null)
        {
            var bytes = await _userAdminService.ExportManageUsersExcelAsync(new ManageUsersQuery
            {
                Role = role,
                Search = search,
                VerificationStatus = verificationStatus
            });

            var fileName = $"manage-users-{DateTime.UtcNow:yyyyMMdd-HHmmss}.xlsx";
            
            return File(bytes,"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",fileName);
        }

        /// <summary>Activate or deactivate a user account (login respects IsActive immediately).</summary>
        [HttpPut("users/{userId}/active")]
        public async Task<IActionResult> SetUserActive(string userId, [FromBody] SetUserActiveRequest request)
        {
            if (request == null)
            {
                return BadRequest(new { success = false, message = "Request body is required." });
            }

            try
            {
                var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

                var result = await _userAdminService.SetUserActiveAsync(actorId, userId, request.IsActive);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Admin creates a user account and emails welcome + username + password.
        /// </summary>
        [HttpPost("users")]
        public async Task<IActionResult> CreateUser([FromBody] AdminCreateUserRequest request)
        {
            if (request == null)
            {
                return BadRequest(new { success = false, message = "User details are required." });
            }

            // Blank password means "auto-generate" — clear before validation edge cases.
            if (string.IsNullOrWhiteSpace(request.Password))
            {
                request.Password = null;
            }

            if (!ModelState.IsValid)
            {
                var firstError = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m))
                    ?? "Please check the user details.";
                return BadRequest(new { success = false, message = firstError });
            }

            try
            {
                var createdBy =
                    User.FindFirstValue(ClaimTypes.Name)
                    ?? User.FindFirstValue(ClaimTypes.Email)
                    ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? "ADMIN";

                var result = await _registrationService.CreateByAdminAsync(request, createdBy);

                return Ok(new
                {
                    success = true,
                    message = result.PopupMessage,
                    emailSent = result.EmailSent,
                    username = result.Username,
                    email = result.Email,
                    requiresPasswordChange = true,
                    passwordSetupStatus = "PASSWORD_SETUP_REQUIRED"
                });
            }
            catch (InvalidOperationException ex)
            {
                var message = ex.Message;
                if (message.Contains("already registered", StringComparison.OrdinalIgnoreCase)
                    || message.Contains("already exists", StringComparison.OrdinalIgnoreCase)
                    || message.Contains("already taken", StringComparison.OrdinalIgnoreCase))
                {
                    return Conflict(new { success = false, message });
                }

                return BadRequest(new { success = false, message });
            }
            catch (Exception)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Unable to create the user. Please try again."
                });
            }
        }

        /// <summary>Full profile + documents + rejection history for Manage Users / verification panel.</summary>
        [HttpGet("users/{userId}/profile")]
        public async Task<IActionResult> GetUserProfile(string userId)
        {
            try
            {

                var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

                var result = await _profileService.GetAdminUserProfileAsync(actorId, userId);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        /// <summary>Stream a user's private CNIC PDF (front or back) for admin review.</summary>
        [HttpGet("users/{userId}/documents/cnic-front")]
        [HttpGet("users/{userId}/documents/cnic-back")]
        public async Task<IActionResult> DownloadUserCnicDocument(string userId)
        {
            var path = Request.Path.Value ?? string.Empty;

            var side = path.EndsWith("cnic-back", StringComparison.OrdinalIgnoreCase) ? "back" : "front";

            var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

            try
            {
                var file = await _profileService.OpenPrivateCnicAsync(actorId, userId, side, _env);

                if (file == null)
                {
                    return NotFound(new { success = false, message = "Document not found." });
                }

                return File(file.Value.Stream, file.Value.ContentType, file.Value.FileName);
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

        /// <summary>Stream a user's private NTN document for admin review.</summary>
        [HttpGet("users/{userId}/documents/ntn")]
        public async Task<IActionResult> DownloadUserNtnDocument(string userId)
        {
            var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

            try
            {
                var file = await _profileService.OpenPrivateNtnAsync(actorId, userId, _env);
                if (file == null)
                {
                    return NotFound(new { success = false, message = "NTN document not found." });
                }

                return File(file.Value.Stream, file.Value.ContentType, file.Value.FileName);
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

        /// <summary>Admin edit of permitted profile fields (not password / verification flags).</summary>
        [HttpPut("users/{userId}/profile")]
        public async Task<IActionResult> UpdateUserProfile(string userId, [FromBody] UpdateProfileRequest request)
        {
            if (request == null)
            {
                return BadRequest(new { success = false, message = "Request body is required." });
            }

            try
            {
                var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

                var result = await _profileService.UpdateAdminUserProfileAsync(actorId, userId, request);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpGet("verifications/pending")]
        public async Task<IActionResult> GetPendingVerifications()
        {
            var items = await _profileService.GetPendingVerificationsAsync();

            return Ok(new { count = items.Count, items });
        }

        [HttpGet("verifications/non-verified")]
        public async Task<IActionResult> GetNonVerifiedUsers()
        {
            var items = await _profileService.GetNonVerifiedUsersAsync();

            return Ok(new { count = items.Count, items });
        }

        [HttpGet("verifications/all")]
        public async Task<IActionResult> GetAllVerificationRecords()
        {
            var items = await _profileService.GetAllVerificationRecordsAsync();

            return Ok(new { count = items.Count, items });
        }

        [HttpGet("verifications/verified")]
        public async Task<IActionResult> GetVerifiedUsers()
        {
            var items = await _profileService.GetVerifiedUsersAsync();

            return Ok(new { count = items.Count, items });
        }

        [HttpGet("verifications/rejected")]
        public async Task<IActionResult> GetRejectedUsers()
        {
            var items = await _profileService.GetRejectedUsersAsync();

            return Ok(new { count = items.Count, items });
        }

        [HttpGet("verifications/unverified")]
        public async Task<IActionResult> GetUnverifiedUsers([FromServices] IVerificationStatusService verificationStatus)
        {
            var items = await verificationStatus.ListByEffectiveStatusAsync(EffectiveVerificationStatus.Unverified);

            return Ok(new { count = items.Count, items });
        }

        [HttpPost("verifications/approve")]
        public async Task<IActionResult> ApproveVerification([FromBody] ApproveVerificationRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.UserId))
            {
                return BadRequest(new { message = "UserId is required." });
            }

            try
            {
                var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var result = await _profileService.VerifyProfileAsync(adminId, new VerifyProfileRequest
                {
                    UserId = request.UserId,
                    Approve = true,
                    Notes = request.Notes
                });
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("verifications/reject")]
        public async Task<IActionResult> RejectVerification([FromBody] RejectVerificationRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.UserId) || string.IsNullOrWhiteSpace(request.Reason))
            {
                return BadRequest(new { message = "UserId and reason are required." });
            }

            try
            {
                var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
                var result = await _profileService.VerifyProfileAsync(adminId, new VerifyProfileRequest
                {
                    UserId = request.UserId,
                    Approve = false,
                    Notes = request.Reason
                });
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("verifications/review")]
        public async Task<IActionResult> ReviewVerification([FromBody] VerifyProfileRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.UserId))
            {
                return BadRequest(new { message = "UserId is required." });
            }

            try
            {
                var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
                var result = await _profileService.VerifyProfileAsync(adminId, request);
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("reports/users")]
        public async Task<IActionResult> GetUserReport([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate)
        {
            var report = await _storedProcedures.GetUserReportAsync(fromDate, toDate);
            return Ok(report ?? new UserReportDto());
        }

        [HttpGet("reports/bookings")]
        public async Task<IActionResult> GetBookingReport([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate)
        {
            var rows = await _storedProcedures.GetBookingReportAsync(fromDate, toDate);
            return Ok(new { count = rows.Count, items = rows });
        }

        [HttpGet("reports/vendors")]
        public Task<IActionResult> GetVendorReport([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate) => GetUserReport(fromDate, toDate);

        [HttpGet("reports/mentors")]
        public Task<IActionResult> GetMentorReport([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate) => GetUserReport(fromDate, toDate);
    }
}
