using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Upstart.Constants;
using Upstart.Models.Platform;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    /// <summary>Verification admin + shared status/safety endpoints.</summary>
    [ApiController]
    [Route("api/verification")]
    public class VerificationController : ControllerBase
    {
        private readonly IProfileService _profileService;
        private readonly IVerificationStatusService _verificationStatus;

        public VerificationController(
            IProfileService profileService,
            IVerificationStatusService verificationStatus)
        {
            _profileService = profileService;
            _verificationStatus = verificationStatus;
        }

        // ---------- Authenticated user ----------

        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> GetMyStatus()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var state = await _verificationStatus.GetVerificationStateAsync(userId);
            return Ok(state);
        }

        /// <summary>Structured safety check for messaging / interaction with another user.</summary>
        [HttpGet("safety/{targetUserId}")]
        [Authorize]
        public async Task<IActionResult> CheckInteractionSafety(string targetUserId)
        {
            var result = await _verificationStatus.EvaluateInteractionAsync(targetUserId);
            return Ok(new
            {
                allowed = result.Allowed,
                reasonCode = result.ReasonCode,
                verificationStatus = result.VerificationStatus,
                isRejected = result.IsRejected,
                isVerified = result.IsVerified,
                message = result.Message,
                status = result.Allowed ? "Allowed" : "Blocked"
            });
        }

        /// <summary>Structured safety check for financial / booking transactions.</summary>
        [HttpGet("transaction-safety/{requiredUserId}")]
        [Authorize]
        public async Task<IActionResult> CheckTransactionSafety(string requiredUserId)
        {
            var result = await _verificationStatus.EvaluateTransactionAsync(requiredUserId);
            return Ok(new
            {
                allowed = result.Allowed,
                reasonCode = result.ReasonCode,
                verificationStatus = result.VerificationStatus,
                isRejected = result.IsRejected,
                isVerified = result.IsVerified,
                message = result.Message,
                status = result.Allowed ? "Allowed" : "Blocked"
            });
        }

        // ---------- Admin ----------

        [HttpGet("pending")]
        [Authorize(Policy = "Dashboard:admin")]
        public async Task<IActionResult> GetPending()
        {
            var items = await _profileService.GetPendingVerificationsAsync();
            return Ok(new { count = items.Count, items });
        }

        [HttpGet("non-verified")]
        [Authorize(Policy = "Dashboard:admin")]
        public async Task<IActionResult> GetNonVerified()
        {
            var items = await _profileService.GetNonVerifiedUsersAsync();
            return Ok(new { count = items.Count, items });
        }

        [HttpGet("unverified")]
        [Authorize(Policy = "Dashboard:admin")]
        public async Task<IActionResult> GetUnverified()
        {
            var items = await _verificationStatus.ListByEffectiveStatusAsync(EffectiveVerificationStatus.Unverified);
            return Ok(new { count = items.Count, items });
        }

        [HttpGet("verified")]
        [Authorize(Policy = "Dashboard:admin")]
        public async Task<IActionResult> GetVerified()
        {
            var items = await _profileService.GetVerifiedUsersAsync();
            return Ok(new { count = items.Count, items });
        }

        [HttpGet("rejected")]
        [Authorize(Policy = "Dashboard:admin")]
        public async Task<IActionResult> GetRejected()
        {
            var items = await _profileService.GetRejectedUsersAsync();
            return Ok(new { count = items.Count, items });
        }

        [HttpGet("all")]
        [Authorize(Policy = "Dashboard:admin")]
        public async Task<IActionResult> GetAll()
        {
            var items = await _profileService.GetAllVerificationRecordsAsync();
            return Ok(new { count = items.Count, items });
        }

        [HttpGet("users/{userId}")]
        [Authorize(Policy = "Dashboard:admin")]
        public async Task<IActionResult> GetUserState(string userId)
        {
            try
            {
                var state = await _verificationStatus.GetVerificationStateAsync(userId);
                return Ok(state);
            }
            catch (InvalidOperationException ex)
            {
                return NotFound(new { success = false, message = ex.Message });
            }
        }

        [HttpGet("users/{userId}/documents")]
        [Authorize(Policy = "Dashboard:admin")]
        public async Task<IActionResult> GetDocuments(string userId)
        {
            try
            {
                var docs = await _verificationStatus.GetVerificationDocumentsAsync(userId);
                return Ok(docs);
            }
            catch (InvalidOperationException ex)
            {
                return NotFound(new { success = false, message = ex.Message });
            }
        }

        [HttpGet("users/{userId}/rejections")]
        [Authorize(Policy = "Dashboard:admin")]
        public async Task<IActionResult> GetRejectionHistory(string userId)
        {
            var items = await _verificationStatus.GetRejectionHistoryAsync(userId);
            return Ok(new { count = items.Count, items });
        }

        [HttpPost("approve")]
        [Authorize(Policy = "Dashboard:admin")]
        public async Task<IActionResult> Approve([FromBody] ApproveVerificationRequest request) =>
            await ExecuteReviewAsync(request.UserId, approve: true, request.Notes);

        [HttpPost("reject")]
        [Authorize(Policy = "Dashboard:admin")]
        public async Task<IActionResult> Reject([FromBody] RejectVerificationRequest request) =>
            await ExecuteReviewAsync(request.UserId, approve: false, request.Reason);

        private async Task<IActionResult> ExecuteReviewAsync(string userId, bool approve, string? notes)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return BadRequest(new { success = false, message = "UserId is required." });
            }

            try
            {
                var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
                var result = await _profileService.VerifyProfileAsync(adminId, new VerifyProfileRequest
                {
                    UserId = userId,
                    Approve = approve,
                    Notes = notes
                });
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }
    }
}
