using System.Data;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Helpers;
using Upstart.Models;
using Upstart.Models.Auth;
using Upstart.Models.Platform;
using Upstart.Services.Auth;
using Upstart.Services.Search;

namespace Upstart.Services.Platform
{
    public class UserAdminService : IUserAdminService
    {
        private readonly AppDbContext _context;
        private readonly IRoleService _roleService;
        private readonly ISuperAdminGuardService _superAdminGuard;
        private readonly IVerificationStatusService _verificationStatus;
        private readonly SuperAdminSettings _superAdminSettings;
        private readonly ILogger<UserAdminService> _logger;

        public UserAdminService(AppDbContext context,IRoleService roleService,ISuperAdminGuardService superAdminGuard,IVerificationStatusService verificationStatus,IOptions<SuperAdminSettings> superAdminSettings,ILogger<UserAdminService> logger)
        {
            _context = context;
            _roleService = roleService;
            _superAdminGuard = superAdminGuard;
            _verificationStatus = verificationStatus;
            _superAdminSettings = superAdminSettings.Value;
            _logger = logger;
        }

        public async Task<List<object>> GetAllUsersAsync()
        {
            var (_, items) = await GetManageUsersAsync(new ManageUsersQuery
            {
                Page = 1,
                PageSize = 10_000
            });
            return items;
        }

        public async Task<(int TotalCount, List<object> Items)> GetManageUsersAsync(ManageUsersQuery query)
        {
            query ??= new ManageUsersQuery();
            var page = Math.Max(1, query.Page);
            var pageSize = Math.Clamp(query.PageSize <= 0 ? 50 : query.PageSize, 1, 500);

            var filtered = ApplyVerificationFilter(await QueryManageUsersAsync(query.Role, query.Search),query.VerificationStatus);
            
            var total = filtered.Count;
            
            var pageRows = filtered.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            var verifierNames = await ResolveVerifierUserNamesAsync(pageRows.Select(r => r.User.VerifiedBy ?? r.Profile?.VerifiedByAdminId));

            return (total, pageRows.Select(r => ToManageItem(r, verifierNames)).Cast<object>().ToList());
        }

        public async Task<byte[]> ExportManageUsersExcelAsync(ManageUsersQuery query)
        {
            query ??= new ManageUsersQuery();
            
            var rows = ApplyVerificationFilter(await QueryManageUsersAsync(query.Role, query.Search),query.VerificationStatus);

            using var workbook = new XLWorkbook();

            var sheet = workbook.Worksheets.Add("Manage Users");

            var headers = new[]
            {
                "Username", "First Name", "Middle Name", "Last Name", "Email",
                "Role", "Verification Status", "Verified", "Active", "Created Date"
            };

            for (var i = 0; i < headers.Length; i++)
            {
                sheet.Cell(1, i + 1).Value = headers[i];
            }

            sheet.Row(1).Style.Font.Bold = true;

            var rowIndex = 2;

            foreach (var r in rows)
            {
                sheet.Cell(rowIndex, 1).Value = r.User.UserName ?? string.Empty;
                sheet.Cell(rowIndex, 2).Value = r.User.FirstName ?? string.Empty;
                sheet.Cell(rowIndex, 3).Value = r.User.MiddleName ?? string.Empty;
                sheet.Cell(rowIndex, 4).Value = r.User.LastName ?? string.Empty;
                sheet.Cell(rowIndex, 5).Value = r.User.Email ?? string.Empty;
                sheet.Cell(rowIndex, 6).Value = RoleNormalizer.Normalize(r.Platform?.RoleName ?? string.Empty);
                var isRejected = r.Platform?.IsRejected ?? false;
                var effective = _verificationStatus.ResolveEffectiveStatus(isRejected, r.User.IsVerified);
                sheet.Cell(rowIndex, 7).Value = effective;
                sheet.Cell(rowIndex, 8).Value = effective == EffectiveVerificationStatus.Verified ? "Yes" : "No";
                sheet.Cell(rowIndex, 9).Value = r.User.IsActive ? "Active" : "Inactive";
                sheet.Cell(rowIndex, 10).Value = r.User.CreatedDate;
                sheet.Cell(rowIndex, 10).Style.DateFormat.Format = "yyyy-mm-dd hh:mm";
                rowIndex++;
            }

            sheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        public async Task<object> SetUserActiveAsync(string actorUserId, string targetUserId, bool isActive)
        {
            var targetId = (targetUserId ?? string.Empty).Trim();

            if (targetId.Length == 0)
            {
                throw new InvalidOperationException("UserId is required.");
            }

            if (await _superAdminGuard.IsSuperAdminUserAsync(targetId))
            {
                throw new InvalidOperationException("This account cannot be modified.");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == targetId) ?? throw new InvalidOperationException("User not found.");

            user.IsActive = isActive;

            user.ModifiedDate = DateTime.UtcNow;

            user.ModifiedBy = string.IsNullOrWhiteSpace(actorUserId) ? "ADMIN" : actorUserId.Trim();

            await _context.SaveChangesAsync();

            _logger.LogInformation("User {TargetUserId} IsActive set to {IsActive} by {ActorUserId}.",targetId, isActive, actorUserId);

            return new
            {
                success = true,
                userId = user.Id,
                username = user.UserName,
                isActive = user.IsActive,
                message = isActive ? "User activated. They can sign in again." : "User deactivated. Future login attempts will be blocked."
            };
        }

        public async Task<List<object>> GetBrowseUsersAsync()
        {
            var rows = await QueryManageUsersAsync(role: null, search: null);

            return rows.Where(r => r.User.IsActive).Select(r => (object)ToBrowseItem(r)).ToList();
        }

        public async Task<object?> GetBrowseUserByIdAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return null;
            }

