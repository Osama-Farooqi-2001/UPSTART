using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Upstart.Models.Platform;
using Upstart.Services.Auth;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/profiles")]
    [Authorize]
    public class ProfilesController : ControllerBase
    {
        private readonly IProfileService _profileService;
        private readonly IBankAccountService _bankAccountService;
        private readonly IServiceOfferingService _serviceOfferingService;
        private readonly IRoleService _roleService;
        private readonly ISuperAdminGuardService _superAdminGuard;
        private readonly IWebHostEnvironment _env;

        public ProfilesController(IProfileService profileService,IBankAccountService bankAccountService,IServiceOfferingService serviceOfferingService,IRoleService roleService,ISuperAdminGuardService superAdminGuard,IWebHostEnvironment env)
        {
            _profileService = profileService;
            _bankAccountService = bankAccountService;
            _serviceOfferingService = serviceOfferingService;
            _roleService = roleService;
            _superAdminGuard = superAdminGuard;
            _env = env;
        }

        [HttpGet("me")]
        public async Task<IActionResult> GetMyProfile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var profile = await _profileService.GetMyProfileAsync(userId);

            return Ok(profile);
        }

        [HttpGet("me/requirements")]
        [HttpGet("me/completion-status")]
        public async Task<IActionResult> GetMyProfileRequirements()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var status = await _profileService.GetProfileCompletionStatusAsync(userId);

            return Ok(status);
        }

        [HttpGet("me/bank-account")]
        public async Task<IActionResult> GetMyBankAccount()
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var account = await _bankAccountService.GetMyBankAccountAsync(userId);

                return Ok(new { success = true, bankAccount = account });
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

        [HttpPut("me/bank-account")]
        public async Task<IActionResult> UpsertMyBankAccount([FromBody] BankAccountRequest request)
        {
            if (!ModelState.IsValid)
            {
                var message = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault(m => !string.IsNullOrWhiteSpace(m)) ?? "Invalid bank account details."; return BadRequest(new { success = false, message });
            }

            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var account = await _bankAccountService.UpsertMyBankAccountAsync(userId, request);
                return Ok(new
                {
                    success = true,
                    message = "Bank account details saved.",
                    alert = "Bank account details saved.",
                    bankAccount = account
                });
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

        [HttpGet("me/documents/cnic-front")]
        [HttpGet("me/documents/cnic-back")]
        public async Task<IActionResult> DownloadMyCnicDocument()
        {
            var path = Request.Path.Value ?? string.Empty;

            var side = path.EndsWith("cnic-back", StringComparison.OrdinalIgnoreCase) ? "back" : "front";

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            try
            {
                var file = await _profileService.OpenPrivateCnicAsync(userId, userId, side, _env);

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
        }

        [HttpGet("me/documents/ntn")]
        public async Task<IActionResult> DownloadMyNtnDocument()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            try
            {
                var file = await _profileService.OpenPrivateNtnAsync(userId, userId, _env);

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
        }

        [HttpPut("me")]
        public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateProfileRequest request)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var profile = await _profileService.UpdateProfileAsync(userId, request);

                return Ok(new
                {
                    success = true,
                    message = "Profile changes saved.",
                    alert = "Profile changes saved.",
                    profile
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpGet("me/pricing")]
        public async Task<IActionResult> GetMyPricing()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var role = await _roleService.GetUserRoleAsync(userId);

            if (!ServiceOfferingService.IsServiceProviderRole(role))
            {
                return Ok(new { count = 0, items = Array.Empty<object>(), pricing = Array.Empty<object>(), allowed = false });
            }

            var items = await _serviceOfferingService.GetMyOfferingsAsync(userId);

            return Ok(new { count = items.Count, items, pricing = items, allowed = true });
        }

        [HttpPut("me/pricing")]
        public async Task<IActionResult> UpdateMyPricing([FromBody] UpdatePricingRequest? batchRequest)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var role = await _roleService.GetUserRoleAsync(userId);

                if (!ServiceOfferingService.IsServiceProviderRole(role))
                {
                    return BadRequest(new { message = "Entrepreneurs cannot manage service offerings or pricing." });
                }

                var packages = batchRequest?.Items?.Where(i => !string.IsNullOrWhiteSpace(i.ResolvedTitle)).ToList();

                if (packages == null || packages.Count == 0)
                {
                    return BadRequest(new { message = "At least one pricing item with a title is required." });
                }

                var savedAsDraft = batchRequest?.ResolveSavedAsDraft ?? true;
                var all = await _serviceOfferingService.SyncMyPricingPackagesAsync(userId,role,packages,savedAsDraft);

                return Ok(new
                {
                    success = true,
                    message = "Pricing changes saved.",
                    alert = "Pricing changes saved.",
                    count = all.Count,
                    items = all,
                    pricing = all,
                    savedAsDraft
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("me/profile-image")]
        [HttpPost("me/avatar")]
        [RequestSizeLimit(5 * 1024 * 1024)]
        public async Task<IActionResult> UploadProfileImage(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { message = "Profile image file is required." });
            }

            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var url = await _profileService.UploadProfileImageAsync(userId, file, _env);

                return Ok(new
                {
                    success = true,
                    message = "Profile picture updated.",
                    alert = "Profile picture updated.",
                    profileImageUrl = url,
                    profile = await _profileService.GetMyProfileAsync(userId)
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpDelete("me/profile-image")]
        [HttpDelete("me/avatar")]
        public async Task<IActionResult> RemoveProfileImage()
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                await _profileService.RemoveProfileImageAsync(userId);

                return Ok(new
                {
                    success = true,
                    message = "Profile picture removed.",
                    alert = "Profile picture removed.",
                    profile = await _profileService.GetMyProfileAsync(userId)
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        // Always writes to the signed-in user's own profile. The request limit leaves room for
        // multipart overhead so a file at the 5 MB limit is not rejected with 413.
        [HttpPost("me/banner-image")]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> UploadBannerImage(IFormFile file)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var url = await _profileService.UploadBannerImageAsync(userId, file, _env);

                return Ok(new
                {
                    success = true,
                    message = "Banner updated.",
                    alert = "Banner updated.",
                    bannerImageUrl = url,
                    profile = await _profileService.GetMyProfileAsync(userId)
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("me/documents")]
        [HttpPost("me/documents/ntn")]
        [HttpPost("me/ntn")]
        [HttpPost("me/cnic")]
        [HttpPost("me/cnic-front")]
        [HttpPost("me/cnic-back")]
        [RequestSizeLimit(10 * 1024 * 1024)]
        public async Task<IActionResult> UploadDocument(
            IFormFile file,
            [FromQuery] string? type = "cnic",
            [FromQuery] string? side = null)
        {
            var path = Request.Path.Value ?? string.Empty;
            var resolvedType = (type ?? "cnic").Trim().ToLowerInvariant();
            var resolvedSide = (side ?? "front").Trim().ToLowerInvariant();

            if (path.EndsWith("/ntn", StringComparison.OrdinalIgnoreCase) || path.EndsWith("/me/ntn", StringComparison.OrdinalIgnoreCase) || resolvedType is "ntn" or "ntn-document" or "ntndocument")
            {
                resolvedType = "ntn";
            }
            else if (path.EndsWith("cnic-back", StringComparison.OrdinalIgnoreCase) || resolvedType is "cnic-back" or "back")
            {
                resolvedType = "cnic";
                resolvedSide = "back";
            }
            else if (path.EndsWith("cnic-front", StringComparison.OrdinalIgnoreCase) || resolvedType is "cnic-front" or "front" or "cnic")
            {
                resolvedType = "cnic";
                resolvedSide = "front";
            }

            if (resolvedType is not ("cnic" or "ntn"))
            {
                return BadRequest(new
                {
                    message = "Supported document types: cnic, cnic-front, cnic-back, ntn."
                });
            }

            if (file == null || file.Length == 0)
            {
                return BadRequest(new { message = "Document file is required." });
            }

            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                if (resolvedType == "ntn")
                {
                    var ntnUrl = await _profileService.UploadNtnDocumentAsync(userId, file, _env);

                    const string ntnMsg = "NTN document uploaded.";
                    return Ok(new
                    {
                        success = true,
                        message = ntnMsg,
                        alert = ntnMsg,
                        type = "ntn",
                        ntnDocumentUrl = ntnUrl,
                        documentUrl = ntnUrl,
                        hasNtnDocument = true
                    });
                }

                var url = await _profileService.UploadCnicAsync(userId, file, _env, resolvedSide);
                var msg = resolvedSide == "back" ? "CNIC back document uploaded." : "CNIC front document uploaded.";
                return Ok(new
                {
                    success = true,
                    message = msg,
                    alert = msg,
                    type = resolvedType,
                    side = resolvedSide,
                    cnicDocumentUrl = resolvedSide == "back" ? null : url,
                    cnicFrontDocumentUrl = resolvedSide == "back" ? null : url,
                    cnicBackDocumentUrl = resolvedSide == "back" ? url : null,
                    documentUrl = url
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("me/submit-verification")]
        public async Task<IActionResult> SubmitVerification()
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
                await _profileService.SubmitForVerificationAsync(userId);
                return Ok(new
                {
                    success = true,
                    message = "Profile submitted for admin verification.",
                    alert = "Profile submitted for admin verification."
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpGet("{userId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPublicProfile(string userId)
        {
            var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!string.IsNullOrEmpty(actorId))
            {
                try
                {
                    await _superAdminGuard.EnsureCanAccessUserAsync(actorId, userId);
                }
                catch (InvalidOperationException ex)
                {
                    return NotFound(new { message = ex.Message });
                }
            }
            else if (await _superAdminGuard.IsSuperAdminUserAsync(userId))
            {
                return NotFound(new { message = "Profile not found." });
            }

            var profile = await _profileService.GetPublicProfileAsync(userId, actorId);

            if (profile == null)
            {
                return NotFound(new { message = "Profile not found." });
            }

            return Ok(profile);
        }

        /// <summary>Public bookable packages for a mentor/provider (priced offerings).</summary>
        [HttpGet("{userId}/packages")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPublicPackages(string userId)
        {
            var packages = await _profileService.GetPublicPackagesAsync(userId);

            return Ok(new
            {
                count = packages.Count,
                items = packages,
                packages,
                success = true
            });
        }
    }
}
