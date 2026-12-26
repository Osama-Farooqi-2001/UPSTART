using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Helpers;
using Upstart.Models;
using Upstart.Models.Platform;
using Upstart.Services.Auth;
using Upstart.Services.Email;

namespace Upstart.Services.Platform
{
    public class ProfileService : IProfileService
    {
        private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private static readonly string[] AllowedImageMimeTypes =
        {
            "image/jpeg", "image/png", "image/webp"
        };
        // Banners also allow GIF, matching the formats offered by the profile page.
        private static readonly string[] AllowedBannerExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        private static readonly string[] AllowedBannerMimeTypes =
        {
            "image/jpeg", "image/png", "image/webp", "image/gif"
        };
        private static readonly string[] AllowedCnicExtensions = { ".pdf" };
        private static readonly string[] AllowedCnicMimeTypes =
        {
            "application/pdf", "application/x-pdf"
        };
        private static readonly string[] AllowedNtnExtensions =
        {
            ".pdf", ".jpg", ".jpeg", ".png", ".webp"
        };
        private static readonly string[] AllowedNtnMimeTypes =
        {
            "application/pdf", "application/x-pdf",
            "image/jpeg", "image/png", "image/webp"
        };
        private const long MaxImageBytes = 5 * 1024 * 1024;
        private const long MaxCnicPdfBytes = 10 * 1024 * 1024;
        private const long MaxNtnDocumentBytes = 10 * 1024 * 1024;

        private readonly AppDbContext _context;
        private readonly IRoleService _roleService;
        private readonly IEmailService _emailService;
        private readonly IVerificationStatusService _verificationStatus;
        private readonly IProfileRequirementsService _profileRequirements;
        private readonly ISuperAdminGuardService _superAdminGuard;
        private readonly IConnectionService _connectionService;
        private readonly IRoleMasterSyncService _roleMasterSync;
        private readonly ILogger<ProfileService> _logger;

        public ProfileService(AppDbContext context,IRoleService roleService,IEmailService emailService,IVerificationStatusService verificationStatus,IProfileRequirementsService profileRequirements,ISuperAdminGuardService superAdminGuard,IConnectionService connectionService,IRoleMasterSyncService roleMasterSync,ILogger<ProfileService> logger)
        {
            _context = context;
            _roleService = roleService;
            _emailService = emailService;
            _verificationStatus = verificationStatus;
            _profileRequirements = profileRequirements;
            _superAdminGuard = superAdminGuard;
            _connectionService = connectionService;
            _roleMasterSync = roleMasterSync;
            _logger = logger;
        }

        public async Task<object> GetMyProfileAsync(string userId) => await BuildProfileResponseAsync(userId, includeSensitiveDocuments: true);