            var rows = await QueryManageUsersAsync(role: null, search: null, userId: userId);

            var row = rows.FirstOrDefault();
            
            return row == null ? null : ToBrowseItem(row);
        }

        private async Task<List<UserRow>> QueryManageUsersAsync(string? role,string? search,string? userId = null)
        {
            var excludedIds = await GetExcludedSuperAdminIdsAsync();

            var users = _context.Users.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(userId))
            {
                users = users.Where(u => u.Id == userId);
            }

            if (excludedIds.Count > 0)
            {
                users = users.Where(u => !excludedIds.Contains(u.Id));
            }

            var roleFilter = NormalizeRoleFilter(role);

            var searchTerm = (search ?? string.Empty).Trim();

            var query =
                from u in users
                join p in _context.SetupPlatformMaster.AsNoTracking() on u.Id equals p.UserId into platforms
                from p in platforms.DefaultIfEmpty()
                join prof in _context.UserProfiles.AsNoTracking() on u.Id equals prof.UserId into profiles
                from prof in profiles.DefaultIfEmpty()
                select new UserRow { User = u, Platform = p, Profile = prof };

            if (!string.IsNullOrWhiteSpace(roleFilter))
            {
                var roleLower = roleFilter.ToLower();
                query = query.Where(r => r.Platform != null && r.Platform.RoleName != null && r.Platform.RoleName.ToLower() == roleLower);
            }

            if (searchTerm.Length > 0)
            {
                var normalized = SearchQueryNormalizer.Normalize(searchTerm);
                foreach (var token in normalized.Tokens)
                {
                    var t = token;
                    var prefix = t.Length >= 3 ? t[..3] : t;
                    query = query.Where(r =>
                           (r.User.UserName != null && (r.User.UserName.ToLower().Contains(t) || r.User.UserName.ToLower().Contains(prefix)))
                        || (r.User.Email != null && (r.User.Email.ToLower().Contains(t) || r.User.Email.ToLower().Contains(prefix)))
                        || (r.User.FirstName != null && (r.User.FirstName.ToLower().Contains(t) || r.User.FirstName.ToLower().Contains(prefix)))
                        || (r.User.MiddleName != null && r.User.MiddleName.ToLower().Contains(t))
                        || (r.User.LastName != null && (r.User.LastName.ToLower().Contains(t) || r.User.LastName.ToLower().Contains(prefix)))
                        || (r.User.Address != null && r.User.Address.ToLower().Contains(t))
                        || (r.User.Address2 != null && r.User.Address2.ToLower().Contains(t))
                        || (r.Platform != null && r.Platform.RoleName != null && r.Platform.RoleName.ToLower().Contains(t))
                        || (r.Profile != null && r.Profile.Category != null && r.Profile.Category.ToLower().Contains(t))
                        || (r.Profile != null && r.Profile.Domain != null && r.Profile.Domain.ToLower().Contains(t))
                        || (r.Profile != null && r.Profile.Bio != null && r.Profile.Bio.ToLower().Contains(t)));
                }
            }

            var rows = await query.OrderBy(r => r.User.UserName).ToListAsync();

            // Extra safety: config-based Super Admin names that may not be in the ID set yet.
            rows = rows.Where(r => !_roleService.IsConfiguredSuperAdmin(r.User.UserName) && !_roleService.IsConfiguredSuperAdmin(r.User.Email) && !_roleService.IsConfiguredSuperAdmin(r.User.Id)).ToList();

