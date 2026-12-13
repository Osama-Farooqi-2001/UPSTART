using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Helpers;
using Upstart.Models.Platform;
using Upstart.Services.Auth;

namespace Upstart.Services.Platform
{
    public class VerificationStatusService : IVerificationStatusService
    {
        private readonly AppDbContext _context;
        private readonly IRoleService _roleService;

        public VerificationStatusService(AppDbContext context, IRoleService roleService)
        {
            _context = context;
            _roleService = roleService;
        }

        public string ResolveEffectiveStatus(bool isRejected, bool isVerified)
        {
            // Invalid combo IsRejected=1 AND IsVerified=1 is treated as Rejected (and writers clear IsVerified).
            if (isRejected)
            {
                return EffectiveVerificationStatus.Rejected;
            }
            if (isVerified)
            {
                return EffectiveVerificationStatus.Verified;
            }
            return EffectiveVerificationStatus.Unverified;
        }

        public async Task<(bool IsRejected, bool IsVerified, string EffectiveStatus)> GetFlagsAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return (false, false, EffectiveVerificationStatus.Unverified);
            }

            var isVerified = await _context.Users.AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => u.IsVerified)
                .FirstOrDefaultAsync();

            var isRejected = await _context.SetupPlatformMaster.AsNoTracking()
                .Where(p => p.UserId == userId)
                .Select(p => (bool?)p.IsRejected)
                .FirstOrDefaultAsync() ?? false;

            return (isRejected, isVerified, ResolveEffectiveStatus(isRejected, isVerified));
        }

        public async Task<string> GetEffectiveStatusAsync(string userId)
        {
            var (_, _, status) = await GetFlagsAsync(userId);
            return status;
        }

        public async Task<bool> IsEffectivelyVerifiedAsync(string userId)
        {
            var (isRejected, isVerified, _) = await GetFlagsAsync(userId);
            return !isRejected && isVerified;
        }

        public async Task<object> GetVerificationStateAsync(string userId)
        {
            var row = await (
                from u in _context.Users.AsNoTracking()
                where u.Id == userId
                join p in _context.SetupPlatformMaster.AsNoTracking() on u.Id equals p.UserId into platforms
                from p in platforms.DefaultIfEmpty()
                join prof in _context.UserProfiles.AsNoTracking() on u.Id equals prof.UserId into profiles
                from prof in profiles.DefaultIfEmpty()
                select new { User = u, Platform = p, Profile = prof })
                .FirstOrDefaultAsync()
                ?? throw new InvalidOperationException("User not found.");

            var isRejected = row.Platform?.IsRejected ?? false;

            var isVerified = row.User.IsVerified;

            var effective = ResolveEffectiveStatus(isRejected, isVerified);

            var verifierId = row.User.VerifiedBy ?? row.Profile?.VerifiedByAdminId;

            var verifiedByName = await ResolveVerifierUserNameAsync(verifierId);

            return new
            {
                userId = row.User.Id,
                username = row.User.UserName,
                isRejected,
                isVerified,
                verificationStatus = effective,
                profileWorkflowStatus = row.Profile?.VerificationStatus ?? VerificationStatus.Pending,
                verifiedDate = row.User.VerifiedDate,
                verifiedBy = verifiedByName,
                verifiedByName,
                verifiedByUserId = verifierId,
                verificationNotes = row.Profile?.VerificationNotes,
                cnicDocumentUrl = string.IsNullOrWhiteSpace(row.Profile?.CnicDocumentUrl)
                    ? null
                    : ProfileService.ToPrivateDocumentApiUrl("front", row.User.Id),
                cnicFrontDocumentUrl = string.IsNullOrWhiteSpace(row.Profile?.CnicDocumentUrl)
                    ? null
                    : ProfileService.ToPrivateDocumentApiUrl("front", row.User.Id),
                cnicBackDocumentUrl = string.IsNullOrWhiteSpace(row.Profile?.CnicBackDocumentUrl)
                    ? null
                    : ProfileService.ToPrivateDocumentApiUrl("back", row.User.Id),
                ntnDocumentUrl = string.IsNullOrWhiteSpace(row.Profile?.NtnDocumentUrl)
                    ? null
                    : ProfileService.ToPrivateNtnDocumentApiUrl(row.User.Id),
                hasNtnDocument = !string.IsNullOrWhiteSpace(row.Profile?.NtnDocumentUrl),
                ntnNumber = row.Profile?.NtnNumber,
                profileImageUrl = row.Profile?.ProfileImageUrl
            };
        }

        public async Task<List<object>> GetRejectionHistoryAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return new List<object>();
            }

            var rows = await _context.VerificationRejections.AsNoTracking()
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.RejectedAtUtc)
                .ToListAsync();

            return rows.Select(r => (object)new
            {
                rejectionId = r.Id,
                userId = r.UserId,
                reason = r.Reason,
                rejectedBy = r.RejectedBy,
                rejectedAtUtc = r.RejectedAtUtc,
                cnicDocumentUrl = r.CnicDocumentUrl,
                previousProfileStatus = r.PreviousProfileStatus
            }).ToList();
        }

        public async Task<object> GetVerificationDocumentsAsync(string userId)
        {
            var user = await _context.Users.AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new { u.Id, u.UserName, u.CNIC, u.FirstName, u.LastName })
                .FirstOrDefaultAsync()
                ?? throw new InvalidOperationException("User not found.");

            var profile = await _context.UserProfiles.AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId);

            var (isRejected, isVerified, effective) = await GetFlagsAsync(userId);

            return new
            {
                userId = user.Id,
                username = user.UserName,
                firstName = user.FirstName,
                lastName = user.LastName,
                cnic = user.CNIC,
                cnicDocumentUrl = string.IsNullOrWhiteSpace(profile?.CnicDocumentUrl)
                    ? null
                    : ProfileService.ToPrivateDocumentApiUrl("front", user.Id),
                cnicFrontDocumentUrl = string.IsNullOrWhiteSpace(profile?.CnicDocumentUrl)
                    ? null
                    : ProfileService.ToPrivateDocumentApiUrl("front", user.Id),
                cnicBackDocumentUrl = string.IsNullOrWhiteSpace(profile?.CnicBackDocumentUrl)
                    ? null
                    : ProfileService.ToPrivateDocumentApiUrl("back", user.Id),
                ntnDocumentUrl = string.IsNullOrWhiteSpace(profile?.NtnDocumentUrl)
                    ? null
                    : ProfileService.ToPrivateNtnDocumentApiUrl(user.Id),
                hasNtnDocument = !string.IsNullOrWhiteSpace(profile?.NtnDocumentUrl),
                ntnNumber = profile?.NtnNumber,
                profileImageUrl = profile?.ProfileImageUrl,
                verificationStatus = effective,
                isRejected,
                isVerified,
                profileWorkflowStatus = profile?.VerificationStatus ?? VerificationStatus.Pending,
                submittedAt = profile?.UpdatedAt
            };
        }

        public async Task<List<object>> ListByEffectiveStatusAsync(string effectiveStatus)
        {
            var target = (effectiveStatus ?? string.Empty).Trim();

            if (target.Length == 0)
            {
                target = EffectiveVerificationStatus.Unverified;
            }

            var rows = await (
                from u in _context.Users.AsNoTracking()
                join p in _context.SetupPlatformMaster.AsNoTracking() on u.Id equals p.UserId into platforms
                from p in platforms.DefaultIfEmpty()
                join prof in _context.UserProfiles.AsNoTracking() on u.Id equals prof.UserId into profiles
                from prof in profiles.DefaultIfEmpty()
                select new { User = u, Platform = p, Profile = prof })
                .ToListAsync();

            var filtered = rows
                .Where(r => !_roleService.IsConfiguredSuperAdmin(r.User.UserName)
                            && !_roleService.IsConfiguredSuperAdmin(r.User.Email)
                            && !_roleService.IsConfiguredSuperAdmin(r.User.Id))
                .Select(r =>
                {
                    var isRejected = r.Platform?.IsRejected ?? false;
                    var isVerified = r.User.IsVerified;
                    var status = ResolveEffectiveStatus(isRejected, isVerified);
                    return new { Row = r, isRejected, isVerified, status };
                })
                .Where(x => string.Equals(x.status, target, StringComparison.OrdinalIgnoreCase))
                .OrderBy(x => x.Row.User.UserName)
                .ToList();

            var verifierIds = filtered
                .Select(x => x.Row.User.VerifiedBy ?? x.Row.Profile?.VerifiedByAdminId)
                .Where(id => !string.IsNullOrWhiteSpace(id) && Guid.TryParse(id!.Trim(), out _))
                .Select(id => id!.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var verifierNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            if (verifierIds.Count > 0)
            {
                var admins = await _context.Users.AsNoTracking()
                    .Where(u => verifierIds.Contains(u.Id))
                    .Select(u => new { u.Id, u.UserName, u.Email })
                    .ToListAsync();

                foreach (var admin in admins)
                {
                    var label = !string.IsNullOrWhiteSpace(admin.UserName) ? admin.UserName! : admin.Email;

                    if (!string.IsNullOrWhiteSpace(label))
                    {
                        verifierNames[admin.Id] = label!;
                    }
                }
            }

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
                        role = RoleNormalizer.Normalize(x.Row.Platform?.RoleName ?? string.Empty),
                        isRejected = x.isRejected,
                        isVerified = x.isVerified,
                        verificationStatus = x.status,
                        profileWorkflowStatus = x.Row.Profile?.VerificationStatus ?? VerificationStatus.Pending,
                        cnicDocumentUrl = string.IsNullOrWhiteSpace(x.Row.Profile?.CnicDocumentUrl)
                            ? null
                            : ProfileService.ToPrivateDocumentApiUrl("front", x.Row.User.Id),
                        verifiedDate = x.Row.User.VerifiedDate,
                        verifiedBy = verifiedByName,
                        verifiedByName,
                        verifiedByUserId = verifierId
                    };
                }).ToList();
        }

        private async Task<string?> ResolveVerifierUserNameAsync(string? verifierId)
        {
            if (string.IsNullOrWhiteSpace(verifierId))
            {
                return null;
            }

            var trimmed = verifierId.Trim();
            if (!Guid.TryParse(trimmed, out _))
            {
                return trimmed;
            }

            var admin = await _context.Users.AsNoTracking().Where(u => u.Id == trimmed).Select(u => new { u.UserName, u.Email }).FirstOrDefaultAsync();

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

        public async Task<VerificationSafetyResult> EvaluateInteractionAsync(string targetUserId) =>
            await EvaluateAsync(targetUserId,"The user you are attempting to interact with has not been verified. Please proceed with caution.");

        public async Task<VerificationSafetyResult> EvaluateTransactionAsync(string requiredUserId) => await EvaluateAsync(requiredUserId,"Transactions are not permitted with unverified users. Please verify the user's identity before proceeding.");

        public async Task EnsureVerifiedForInteractionAsync(string targetUserId)
        {
            var result = await EvaluateInteractionAsync(targetUserId);

            if (!result.Allowed)
            {
                throw new VerificationSafetyException(result.Message, result.ReasonCode, result.VerificationStatus);
            }
        }

        public async Task EnsureVerifiedForTransactionAsync(string requiredUserId)
        {
            var result = await EvaluateTransactionAsync(requiredUserId);

            if (!result.Allowed)
            {
                throw new VerificationSafetyException(result.Message, result.ReasonCode, result.VerificationStatus);
            }
        }

        private async Task<VerificationSafetyResult> EvaluateAsync(string userId, string blockedMessage)
        {
            var (isRejected, isVerified, status) = await GetFlagsAsync(userId);

            var allowed = !isRejected && isVerified;

            return new VerificationSafetyResult
            {
                Allowed = allowed,
                ReasonCode = allowed ? string.Empty : EffectiveVerificationStatus.ReasonUserNotVerified,
                VerificationStatus = status,
                Message = allowed ? string.Empty : blockedMessage,
                IsVerified = isVerified,
                IsRejected = isRejected
            };
        }
    }

    public class VerificationSafetyException : InvalidOperationException
    {
        public string ReasonCode { get; }
        public string VerificationStatus { get; }

        public VerificationSafetyException(string message, string reasonCode, string verificationStatus) : base(message)
        {
            ReasonCode = reasonCode;
            VerificationStatus = verificationStatus;
        }
    }
}