        public async Task<ProfileRequirementsDto> GetProfileRequirementsAsync(string userId)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId)
                ?? throw new InvalidOperationException("User not found.");
            var profile = await GetOrCreateProfileAsync(userId);
            var role = await _roleService.GetUserRoleAsync(userId);
            var isSuperAdmin = await _roleService.IsSuperAdminAsync(userId);
            return _profileRequirements.Evaluate(user, profile, role, isSuperAdmin);
        }

        public async Task<object> GetProfileCompletionStatusAsync(string userId)
        {
            var requirements = await GetProfileRequirementsAsync(userId);
            return new
            {
                success = true,
                isComplete = requirements.ProfileCompleted,
                profileCompleted = requirements.ProfileCompleted,
                requiresProfileCompletion = !requirements.ProfileCompleted && !requirements.SkipsCompletion,
                role = requirements.Role,
                requiresNtn = requirements.RequiresNtn,
                requiresVendorServiceFields = requirements.RequiresVendorServiceFields,
                allowsBankDetails = requirements.AllowsBankDetails,
                usesPlaceholderCnic = requirements.UsesPlaceholderCnic,
                requiresCnicNumber = requirements.RequiresCnicNumber,
                requiredFields = requirements.RequiredFields,
                optionalFields = requirements.OptionalFields,
                businessFields = requirements.BusinessFields,
                missingFields = requirements.MissingFields
            };
        }

        public async Task<object> GetAdminUserProfileAsync(string actorUserId, string targetUserId)
        {
            var targetId = (targetUserId ?? string.Empty).Trim();
            if (targetId.Length == 0)
            {
                throw new InvalidOperationException("UserId is required.");
            }

            await _superAdminGuard.EnsureCanAccessUserAsync(actorUserId, targetId);

            if (await _roleService.IsSuperAdminAsync(targetId))
            {
                throw new InvalidOperationException("This account cannot be viewed.");
            }

            var profile = await BuildProfileResponseAsync(targetId,includeSensitiveDocuments: true,adminDocumentLinks: true);

            var history = await _verificationStatus.GetRejectionHistoryAsync(targetId);

            var documents = await _verificationStatus.GetVerificationDocumentsAsync(targetId);

            return new
            {
                profile,
                rejectionHistory = history,
                documents,
                canVerify = true
            };
        }

        public async Task<object> UpdateAdminUserProfileAsync(string actorUserId,string targetUserId,UpdateProfileRequest request)
        {
            var targetId = (targetUserId ?? string.Empty).Trim();
            if (targetId.Length == 0)
            {
                throw new InvalidOperationException("UserId is required.");
            }

            await _superAdminGuard.EnsureCanAccessUserAsync(actorUserId, targetId);

            if (await _roleService.IsSuperAdminAsync(targetId))
            {
                throw new InvalidOperationException("This account cannot be modified.");
            }

            return await UpdateProfileAsync(targetId, request);
        }

        public async Task<object> UpdateProfileAsync(string userId, UpdateProfileRequest request)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId)
                ?? throw new InvalidOperationException("User not found.");

            var profile = await GetOrCreateProfileAsync(userId);
            var role = await _roleService.GetUserRoleAsync(userId);
            var isSuperAdmin = await _roleService.IsSuperAdminAsync(userId);
            var requiresNtn = _profileRequirements.RequiresNtn(role);
            var requiresVendorService = _profileRequirements.RequiresVendorServiceFields(role);

            // Username is the immutable login identifier for this platform.
            if (!string.IsNullOrWhiteSpace(request.UserName)
                && !string.Equals(request.UserName.Trim(), user.UserName, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Username cannot be changed.");
            }

            if (!string.IsNullOrWhiteSpace(request.Email)
                && !string.Equals(request.Email.Trim(), user.Email, StringComparison.OrdinalIgnoreCase))
            {
                var newEmail = request.Email.Trim();
                EmailValidator.EnsureValid(newEmail);
                var taken = await _context.Users.AnyAsync(u => u.Id != userId && u.NormalizedEmail == newEmail.ToUpperInvariant());
                if (taken)
                {
                    throw new InvalidOperationException("Email is already registered.");
                }

                user.Email = newEmail;
                user.NormalizedEmail = newEmail.ToUpperInvariant();
            }

            if (!string.IsNullOrWhiteSpace(request.FirstName))
            {
                user.FirstName = request.FirstName.Trim();
            }

            if (!string.IsNullOrWhiteSpace(request.LastName))
            {
                user.LastName = request.LastName.Trim();
            }

            if (request.MiddleName != null)
            {
                user.MiddleName = string.IsNullOrWhiteSpace(request.MiddleName) ? null : request.MiddleName.Trim();
            }

            if (request.Address != null)
            {
                user.Address = Trimmed(request.Address);
            }

            if (request.Address2 != null)
            {
                user.Address2 = Trimmed(request.Address2);
            }

            // After first completion, identity fields (CNIC / DOB / NTN) are locked.
            var identityLocked = profile.ProfileCompletedAt != null;
            var usesPlaceholderCnic = _profileRequirements.UsesPlaceholderCnic(role);

            if (usesPlaceholderCnic)
            {
                // Marketing / Courier: never collect CNIC from the UI — always persist placeholder.
                user.CNIC = ProfileRequirementsService.PlaceholderCnic;
            }
            else
            {
                var cnicValue = request.ResolvedCnic;
                if (cnicValue != null)
                {
                    var cnic = cnicValue.Trim();
                    if (!ProfileRequirementsService.IsValidCnic(cnic))
                    {
                        throw new InvalidOperationException("CNIC must match the format 12345-1234567-1.");
                    }

                    var existingCnic = user.CNIC?.Trim() ?? string.Empty;
                    var existingIsPlaceholder = string.Equals(
                        existingCnic,
                        ProfileRequirementsService.PlaceholderCnic,
                        StringComparison.OrdinalIgnoreCase);
                    if (identityLocked
                        && !string.IsNullOrWhiteSpace(existingCnic)
                        && !existingIsPlaceholder
                        && !string.Equals(existingCnic, cnic, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException(
                            "CNIC cannot be changed after your profile is completed. Contact admin for corrections.");
                    }

                    user.CNIC = cnic;
                }
            }

            if (request.DateOfBirth.HasValue)
            {
                var dob = request.DateOfBirth.Value.Date;
                if (identityLocked && user.DateOfBirth.Date != dob)
                {
                    throw new InvalidOperationException(
                        "Date of birth cannot be changed after your profile is completed. Contact admin for corrections.");
                }

                user.DateOfBirth = dob;
            }

            if (request.Bio != null)
            {
                profile.Bio = Trimmed(request.Bio);
            }

            var phone = request.ResolvedPhone;
            if (phone != null || request.DisplayPhone != null || request.Phone != null)
            {
                var trimmedPhone = Trimmed(phone ?? request.DisplayPhone ?? request.Phone);
                profile.DisplayPhone = trimmedPhone;
                if (!string.IsNullOrWhiteSpace(trimmedPhone))
                {
                    user.PhoneNumber = trimmedPhone;
                }
            }

            // Domain + service (category) are Vendor-only on Complete Profile.
            if (requiresVendorService)
            {
                if (request.Domain != null)
                {
                    profile.Domain = Trimmed(request.Domain);
                }

                if (request.Category != null)
                {
                    profile.Category = Trimmed(request.Category);
                }
            }
            else if (request.Domain != null || request.Category != null)
            {
                _logger.LogDebug(
                    "Ignoring domain/category for non-vendor role {Role} on user {UserId}.",
                    role, userId);
            }

            if (request.NtnNumber != null)
            {
                if (!requiresNtn)
                {
                    // Safe ignore for roles that do not use NTN.
                    _logger.LogDebug("Ignoring NTN for role {Role} on user {UserId}.", role, userId);
                }
                else
                {
                    var existingNtn = string.IsNullOrWhiteSpace(profile.NtnNumber)
                        ? null
                        : ProfileRequirementsService.NormalizeNtn(profile.NtnNumber);
                    var ntnLocked = !string.IsNullOrWhiteSpace(existingNtn);
                    var ntnRaw = Trimmed(request.NtnNumber);

                    if (ntnRaw != null)
                    {
                        var ntn = ProfileRequirementsService.NormalizeNtn(ntnRaw);
                        if (!ProfileRequirementsService.IsValidNtn(ntn))
                        {
                            throw new InvalidOperationException(ProfileRequirementsService.NtnFormatMessage);
                        }

                        // Once an NTN is saved it permanently identifies this vendor — no edits.
                        if (ntnLocked
                            && !string.Equals(existingNtn, ntn, StringComparison.OrdinalIgnoreCase))
                        {
                            throw new InvalidOperationException(ProfileRequirementsService.NtnLockedMessage);
                        }

                        if (!ntnLocked)
                        {
                            var duplicate = await _context.UserProfiles.AsNoTracking()
                                .AnyAsync(p =>
                                    p.UserId != userId
                                    && p.NtnNumber != null
                                    && p.NtnNumber == ntn);
                            if (duplicate)
                            {
                                throw new InvalidOperationException(
                                    "This NTN is already registered to another vendor account.");
                            }

                            profile.NtnNumber = ntn;
                        }
                    }
                    else if (ntnLocked)
                    {
                        throw new InvalidOperationException(ProfileRequirementsService.NtnLockedMessage);
                    }
                    else
                    {
                        profile.NtnNumber = null;
                    }
                }
            }

            if (request.HourlyRate.HasValue && request.HourlyRate.Value >= 0)
            {
                profile.HourlyRate = request.HourlyRate.Value;
            }

            if (string.IsNullOrWhiteSpace(user.FirstName) || string.IsNullOrWhiteSpace(user.LastName))
            {
                throw new InvalidOperationException("First name and last name are required.");
            }

            user.ModifiedDate = DateTime.UtcNow;
            user.ModifiedBy = user.UserName;
            profile.UpdatedAt = DateTime.UtcNow;
            ApplyCompletionFlag(user, profile, role, isSuperAdmin);

            await SyncPlatformUserNameAsync(user);
            await _context.SaveChangesAsync();
            await _roleMasterSync.SyncUserAsync(userId);

            return await GetMyProfileAsync(userId);
        }

        public async Task<string> UploadProfileImageAsync(string userId, IFormFile file, IWebHostEnvironment env)
        {
            var url = await SavePublicImageAsync(file, env, "profiles", AllowedImageExtensions, AllowedImageMimeTypes);

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId)
                ?? throw new InvalidOperationException("User not found.");
            var profile = await GetOrCreateProfileAsync(userId);
            var role = await _roleService.GetUserRoleAsync(userId);
            var isSuperAdmin = await _roleService.IsSuperAdminAsync(userId);

            profile.ProfileImageUrl = url;
            profile.UpdatedAt = DateTime.UtcNow;
            ApplyCompletionFlag(user, profile, role, isSuperAdmin);

            await _context.SaveChangesAsync();
            await _roleMasterSync.SyncUserAsync(userId);
            return url;
        }

        public async Task RemoveProfileImageAsync(string userId)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId)
                ?? throw new InvalidOperationException("User not found.");
            var profile = await GetOrCreateProfileAsync(userId);
            var role = await _roleService.GetUserRoleAsync(userId);
            var isSuperAdmin = await _roleService.IsSuperAdminAsync(userId);

            profile.ProfileImageUrl = null;
            profile.UpdatedAt = DateTime.UtcNow;
            // The picture is a required document for most roles, so completion must be re-evaluated.
            ApplyCompletionFlag(user, profile, role, isSuperAdmin);

            await _context.SaveChangesAsync();
            await _roleMasterSync.SyncUserAsync(userId);
        }

        public async Task<string> UploadBannerImageAsync(string userId, IFormFile file, IWebHostEnvironment env)
        {
            var url = await SavePublicImageAsync(file, env, "banners", AllowedBannerExtensions, AllowedBannerMimeTypes);

            var profile = await GetOrCreateProfileAsync(userId);
            profile.BannerImageUrl = url;
            profile.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await _roleMasterSync.SyncUserAsync(userId);
            return url;
        }

        public async Task<string> UploadCnicAsync(
            string userId,
            IFormFile file,
            IWebHostEnvironment env,
            string side = "front")
        {
            var role = await _roleService.GetUserRoleAsync(userId);
            if (_profileRequirements.UsesPlaceholderCnic(role))
            {
                throw new InvalidOperationException(
                    "CNIC document uploads are not required for Marketing or Courier accounts.");
            }

            var storageKey = await SavePrivatePdfAsync(file, env, userId, "cnic");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId)
                ?? throw new InvalidOperationException("User not found.");
            var profile = await GetOrCreateProfileAsync(userId);
            var isSuperAdmin = await _roleService.IsSuperAdminAsync(userId);

            var normalizedSide = (side ?? "front").Trim().ToLowerInvariant();
            if (normalizedSide is "back" or "cnic-back" or "cnicback")
            {
                profile.CnicBackDocumentUrl = storageKey;
            }
            else
            {
                profile.CnicDocumentUrl = storageKey;
            }

            profile.UpdatedAt = DateTime.UtcNow;
            ApplyCompletionFlag(user, profile, role, isSuperAdmin);

            await _context.SaveChangesAsync();
            await _roleMasterSync.SyncUserAsync(userId);
            // Return authorized API reference — never a filesystem path.
            return ToPrivateDocumentApiUrl(normalizedSide is "back" or "cnic-back" or "cnicback" ? "back" : "front");
        }

        public async Task<string> UploadNtnDocumentAsync(
            string userId,
            IFormFile file,
            IWebHostEnvironment env)
        {
            var role = await _roleService.GetUserRoleAsync(userId);
            if (!_profileRequirements.RequiresNtn(role))
            {
                throw new InvalidOperationException("NTN documents are only for Vendor, Marketing, or Courier accounts.");
            }

            var storageKey = await SavePrivateNtnDocumentAsync(file, env, userId);

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId)
                ?? throw new InvalidOperationException("User not found.");
            var profile = await GetOrCreateProfileAsync(userId);
            var isSuperAdmin = await _roleService.IsSuperAdminAsync(userId);

            profile.NtnDocumentUrl = storageKey;
            profile.UpdatedAt = DateTime.UtcNow;
            ApplyCompletionFlag(user, profile, role, isSuperAdmin);

            await _context.SaveChangesAsync();
            await _roleMasterSync.SyncUserAsync(userId);
            return ToPrivateNtnDocumentApiUrl();
        }

        public async Task SubmitForVerificationAsync(string userId)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId)
                ?? throw new InvalidOperationException("User not found.");

            var profile = await GetOrCreateProfileAsync(userId);

            if (profile.VerificationStatus == Constants.VerificationStatus.Verified)
            {
                throw new InvalidOperationException("Your profile is already verified.");
            }

            var role = await _roleService.GetUserRoleAsync(userId);

            var isSuperAdmin = await _roleService.IsSuperAdminAsync(userId);

            var requirements = _profileRequirements.Evaluate(user, profile, role, isSuperAdmin);

            // Same mandatory fields as Complete Profile — no domain/category gate.
            if (!requirements.ProfileCompleted)
            {
                var missing = string.Join(", ", requirements.MissingFields);
                throw new InvalidOperationException(
                    string.IsNullOrWhiteSpace(missing)
                        ? "Complete your profile before submitting for verification."
                        : $"Complete your profile before submitting for verification. Missing: {missing}");
            }

            // Resubmission after rejection keeps IsRejected=1 until an admin approves.
            // Do not clear platform.IsRejected or set IsVerified here.
            profile.VerificationStatus = Constants.VerificationStatus.Submitted;

            profile.VerificationNotes = null;

            ApplyCompletionFlag(user, profile, role, isSuperAdmin);

            profile.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await _roleMasterSync.SyncUserAsync(userId);

            await NotifyAdminsOfSubmissionAsync(user);
        }

        public async Task<object?> GetPublicProfileAsync(string userId, string? viewerUserId = null)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return null;
            }

            var row = await LoadRowAsync(userId);
            if (row?.User == null)
            {
                return null;
            }

            // Strict public surface — no IDs, email, CNIC, NTN, bank, or private documents.
            // Connection status is viewer-private and only set for authenticated viewers.
            string? connectionStatus = null;

            if (!string.IsNullOrWhiteSpace(viewerUserId) && !string.Equals(viewerUserId, userId, StringComparison.OrdinalIgnoreCase))
            {
                connectionStatus = await _connectionService.GetRelationshipStatusLabelAsync(viewerUserId, userId);
            }

            var resolvedUserId = row.User.Id;
            var packages = await LoadPublicPackagesAsync(resolvedUserId);
            decimal? minPrice = packages.Count > 0
                ? packages.Min(p => p.Price)
                : row.Profile?.HourlyRate;

            var rejected = row.Platform?.IsRejected ?? false;
            var verified = row.User.IsVerified && !rejected;

            return new PublicProfileDto
            {
                FullName = FullName(row.User),
                Role = RoleNormalizer.Normalize(row.Platform?.RoleName ?? string.Empty),
                Bio = row.Profile?.Bio,
                ProfileImageUrl = ToPublicImageUrl(row.Profile?.ProfileImageUrl),
                BannerImageUrl = ToPublicImageUrl(row.Profile?.BannerImageUrl),
                IsVerified = verified,
                VerificationStatus = rejected
                    ? EffectiveVerificationStatus.Rejected
                    : verified
                        ? EffectiveVerificationStatus.Verified
                        : EffectiveVerificationStatus.Unverified,
                ConnectionStatus = connectionStatus,
                MinPrice = minPrice is > 0 ? minPrice : null,
                Packages = packages
            };
        }

        public async Task<IReadOnlyList<PublicPackageDto>> GetPublicPackagesAsync(string userIdOrName)
        {
            var row = await LoadRowAsync(userIdOrName);
            if (row?.User == null)
                return Array.Empty<PublicPackageDto>();
            return await LoadPublicPackagesAsync(row.User.Id);
        }

        private async Task<List<PublicPackageDto>> LoadPublicPackagesAsync(string userId)
        {
            var key = (userId ?? string.Empty).Trim();
            if (key.Length == 0)
                return new List<PublicPackageDto>();

            // Show any priced package for this mentor (draft or published).
            var offerings = await _context.ServiceOfferings
                .AsNoTracking()
                .Include(o => o.PricingTiers)
                .Where(o => o.UserId == key)
                .ToListAsync();

            if (offerings.Count == 0)
            {
                offerings = await _context.ServiceOfferings
                    .AsNoTracking()
                    .Include(o => o.PricingTiers)
                    .Where(o => o.UserId != null && o.UserId.ToLower() == key.ToLower())
                    .ToListAsync();
            }

            return offerings
                .Select(o =>
                {
                    var tier = o.PricingTiers
                        .OrderBy(t => t.Price)
                        .ThenBy(t => t.Id)
                        .FirstOrDefault();
                    var price = o.BasePrice > 0
                        ? o.BasePrice
                        : tier?.Price ?? 0m;
                    return new PublicPackageDto
                    {
                        Id = o.Id.ToString(),
                        Title = string.IsNullOrWhiteSpace(o.Title)
                            ? (tier?.TierName ?? "Package")
                            : o.Title.Trim(),
                        Description = !string.IsNullOrWhiteSpace(o.Description)
                            ? o.Description
                            : tier?.Description,
                        Price = price,
                        PriceUnit = string.IsNullOrWhiteSpace(o.PriceUnit) ? "package" : o.PriceUnit,
                        Sessions = tier?.DeliveryDays ?? 0
                    };
                })
                .Where(p => p.Price > 0 && !string.IsNullOrWhiteSpace(p.Title))
                .OrderBy(p => p.Price)
                .Take(3)
                .ToList();
        }

        public async Task<(Stream Stream, string ContentType, string FileName)?> OpenPrivateCnicAsync(string actorUserId,string ownerUserId,string side,IWebHostEnvironment env)
        {
            var actor = (actorUserId ?? string.Empty).Trim();

            var owner = (ownerUserId ?? string.Empty).Trim();

            if (actor.Length == 0 || owner.Length == 0)
            {
                return null;
            }

            var isOwner = string.Equals(actor, owner, StringComparison.OrdinalIgnoreCase);
            var isAdmin = string.Equals(RoleNormalizer.Normalize(await _roleService.GetUserRoleAsync(actor)),AppRoles.Admin,StringComparison.OrdinalIgnoreCase)|| await _roleService.IsSuperAdminAsync(actor);

            if (!isOwner && !isAdmin)
            {
                throw new UnauthorizedAccessException("You are not allowed to access this document.");
            }

            if (isAdmin && !isOwner)
            {
                await _superAdminGuard.EnsureCanAccessUserAsync(actor, owner);
            }

            var profile = await _context.UserProfiles.AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == owner);
            if (profile == null)
            {
                return null;
            }

            var normalizedSide = (side ?? "front").Trim().ToLowerInvariant();
            var key = normalizedSide is "back" or "cnic-back" or "cnicback"
                ? profile.CnicBackDocumentUrl
                : profile.CnicDocumentUrl;

            if (string.IsNullOrWhiteSpace(key))
            {
                return null;
            }

            var absolute = ResolvePrivateDocumentPath(env, key);
            string contentType = "application/pdf";
            if (absolute == null || !File.Exists(absolute))
            {
                // Legacy public uploads under wwwroot/uploads/...
                absolute = ResolveLegacyPublicDocumentPath(env, key);
                if (absolute == null || !File.Exists(absolute))
                {
                    return null;
                }

                contentType = GuessContentType(absolute);
            }

            Stream stream = new FileStream(absolute, FileMode.Open, FileAccess.Read, FileShare.Read);
            return (stream, contentType, Path.GetFileName(absolute));
        }

        public async Task<(Stream Stream, string ContentType, string FileName)?> OpenPrivateNtnAsync(
            string actorUserId,
            string ownerUserId,
            IWebHostEnvironment env)
        {
            var actor = (actorUserId ?? string.Empty).Trim();
            var owner = (ownerUserId ?? string.Empty).Trim();
            if (actor.Length == 0 || owner.Length == 0)
            {
                return null;
            }

            var isOwner = string.Equals(actor, owner, StringComparison.OrdinalIgnoreCase);
            var isAdmin = string.Equals(
                    RoleNormalizer.Normalize(await _roleService.GetUserRoleAsync(actor)),
                    AppRoles.Admin,
                    StringComparison.OrdinalIgnoreCase)
                || await _roleService.IsSuperAdminAsync(actor);

            if (!isOwner && !isAdmin)
            {
                throw new UnauthorizedAccessException("You are not allowed to access this document.");
            }

            if (isAdmin && !isOwner)
            {
                await _superAdminGuard.EnsureCanAccessUserAsync(actor, owner);
            }

            var profile = await _context.UserProfiles.AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == owner);
            if (profile == null || string.IsNullOrWhiteSpace(profile.NtnDocumentUrl))
            {
                return null;
            }

            var key = profile.NtnDocumentUrl;
            var absolute = ResolvePrivateDocumentPath(env, key);
            string contentType = GuessContentType(key);
            if (absolute == null || !File.Exists(absolute))
            {
                absolute = ResolveLegacyPublicDocumentPath(env, key);
                if (absolute == null || !File.Exists(absolute))
                {
                    return null;
                }

                contentType = GuessContentType(absolute);
            }

            Stream stream = new FileStream(absolute, FileMode.Open, FileAccess.Read, FileShare.Read);
            return (stream, contentType, Path.GetFileName(absolute));
        }

        public async Task<List<object>> GetPendingVerificationsAsync() =>
            await BuildVerificationListAsync(workflowFilter: w => w == Constants.VerificationStatus.Submitted,effectiveFilter: null);

        public async Task<List<object>> GetNonVerifiedUsersAsync() =>
            await BuildVerificationListAsync(workflowFilter: null,effectiveFilter: e => e != EffectiveVerificationStatus.Verified);

        public async Task<List<object>> GetAllVerificationRecordsAsync() =>
            await BuildVerificationListAsync(workflowFilter: null, effectiveFilter: null);

        public async Task<List<object>> GetVerifiedUsersAsync() =>
            await _verificationStatus.ListByEffectiveStatusAsync(EffectiveVerificationStatus.Verified);

        public async Task<List<object>> GetRejectedUsersAsync() =>
            await _verificationStatus.ListByEffectiveStatusAsync(EffectiveVerificationStatus.Rejected);

        public async Task<object> VerifyProfileAsync(string adminUserId, VerifyProfileRequest request)
        {
            var targetId = (request.UserId ?? string.Empty).Trim();
            if (targetId.Length == 0)
            {
                throw new InvalidOperationException("UserId is required.");
            }

            if (await _roleService.IsSuperAdminAsync(targetId))
            {
                throw new InvalidOperationException("This account cannot be modified.");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == targetId)
                ?? throw new InvalidOperationException("User not found.");

            var profile = await GetOrCreateProfileAsync(targetId);
            var platform = await EnsurePlatformRowAsync(user);

            if (!request.Approve && string.IsNullOrWhiteSpace(request.Notes))
            {
                throw new InvalidOperationException("A reason is required when rejecting verification.");
            }

            var previousWorkflow = profile.VerificationStatus;
            var reason = Trimmed(request.Notes);
            var now = DateTime.UtcNow;

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                if (request.Approve)
                {
                    // Approve: Verified + clear rejection.
                    platform.IsRejected = false;
                    user.IsVerified = true;
                    user.VerifiedDate = now;
                    user.VerifiedBy = adminUserId;

                    profile.VerificationStatus = Constants.VerificationStatus.Verified;
                    profile.VerificationNotes = reason;
                    profile.VerifiedAt = now;
                    profile.VerifiedByAdminId = adminUserId;
                    profile.UpdatedAt = now;
                }
                else
                {
                    // Reject: never leave IsRejected=1 with IsVerified=1.
                    platform.IsRejected = true;
                    user.IsVerified = false;
                    user.VerifiedDate = null;
                    user.VerifiedBy = null;

                    profile.VerificationStatus = Constants.VerificationStatus.Rejected;
                    profile.VerificationNotes = reason;
                    profile.VerifiedAt = null;
                    profile.VerifiedByAdminId = adminUserId;
                    profile.UpdatedAt = now;

                    _context.VerificationRejections.Add(new VerificationRejection
                    {
                        Id = Guid.NewGuid().ToString("N"),
                        UserId = targetId,
                        Reason = reason ?? string.Empty,
                        RejectedBy = adminUserId,
                        RejectedAtUtc = now,
                        CnicDocumentUrl = profile.CnicDocumentUrl,
                        PreviousProfileStatus = previousWorkflow
                    });
                }

                await _context.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            await _roleMasterSync.SyncUserAsync(targetId);
            await NotifyVerificationDecisionAsync(user, request.Approve, profile.VerificationNotes);

            var effective = _verificationStatus.ResolveEffectiveStatus(platform.IsRejected, user.IsVerified);

            return new
            {
                success = true,
                userId = targetId,
                username = user.UserName,
                approved = request.Approve,
                isRejected = platform.IsRejected,
                isVerified = user.IsVerified,
                verificationStatus = effective,
                profileWorkflowStatus = profile.VerificationStatus,
                verifiedAt = user.VerifiedDate,
                notes = profile.VerificationNotes,
                message = request.Approve
                    ? "Profile verified successfully."
                    : "Verification rejected. The user remains Rejected until a future approval."
            };
        }

        private async Task<SetupPlatformMaster> EnsurePlatformRowAsync(ApplicationUser user)
        {
            var platform = await _context.SetupPlatformMaster.FirstOrDefaultAsync(p => p.UserId == user.Id);
            if (platform != null)
            {
                return platform;
            }

            var role = await _roleService.GetUserRoleAsync(user.Id);
            platform = new SetupPlatformMaster
            {
                UserId = user.Id,
                UserName = user.UserName ?? string.Empty,
                RoleId = string.Empty,
                RoleName = role,
                IsRejected = false,
                CreatedDate = DateTime.UtcNow,
                CreatedBy = "SYSTEM",
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            };
            _context.SetupPlatformMaster.Add(platform);
            return platform;
        }

        private async Task<List<object>> BuildVerificationListAsync(Func<string, bool>? workflowFilter,Func<string, bool>? effectiveFilter)
        {
            var rows = await (
                from u in _context.Users.AsNoTracking()
                join p in _context.SetupPlatformMaster.AsNoTracking() on u.Id equals p.UserId into platforms
                from p in platforms.DefaultIfEmpty()
                join prof in _context.UserProfiles.AsNoTracking() on u.Id equals prof.UserId into profiles
                from prof in profiles.DefaultIfEmpty()
                select new ProfileRow { User = u, Platform = p, Profile = prof })
                .ToListAsync();

            var filtered = rows
                .Where(r => !_roleService.IsConfiguredSuperAdmin(r.User.UserName)
                            && !_roleService.IsConfiguredSuperAdmin(r.User.Email)
                            && !_roleService.IsConfiguredSuperAdmin(r.User.Id))
                .Select(r =>
                {
                    var isRejected = r.Platform?.IsRejected ?? false;
                    var isVerified = r.User.IsVerified;
                    var effective = _verificationStatus.ResolveEffectiveStatus(isRejected, isVerified);
                    var workflow = r.Profile?.VerificationStatus ?? Constants.VerificationStatus.Pending;
                    return new { Row = r, isRejected, isVerified, effective, workflow };
                })
                .Where(x => workflowFilter == null || workflowFilter(x.workflow))
                .Where(x => effectiveFilter == null || effectiveFilter(x.effective))
                .OrderByDescending(x => x.Row.Profile?.UpdatedAt ?? x.Row.User.CreatedDate)
                .ToList();

            var verifierNames = await ResolveVerifierUserNamesAsync(
                filtered.Select(x => x.Row.User.VerifiedBy ?? x.Row.Profile?.VerifiedByAdminId));

            return filtered
                .Select(x =>
                {
                    var verifierId = x.Row.User.VerifiedBy ?? x.Row.Profile?.VerifiedByAdminId;
                    string? verifiedByName = null;
                    if (!string.IsNullOrWhiteSpace(verifierId))
                    {
                        if (Guid.TryParse(verifierId, out _))
                        {
                            verifierNames.TryGetValue(verifierId, out verifiedByName);
                        }
                        else
                        {
                            verifiedByName = verifierId;
                        }
                    }

                    return (object)new
                    {
                        userId = x.Row.User.Id,
                        username = x.Row.User.UserName,
                        email = x.Row.User.Email,
                        firstName = x.Row.User.FirstName,
                        lastName = x.Row.User.LastName,
                        fullName = FullName(x.Row.User),
                        cnic = x.Row.User.CNIC,
                        role = RoleNormalizer.Normalize(x.Row.Platform?.RoleName ?? string.Empty),
                        roleName = x.Row.Platform?.RoleName,
                        isRejected = x.isRejected,
                        isVerified = x.isVerified && !x.isRejected,
                        verificationStatus = x.effective,
                        profileWorkflowStatus = x.workflow,
                        verifiedDate = x.Row.User.VerifiedDate,
                        verifiedBy = verifiedByName,
                        verifiedByName,
                        verifiedByUserId = verifierId,
                        isProfileComplete = x.Row.Profile?.IsProfileComplete ?? false,
                        bio = x.Row.Profile?.Bio,
                        category = x.Row.Profile?.Category,
                        domain = x.Row.Profile?.Domain,
                        profileImageUrl = x.Row.Profile?.ProfileImageUrl,
                        cnicDocumentUrl = string.IsNullOrWhiteSpace(x.Row.Profile?.CnicDocumentUrl)
                            ? null
                            : ToPrivateDocumentApiUrl("front", x.Row.User.Id),
                        cnicFrontDocumentUrl = string.IsNullOrWhiteSpace(x.Row.Profile?.CnicDocumentUrl)
                            ? null
                            : ToPrivateDocumentApiUrl("front", x.Row.User.Id),
                        cnicBackDocumentUrl = string.IsNullOrWhiteSpace(x.Row.Profile?.CnicBackDocumentUrl)
                            ? null
                            : ToPrivateDocumentApiUrl("back", x.Row.User.Id),
                        ntnNumber = x.Row.Profile?.NtnNumber,
                        verificationNotes = x.Row.Profile?.VerificationNotes,
                        verifiedAt = x.Row.User.VerifiedDate ?? x.Row.Profile?.VerifiedAt,
                        verifiedByAdminId = verifierId,
                        submittedAt = x.Row.Profile?.UpdatedAt,
                        createdDate = x.Row.User.CreatedDate
                    };
                })
                .ToList();
        }

        private async Task<ProfileRow?> LoadRowAsync(string userIdOrName)
        {
            var key = (userIdOrName ?? string.Empty).Trim();
            if (key.Length == 0)
                return null;

            var byId = await (
                from u in _context.Users.AsNoTracking()
                where u.Id == key
                join p in _context.SetupPlatformMaster.AsNoTracking() on u.Id equals p.UserId into platforms
                from p in platforms.DefaultIfEmpty()
                join prof in _context.UserProfiles.AsNoTracking() on u.Id equals prof.UserId into profiles
                from prof in profiles.DefaultIfEmpty()
                select new ProfileRow { User = u, Platform = p, Profile = prof })
                .FirstOrDefaultAsync();
            if (byId != null)
                return byId;

            // Fallback: public profile / packages lookup by username (e.g. bilal.pasha).
            return await (
                from u in _context.Users.AsNoTracking()
                where u.UserName == key
                join p in _context.SetupPlatformMaster.AsNoTracking() on u.Id equals p.UserId into platforms
                from p in platforms.DefaultIfEmpty()
                join prof in _context.UserProfiles.AsNoTracking() on u.Id equals prof.UserId into profiles
                from prof in profiles.DefaultIfEmpty()
                select new ProfileRow { User = u, Platform = p, Profile = prof })
                .FirstOrDefaultAsync();
        }

        private async Task<UserProfile> GetOrCreateProfileAsync(string userId)
        {
            var profile = await _context.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile != null)
            {
                return profile;
            }

            profile = new UserProfile
            {
                UserId = userId,
                VerificationStatus = Constants.VerificationStatus.Pending,
                IsProfileComplete = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.UserProfiles.Add(profile);
            await _context.SaveChangesAsync();

            return profile;
        }

        private async Task SyncPlatformUserNameAsync(ApplicationUser user)
        {
            var platform = await _context.SetupPlatformMaster.FirstOrDefaultAsync(p => p.UserId == user.Id);
            if (platform != null && !string.IsNullOrWhiteSpace(user.UserName))
            {
                platform.UserName = user.UserName;
            }
        }

        private async Task<object> BuildProfileResponseAsync(string userId,bool includeSensitiveDocuments,bool adminDocumentLinks = false)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId)
                ?? throw new InvalidOperationException("User not found.");

            var profile = await GetOrCreateProfileAsync(userId);
            var platform = await _context.SetupPlatformMaster.FirstOrDefaultAsync(p => p.UserId == userId);
            var role = RoleNormalizer.Normalize(platform?.RoleName ?? await _roleService.GetUserRoleAsync(userId));
            var isSuperAdmin = await _roleService.IsSuperAdminAsync(userId);
            var requirements = _profileRequirements.Evaluate(user, profile, role, isSuperAdmin);

            // Keep stored flag aligned with authoritative role-based rules.
            if (profile.IsProfileComplete != requirements.ProfileCompleted
                || (requirements.ProfileCompleted && profile.ProfileCompletedAt == null))
            {
                ApplyCompletionFlag(user, profile, role, isSuperAdmin);
                profile.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }

            var offeringCount = await _context.ServiceOfferings.CountAsync(o => o.UserId == userId && o.IsActive);
            var verifierId = !string.IsNullOrWhiteSpace(user.VerifiedBy)
                ? user.VerifiedBy
                : profile.VerifiedByAdminId;
            var verifiedByName = await ResolveVerifiedByDisplayAsync(verifierId);
            var docOwnerId = adminDocumentLinks ? user.Id : null;

            return new
            {
                userId = user.Id,
                username = user.UserName,
                email = user.Email,
                firstName = user.FirstName,
                middleName = user.MiddleName,
                lastName = user.LastName,
                fullName = FullName(user),
                cnic = user.CNIC,
                address = user.Address,
                address2 = user.Address2,
                dateOfBirth = user.DateOfBirth,
                phoneNumber = user.PhoneNumber,
                phone = profile.DisplayPhone ?? user.PhoneNumber,
                role,
                isSuperAdmin,
                isActive = user.IsActive,
                bio = profile.Bio,
                displayPhone = profile.DisplayPhone,
                profileImageUrl = profile.ProfileImageUrl,
                bannerImageUrl = profile.BannerImageUrl,
                cnicDocumentUrl = includeSensitiveDocuments && !string.IsNullOrWhiteSpace(profile.CnicDocumentUrl)
                    ? ToPrivateDocumentApiUrl("front", docOwnerId)
                    : null,
                cnicFrontDocumentUrl = includeSensitiveDocuments && !string.IsNullOrWhiteSpace(profile.CnicDocumentUrl)
                    ? ToPrivateDocumentApiUrl("front", docOwnerId)
                    : null,
                cnicBackDocumentUrl = includeSensitiveDocuments && !string.IsNullOrWhiteSpace(profile.CnicBackDocumentUrl)
                    ? ToPrivateDocumentApiUrl("back", docOwnerId)
                    : null,
                ntnDocumentUrl = includeSensitiveDocuments && !string.IsNullOrWhiteSpace(profile.NtnDocumentUrl)
                    ? ToPrivateNtnDocumentApiUrl(docOwnerId)
                    : null,
                hasNtnDocument = !string.IsNullOrWhiteSpace(profile.NtnDocumentUrl),
                ntnNumber = profile.NtnNumber,
                ntnLocked = !string.IsNullOrWhiteSpace(profile.NtnNumber),
                requiresNtn = requirements.RequiresNtn,
                requiresVendorServiceFields = requirements.RequiresVendorServiceFields,
                allowsBankDetails = requirements.AllowsBankDetails,
                usesPlaceholderCnic = requirements.UsesPlaceholderCnic,
                requiresCnicNumber = requirements.RequiresCnicNumber,
                domain = profile.Domain,
                category = profile.Category,
                hourlyRate = profile.HourlyRate,
                averageRating = profile.AverageRating,
                reviewCount = profile.ReviewCount,
                isRejected = platform?.IsRejected ?? false,
                isVerified = user.IsVerified && !(platform?.IsRejected ?? false),
                verificationStatus = _verificationStatus.ResolveEffectiveStatus(
                    platform?.IsRejected ?? false, user.IsVerified),
                profileWorkflowStatus = profile.VerificationStatus,
                verifiedAt = user.VerifiedDate ?? profile.VerifiedAt,
                verifiedDate = user.VerifiedDate,
                // Always expose the verifier's username for UI (never the raw user id).
                verifiedBy = verifiedByName,
                verifiedByUserId = verifierId,
                verifiedByName,
                verificationNotes = profile.VerificationNotes,
                isProfileComplete = requirements.ProfileCompleted,
                profileCompleted = requirements.ProfileCompleted,
                profileCompletedAt = profile.ProfileCompletedAt,
                requiresProfileCompletion = !requirements.ProfileCompleted && !requirements.SkipsCompletion,
                requiredFields = requirements.RequiredFields,
                optionalFields = requirements.OptionalFields,
                businessFields = requirements.BusinessFields,
                missingFields = requirements.MissingFields,
                serviceCount = offeringCount,
                createdAt = profile.CreatedAt,
                updatedAt = profile.UpdatedAt
            };
        }

        private void ApplyCompletionFlag(ApplicationUser user,UserProfile profile,string? role,bool isSuperAdmin)
        {
            var complete = _profileRequirements.IsProfileComplete(user, profile, role, isSuperAdmin);
            profile.IsProfileComplete = complete;
            if (complete && profile.ProfileCompletedAt == null)
            {
                profile.ProfileCompletedAt = DateTime.UtcNow;
            }
        }

        /// <summary>Maps a verifier user id to their platform username (never returns a GUID).</summary>
        private async Task<string?> ResolveVerifiedByDisplayAsync(string? verifiedByUserId)
        {
            if (string.IsNullOrWhiteSpace(verifiedByUserId))
            {
                return null;
            }

            var trimmed = verifiedByUserId.Trim();

            // Legacy rows may already store a username instead of an id.
            if (!Guid.TryParse(trimmed, out _))
            {
                return trimmed;
            }

            var admin = await _context.Users.AsNoTracking()
                .Where(u => u.Id == trimmed)
                .Select(u => new { u.UserName, u.Email })
                .FirstOrDefaultAsync();

            if (admin == null)
            {
                return null;
            }

            if (!string.IsNullOrWhiteSpace(admin.UserName))
            {
                return admin.UserName;
            }

            return string.IsNullOrWhiteSpace(admin.Email) ? null : admin.Email;
        }

        private async Task<Dictionary<string, string>> ResolveVerifierUserNamesAsync(IEnumerable<string?> verifierIds)
        {
            var ids = verifierIds
                .Where(id => !string.IsNullOrWhiteSpace(id) && Guid.TryParse(id.Trim(), out _))
                .Select(id => id!.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (ids.Count == 0)
            {
                return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }

            var rows = await _context.Users.AsNoTracking()
                .Where(u => ids.Contains(u.Id))
                .Select(u => new { u.Id, u.UserName, u.Email })
                .ToListAsync();

            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in rows)
            {
                var label = !string.IsNullOrWhiteSpace(row.UserName)
                    ? row.UserName!
                    : row.Email;
                if (!string.IsNullOrWhiteSpace(label))
                {
                    map[row.Id] = label!;
                }
            }

            return map;
        }

        private static async Task<string> SavePublicImageAsync(
            IFormFile file,
            IWebHostEnvironment env,
            string folder,
            string[] allowedExtensions,
            string[] allowedMimeTypes)
        {
            var bytes = await ReadAndValidateUploadAsync(file, MaxImageBytes, allowedExtensions, allowedMimeTypes, requirePdfMagic: false);

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (extension is ".jpeg")
            {
                extension = ".jpg";
            }

            var webRoot = string.IsNullOrWhiteSpace(env.WebRootPath) ? Path.Combine(env.ContentRootPath, "wwwroot") : env.WebRootPath;

            var uploadsRoot = Path.GetFullPath(Path.Combine(webRoot, "uploads", folder));

            Directory.CreateDirectory(uploadsRoot);

            var fileName = $"{Guid.NewGuid():N}{extension}";
            var absolutePath = Path.GetFullPath(Path.Combine(uploadsRoot, fileName));
            if (!absolutePath.StartsWith(uploadsRoot, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Invalid upload path.");
            }

            await File.WriteAllBytesAsync(absolutePath, bytes);
            return $"/uploads/{folder}/{fileName}";
        }

        private static async Task<string> SavePrivatePdfAsync(IFormFile file,IWebHostEnvironment env,string userId,string purpose)
        {
            var bytes = await ReadAndValidateUploadAsync(file,MaxCnicPdfBytes,AllowedCnicExtensions,AllowedCnicMimeTypes,requirePdfMagic: true);

            var privateRoot = Path.GetFullPath(Path.Combine(env.ContentRootPath, "App_Data", "private-uploads", "documents"));

            var userSegment = SanitizeSegment(userId);

            var userDir = Path.GetFullPath(Path.Combine(privateRoot, userSegment));

            Directory.CreateDirectory(userDir);

            var fileName = $"{SanitizeSegment(purpose)}-{Guid.NewGuid():N}.pdf";

            var absolutePath = Path.GetFullPath(Path.Combine(userDir, fileName));

            if (!absolutePath.StartsWith(userDir, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Invalid upload path.");
            }

            await File.WriteAllBytesAsync(absolutePath, bytes);

            // Opaque relative storage key (not a public URL).
            return $"documents/{userSegment}/{fileName}";
        }

        private static async Task<string> SavePrivateNtnDocumentAsync(
            IFormFile file,
            IWebHostEnvironment env,
            string userId)
        {
            var extension = Path.GetExtension(file.FileName ?? string.Empty).ToLowerInvariant();
            if (extension is ".jpeg")
            {
                extension = ".jpg";
            }

            var requirePdf = extension == ".pdf";
            var bytes = await ReadAndValidateUploadAsync(
                file,
                MaxNtnDocumentBytes,
                AllowedNtnExtensions,
                AllowedNtnMimeTypes,
                requirePdfMagic: requirePdf);

            var privateRoot = Path.GetFullPath(
                Path.Combine(env.ContentRootPath, "App_Data", "private-uploads", "documents"));
            var userSegment = SanitizeSegment(userId);
            var userDir = Path.GetFullPath(Path.Combine(privateRoot, userSegment));
            Directory.CreateDirectory(userDir);

            var fileName = $"ntn-{Guid.NewGuid():N}{(string.IsNullOrWhiteSpace(extension) ? ".pdf" : extension)}";
            var absolutePath = Path.GetFullPath(Path.Combine(userDir, fileName));
            if (!absolutePath.StartsWith(userDir, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Invalid upload path.");
            }

            await File.WriteAllBytesAsync(absolutePath, bytes);
            return $"documents/{userSegment}/{fileName}";
        }

        private static async Task<byte[]> ReadAndValidateUploadAsync(IFormFile file,long maxBytes,string[] allowedExtensions,string[] allowedMimeTypes,bool requirePdfMagic)
        {
            if (file == null || file.Length == 0)
            {
                throw new InvalidOperationException("The uploaded file is empty.");
            }

            if (file.Length > maxBytes)
            {
                throw new InvalidOperationException($"File size must be {maxBytes / (1024 * 1024)} MB or less.");
            }

            var extension = Path.GetExtension(file.FileName ?? string.Empty).ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
            {
                throw new InvalidOperationException(
                    $"Unsupported file type. Allowed: {string.Join(", ", allowedExtensions)}.");
            }

            var contentType = (file.ContentType ?? string.Empty).Trim().ToLowerInvariant();

            if (contentType.Length > 0 && !allowedMimeTypes.Contains(contentType))
            {
                throw new InvalidOperationException("Unsupported content type for this upload.");
            }

            await using var buffer = new MemoryStream();

            await file.CopyToAsync(buffer);

            var bytes = buffer.ToArray();

            if (requirePdfMagic)
            {
                if (bytes.Length < 5
                    || bytes[0] != 0x25 || bytes[1] != 0x50 || bytes[2] != 0x44 || bytes[3] != 0x46)
                {
                    throw new InvalidOperationException("CNIC documents must be valid PDF files.");
                }
            }
            else if (!LooksLikeImageContent(bytes, extension))
            {
                throw new InvalidOperationException("File content does not match an allowed image type.");
            }

            return bytes;
        }

        private static bool LooksLikeImageContent(byte[] bytes, string extension)
        {
            if (bytes.Length < 4)
            {
                return false;
            }

            if (bytes[0] == 0xFF && bytes[1] == 0xD8)
            {
                return extension is ".jpg" or ".jpeg";
            }

            if (bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
            {
                return extension == ".png";
            }

            if (bytes.Length >= 12 && bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46 && bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50)
                return extension == ".webp";

            if (bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x38)
            {
                return extension == ".gif";
            }

            return false;
        }

        private static string? ResolvePrivateDocumentPath(IWebHostEnvironment env, string storageKey)
        {
            if (string.IsNullOrWhiteSpace(storageKey))
            {
                return null;
            }

            // Legacy public document URLs are not served as private files.
            if (storageKey.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase)
                || storageKey.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var relative = storageKey.Replace('\\', '/').TrimStart('/');
            if (relative.Contains("..", StringComparison.Ordinal))
            {
                return null;
            }

            var privateRoot = Path.GetFullPath(Path.Combine(env.ContentRootPath, "App_Data", "private-uploads"));
            var absolute = Path.GetFullPath(Path.Combine(privateRoot, relative.Replace('/', Path.DirectorySeparatorChar)));
            if (!absolute.StartsWith(privateRoot, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return absolute;
        }

        /// <summary>
        /// Authorized download URL. Pass <paramref name="ownerUserId"/> for admin viewing another user;
        /// omit for the caller's own /me document endpoints.
        /// </summary>
        internal static string ToPrivateDocumentApiUrl(string side, string? ownerUserId = null)
        {
            var suffix = side == "back" ? "back" : "front";
            if (!string.IsNullOrWhiteSpace(ownerUserId))
            {
                return $"/api/admin/users/{ownerUserId}/documents/cnic-{suffix}";
            }

            return $"/api/profiles/me/documents/cnic-{suffix}";
        }

        internal static string ToPrivateNtnDocumentApiUrl(string? ownerUserId = null)
        {
            if (!string.IsNullOrWhiteSpace(ownerUserId))
            {
                return $"/api/admin/users/{ownerUserId}/documents/ntn";
            }

            return "/api/profiles/me/documents/ntn";
        }

        private static string? ResolveLegacyPublicDocumentPath(IWebHostEnvironment env, string storageKey)
        {
            if (string.IsNullOrWhiteSpace(storageKey))
            {
                return null;
            }

            var relative = storageKey.Replace('\\', '/').TrimStart('/');
            if (!relative.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase)
                && !storageKey.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (relative.Contains("..", StringComparison.Ordinal))
            {
                return null;
            }

            var webRoot = string.IsNullOrWhiteSpace(env.WebRootPath) ? Path.Combine(env.ContentRootPath, "wwwroot") : env.WebRootPath;

            var root = Path.GetFullPath(webRoot);

            var absolute = Path.GetFullPath(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));

            if (!absolute.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return absolute;
        }

        private static string GuessContentType(string absolutePath)
        {
            var ext = Path.GetExtension(absolutePath).ToLowerInvariant();
            return ext switch
            {
                ".pdf" => "application/pdf",
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".webp" => "image/webp",
                _ => "application/octet-stream"
            };
        }

        private static string? ToPublicImageUrl(string? stored) => string.IsNullOrWhiteSpace(stored) ? null : stored;

        private static string SanitizeSegment(string value)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var cleaned = new string(value.Where(c => !invalid.Contains(c) && c != '.' && c != '/' && c != '\\').ToArray());
            return cleaned.Length == 0 ? "upload" : cleaned;
        }

        private async Task NotifyAdminsOfSubmissionAsync(ApplicationUser user)
        {
            try
            {
                var adminIds = await (from p in _context.SetupPlatformMaster.AsNoTracking() where p.RoleName == AppRoles.Admin join u in _context.Users.AsNoTracking() on p.UserId equals u.Id where u.IsActive select p.UserId).ToListAsync();

                if (adminIds.Count == 0)
                {
                    return;
                }

                var notification = new PlatformNotification
                {
                    Title = "Profile submitted for verification",
                    Message = $"{FullName(user)} ({user.UserName}) submitted their profile for verification.",
                    Type = NotificationTypes.Profile,
                    TargetRole = AppRoles.Admin,
                    CreatedByUserId = user.Id,
                    CreatedAt = DateTime.UtcNow
                };

                _context.PlatformNotifications.Add(notification);
                await _context.SaveChangesAsync();

                _context.UserNotifications.AddRange(adminIds.Distinct().Select(id => new UserNotification
                {
                    NotificationId = notification.Id,
                    UserId = id,
                    DeliveredAt = DateTime.UtcNow
                }));

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not notify admins about the verification request from {UserId}.", user.Id);
            }
        }

        private async Task NotifyVerificationDecisionAsync(ApplicationUser user, bool approved, string? notes)
        {
            try
            {
                var notification = new PlatformNotification
                {
                    Title = approved ? "Profile verified" : "Profile needs changes",
                    Message = approved
                        ? "Your profile has been verified. You now have full access to your dashboard."
                        : $"An administrator sent your profile back for changes. {notes}".Trim(),
                    Type = NotificationTypes.Profile,
                    TargetUserId = user.Id,
                    CreatedByUserId = user.Id,
                    CreatedAt = DateTime.UtcNow
                };

                _context.PlatformNotifications.Add(notification);
                await _context.SaveChangesAsync();

                _context.UserNotifications.Add(new UserNotification
                {
                    NotificationId = notification.Id,
                    UserId = user.Id,
                    DeliveredAt = DateTime.UtcNow
                });

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not store the verification notification for {UserId}.", user.Id);
            }

            var displayName = string.IsNullOrWhiteSpace(user.UserName) ? FullName(user) : user.UserName;

            var email = user.Email ?? string.Empty;
            if (string.IsNullOrWhiteSpace(email))
            {
                return;
            }

            if (approved)
            {
                await _emailService.SendProfileVerifiedEmailAsync(email, displayName);
            }
            else
            {
                await _emailService.SendProfileRevertedEmailAsync(email, displayName, notes);
            }
        }

        private static string FullName(ApplicationUser user) => string.Join(' ', new[] { user.FirstName, user.MiddleName, user.LastName }.Where(part => !string.IsNullOrWhiteSpace(part)));

        private static string? Trimmed(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private sealed class ProfileRow
        {
            public ApplicationUser User { get; set; } = null!;
            public SetupPlatformMaster? Platform { get; set; }
            public UserProfile? Profile { get; set; }
        }
    }
}