            if (searchTerm.Length == 0)
            {
                return rows;
            }

            // In-memory Smart Search ranking / fuzzy filter for admin user directory.
            var scoredQuery = SearchQueryNormalizer.Normalize(searchTerm);
            var weights = new SearchWeights();
            var matchedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in rows)
            {
                var display = SearchDocumentFactory.PersonName(
                    r.User.FirstName,
                    r.User.MiddleName,
                    r.User.LastName,
                    r.User.UserName,
                    r.User.Id);

                var scored = SearchScoreCalculator.Score(
                    new SearchableDocument
                    {
                        EntityType = SearchEntityTypes.User,
                        Id = r.User.Id,
                        Title = display,
                        Subtitle = SearchDocumentFactory.Join(r.User.UserName, r.User.FirstName, r.User.LastName),
                        Description = SearchDocumentFactory.Join(r.User.Email, r.Profile?.Bio),
                        Category = FirstNonEmpty(r.Profile?.Category, r.Platform?.RoleName),
                        Keywords = SearchDocumentFactory.Join(
                            r.User.UserName,
                            r.User.Email,
                            r.Platform?.RoleName,
                            r.Profile?.Category,
                            r.Profile?.Domain,
                            r.User.MiddleName,
                            r.User.Address,
                            r.User.Address2),
                        Location = SearchDocumentFactory.Join(r.User.Address, r.User.Address2),
                        Attributes = SearchDocumentFactory.Join(r.Platform?.RoleName, r.Profile?.Domain)
                    },
                    scoredQuery,
                    weights,
                    minFuzzyQueryLength: 3);

                if (scored != null)
                {
                    matchedIds.Add(r.User.Id);
                }
            }

            return rows.Where(r => matchedIds.Contains(r.User.Id)).ToList();
        }

        private async Task<HashSet<string>> GetExcludedSuperAdminIdsAsync()
        {
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                var connection = _context.Database.GetDbConnection();
                
                var shouldClose = connection.State != ConnectionState.Open;

                if (shouldClose)
                {
                    await connection.OpenAsync();
                }

                try
                {
                    await using var command = connection.CreateCommand();
                    
                    command.CommandText = "SELECT Id FROM SETUP_USERS_PERSONAL_MASTER WHERE ISSUPERADMIN = 1";
                    
                    await using var reader = await command.ExecuteReaderAsync();
                    
                    while (await reader.ReadAsync())
                    {
                        if (!reader.IsDBNull(0))
                        {
                            ids.Add(reader.GetString(0));
                        }
                    }
                }
                finally
                {
                    if (shouldClose)
                    {
                        await connection.CloseAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Could not read ISSUPERADMIN ids for Manage Users filter.");
            }

            // Resolve configured Super Admin usernames / emails / ids without scanning the whole table.
            foreach (var raw in _superAdminSettings.UserNames ?? Array.Empty<string>())
            {
                if (string.IsNullOrWhiteSpace(raw))
                {
                    continue;
                }

                var key = raw.Trim();

                ids.Add(key);

                var match = await _context.Users.AsNoTracking().Where(u => u.Id == key || (u.UserName != null && u.UserName.ToLower() == key.ToLower()) || (u.Email != null && u.Email.ToLower() == key.ToLower())) .Select(u => u.Id).FirstOrDefaultAsync();

                if (!string.IsNullOrWhiteSpace(match))
                {
                    ids.Add(match);
                }
            }

            return ids;
        }

        private static string? FirstNonEmpty(params string?[] values) =>
            values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));

        private static string? NormalizeRoleFilter(string? role)
        {
            if (string.IsNullOrWhiteSpace(role))
            {
                return null;
            }

            var trimmed = role.Trim();
            if (trimmed.Equals("All", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("All Roles", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("*", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return RoleNormalizer.Normalize(trimmed);
        }

        private List<UserRow> ApplyVerificationFilter(List<UserRow> rows, string? verificationStatus)
        {
            var filter = (verificationStatus ?? string.Empty).Trim();
            if (filter.Length == 0 || filter.Equals("All", StringComparison.OrdinalIgnoreCase) || filter.Equals("*", StringComparison.OrdinalIgnoreCase))
            {
                return rows;
            }

            // Pending = submitted-for-review workflow (not the same as Unverified).
            if (filter.Equals("Pending", StringComparison.OrdinalIgnoreCase) || filter.Equals("Submitted", StringComparison.OrdinalIgnoreCase))
            {
                return rows.Where(r => string.Equals(r.Profile?.VerificationStatus,VerificationStatus.Submitted,StringComparison.OrdinalIgnoreCase)).ToList();
            }

            var target = filter.Equals("Verified", StringComparison.OrdinalIgnoreCase) ? EffectiveVerificationStatus.Verified : filter.Equals("Rejected", StringComparison.OrdinalIgnoreCase) ? EffectiveVerificationStatus.Rejected : EffectiveVerificationStatus.Unverified;

            return rows
                .Where(r =>
                {
                    var isRejected = r.Platform?.IsRejected ?? false;
                    var effective = _verificationStatus.ResolveEffectiveStatus(isRejected, r.User.IsVerified);
                    return string.Equals(effective, target, StringComparison.OrdinalIgnoreCase);
                }).ToList();
        }

        private object ToManageItem(UserRow r, IReadOnlyDictionary<string, string>? verifierNames = null)
        {
            var isRejected = r.Platform?.IsRejected ?? false;

            var effective = _verificationStatus.ResolveEffectiveStatus(isRejected, r.User.IsVerified);

            var verifierId = r.User.VerifiedBy ?? r.Profile?.VerifiedByAdminId;

            string? verifiedByName = null;

            if (!string.IsNullOrWhiteSpace(verifierId))
            {
                if (Guid.TryParse(verifierId, out _))
                {
                    verifierNames?.TryGetValue(verifierId, out verifiedByName);
                }
                else
                {
                    verifiedByName = verifierId;
                }
            }

            return new
            {
                userId = r.User.Id,
                username = r.User.UserName,
                email = r.User.Email,
                firstName = r.User.FirstName,
                middleName = r.User.MiddleName,
                lastName = r.User.LastName,
                fullName = FullName(r.User),
                cnic = r.User.CNIC,
                phoneNumber = r.User.PhoneNumber,
                address = r.User.Address,
                dateOfBirth = r.User.DateOfBirth,
                role = RoleNormalizer.Normalize(r.Platform?.RoleName ?? string.Empty),
                roleName = r.Platform?.RoleName,
                roles = string.IsNullOrWhiteSpace(r.Platform?.RoleName) ? Array.Empty<string>() : new[] { RoleNormalizer.Normalize(r.Platform!.RoleName) },
                isActive = r.User.IsActive,
                isRejected,
                isVerified = r.User.IsVerified && !isRejected,
                verificationStatus = effective,
                profileWorkflowStatus = r.Profile?.VerificationStatus ?? VerificationStatus.Pending,
                verifiedDate = r.User.VerifiedDate,
                verifiedBy = verifiedByName,
                verifiedByName,
                verifiedByUserId = verifierId,
                isProfileComplete = r.Profile?.IsProfileComplete ?? false,
                profileImageUrl = r.Profile?.ProfileImageUrl,
                category = r.Profile?.Category,
                domain = r.Profile?.Domain,
                createdDate = r.User.CreatedDate
            };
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
                var label = !string.IsNullOrWhiteSpace(row.UserName) ? row.UserName! : row.Email;
                if (!string.IsNullOrWhiteSpace(label))
                {
                    map[row.Id] = label!;
                }
            }

            return map;
        }

        private object ToBrowseItem(UserRow r)
        {
            var isRejected = r.Platform?.IsRejected ?? false;
            var effective = _verificationStatus.ResolveEffectiveStatus(isRejected, r.User.IsVerified);
            return new
            {
                userId = r.User.Id,
                username = r.User.UserName,
                firstName = r.User.FirstName,
                lastName = r.User.LastName,
                displayName = FullName(r.User),
                role = RoleNormalizer.Normalize(r.Platform?.RoleName ?? string.Empty),
                bio = r.Profile?.Bio,
                category = r.Profile?.Category,
                domain = r.Profile?.Domain,
                hourlyRate = r.Profile?.HourlyRate ?? 0m,
                averageRating = r.Profile?.AverageRating ?? 0m,
                reviewCount = r.Profile?.ReviewCount ?? 0,
                profileImageUrl = r.Profile?.ProfileImageUrl,
                isRejected,
                isVerified = r.User.IsVerified && !isRejected,
                verificationStatus = effective,
                isActive = r.User.IsActive
            };
        }

        private static string FullName(ApplicationUser user) => string.Join(' ', new[] { user.FirstName, user.MiddleName, user.LastName }.Where(part => !string.IsNullOrWhiteSpace(part)));

        private sealed class UserRow
        {
            public ApplicationUser User { get; set; } = null!;
            public SetupPlatformMaster? Platform { get; set; }
            public UserProfile? Profile { get; set; }
        }
    }
}
