using System.Text.RegularExpressions;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Helpers;
using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    /// <summary>
    /// Centralized role-based profile requirements (single source of truth).
    /// Mentor/Entrepreneur/Vendor: ProfilePicture + CNIC front/back PDFs (+ Vendor NTN/domain).
    /// Marketing/Courier: ProfilePicture + NTN only (no CNIC number or CNIC PDFs; placeholder CNIC stored).
    /// Admin/SuperAdmin: skip completion entirely.
    /// </summary>
    public class ProfileRequirementsService : IProfileRequirementsService
    {
        private static readonly HashSet<string> NtnRequiredRoles = new(StringComparer.OrdinalIgnoreCase)
        {
            AppRoles.Vendor,
            AppRoles.Courier,
            AppRoles.Marketing
        };

        private static readonly HashSet<string> BankAllowedRoles = new(StringComparer.OrdinalIgnoreCase)
        {
            AppRoles.Mentor,
            AppRoles.Vendor,
            AppRoles.Courier,
            AppRoles.Marketing
        };

        /// <summary>
        /// Marketing / Courier: no CNIC textbox — this placeholder is persisted instead.
        /// </summary>
        private static readonly HashSet<string> PlaceholderCnicRoles = new(StringComparer.OrdinalIgnoreCase)
        {
            AppRoles.Courier,
            AppRoles.Marketing
        };

        public const string PlaceholderCnic = "00000-0000000-0";

        private static readonly Regex CnicRegex = new(@"^\d{5}-\d{7}-\d{1}$", RegexOptions.Compiled);

        /// <summary>
        /// Accepted Pakistani NTN shapes after <see cref="NormalizeNtn"/>:
        /// 7+1 with hyphen (1234567-8), 9 digits, or 13 digits (CNIC-linked).
        /// </summary>
        private static readonly Regex NtnRegex = new(@"^(\d{7}-\d{1}|\d{9}|\d{13})$", RegexOptions.Compiled);

        public const string NtnFormatMessage =
            "NTN must be 7 digits with a check digit (e.g. 1234567-8), 9 digits, or 13 digits.";

        public const string NtnLockedMessage =
            "NTN cannot be changed once saved. A different NTN requires a new vendor account. Contact support if a correction is needed.";

        public bool RequiresNtn(string? role)
        {
            var normalized = RoleNormalizer.Normalize(role ?? string.Empty);

            return NtnRequiredRoles.Contains(normalized);
        }

        public bool RequiresVendorServiceFields(string? role)
        {
            var normalized = RoleNormalizer.Normalize(role ?? string.Empty);

            return string.Equals(normalized, AppRoles.Vendor, StringComparison.OrdinalIgnoreCase);
        }

        public bool AllowsBankDetails(string? role, bool isSuperAdmin = false)
        {
            if (isSuperAdmin)
            {
                return false;
            }

            var normalized = RoleNormalizer.Normalize(role ?? string.Empty);

            if (string.Equals(normalized, AppRoles.Admin, StringComparison.OrdinalIgnoreCase) || string.Equals(normalized, AppRoles.Entrepreneur, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return BankAllowedRoles.Contains(normalized);
        }

        public bool UsesPlaceholderCnic(string? role)
        {
            var normalized = RoleNormalizer.Normalize(role ?? string.Empty);
            return PlaceholderCnicRoles.Contains(normalized);
        }

        public bool SkipsProfileCompletion(string? role, bool isSuperAdmin)
        {
            if (isSuperAdmin)
            {
                return true;
            }

            var normalized = RoleNormalizer.Normalize(role ?? string.Empty);

            return string.Equals(normalized, AppRoles.Admin, StringComparison.OrdinalIgnoreCase);
        }

        public ProfileRequirementsDto BuildRequirements(string? role, bool isSuperAdmin = false)
        {
            if (SkipsProfileCompletion(role, isSuperAdmin))
            {
                return new ProfileRequirementsDto
                {
                    Role = RoleNormalizer.Normalize(role ?? AppRoles.Admin),
                    ProfileCompleted = true,
                    RequiresNtn = false,
                    RequiresVendorServiceFields = false,
                    AllowsBankDetails = false,
                    UsesPlaceholderCnic = false,
                    RequiresCnicNumber = false,
                    SkipsCompletion = true,
                    RequiredFields = Array.Empty<string>(),
                    OptionalFields = Array.Empty<string>(),
                    BusinessFields = Array.Empty<string>(),
                    MissingFields = Array.Empty<string>()
                };
            }

            var requiresNtn = RequiresNtn(role);
            var requiresVendorService = RequiresVendorServiceFields(role);
            var allowsBank = AllowsBankDetails(role, isSuperAdmin);
            var usesPlaceholderCnic = UsesPlaceholderCnic(role);

            var required = new List<string> { "ProfilePicture" };
            // Marketing / Courier skip CNIC PDF uploads entirely.
            if (!usesPlaceholderCnic)
            {
                required.Add("CnicFront");
                required.Add("CnicBack");
            }

            if (requiresNtn)
            {
                required.Add("Ntn");
            }

            if (requiresVendorService)
            {
                required.Add("Category");
                required.Add("Domain");
            }

            var business = new List<string>();
            if (requiresNtn)
            {
                business.Add("Ntn");
            }
            if (requiresVendorService)
            {
                business.Add("Category");
                business.Add("Domain");
            }

            var optional = new List<string>
            {
                "FirstName",
                "LastName",
                "MiddleName",
                "Email",
                "Phone",
                "Address",
                "Bio"
            };
            if (!usesPlaceholderCnic)
            {
                optional.Add("Cnic");
            }

            return new ProfileRequirementsDto
            {
                Role = RoleNormalizer.Normalize(role ?? string.Empty),
                ProfileCompleted = false,
                RequiresNtn = requiresNtn,
                RequiresVendorServiceFields = requiresVendorService,
                AllowsBankDetails = allowsBank,
                UsesPlaceholderCnic = usesPlaceholderCnic,
                RequiresCnicNumber = !usesPlaceholderCnic,
                SkipsCompletion = false,
                RequiredFields = required,
                OptionalFields = optional,
                BusinessFields = business,
                MissingFields = Array.Empty<string>()
            };
        }

        public ProfileRequirementsDto Evaluate(ApplicationUser user,UserProfile profile,string? role,bool isSuperAdmin = false)
        {
            var dto = BuildRequirements(role, isSuperAdmin);
            if (dto.SkipsCompletion)
            {
                dto.ProfileCompleted = true;
                return dto;
            }

            var missing = new List<string>();
            foreach (var field in dto.RequiredFields)
            {
                if (!HasValue(user, profile, field))
                {
                    missing.Add(field);
                }
            }

            dto.MissingFields = missing;

            dto.ProfileCompleted = missing.Count == 0;

            return dto;
        }

        public bool IsProfileComplete(ApplicationUser user,UserProfile profile,string? role,bool isSuperAdmin = false) =>
            Evaluate(user, profile, role, isSuperAdmin).ProfileCompleted;

        public static bool IsValidCnic(string? value) =>
            !string.IsNullOrWhiteSpace(value) && CnicRegex.IsMatch(value.Trim());

        public static bool IsValidNtn(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            return NtnRegex.IsMatch(NormalizeNtn(value));
        }

        /// <summary>
        /// Trims whitespace and normalises hyphenated 8-digit forms to <c>#######-#</c>.
        /// Digits-only 8-char values become <c>#######-#</c>; 9- and 13-digit values stay digits-only.
        /// </summary>
        public static string NormalizeNtn(string? value)
        {
            var raw = (value ?? string.Empty).Trim().Replace(" ", "");
            if (raw.Length == 0)
            {
                return string.Empty;
            }

            var digits = Regex.Replace(raw, @"\D", "");
            if (digits.Length == 8)
            {
                return $"{digits[..7]}-{digits[7]}";
            }

            if (digits.Length is 9 or 13)
            {
                return digits;
            }

            // Keep a well-formed hyphenated input as-is for regex validation messaging.
            if (Regex.IsMatch(raw, @"^\d{7}-\d{1}$"))
            {
                return raw;
            }

            return raw;
        }

        private static bool HasValue(ApplicationUser user, UserProfile profile, string field) =>
            field switch
            {
                "FirstName" => !string.IsNullOrWhiteSpace(user.FirstName),
                "LastName" => !string.IsNullOrWhiteSpace(user.LastName),
                "Phone" => !string.IsNullOrWhiteSpace(profile.DisplayPhone)
                           || !string.IsNullOrWhiteSpace(user.PhoneNumber),
                "Address" => !string.IsNullOrWhiteSpace(user.Address),
                "Cnic" => !string.IsNullOrWhiteSpace(user.CNIC),
                "Ntn" or "NtnNumber" => !string.IsNullOrWhiteSpace(profile.NtnNumber),
                "Category" => !string.IsNullOrWhiteSpace(profile.Category),
                "Domain" => !string.IsNullOrWhiteSpace(profile.Domain),
                "ProfilePicture" => !string.IsNullOrWhiteSpace(profile.ProfileImageUrl),
                "CnicFront" or "CnicFrontDocument" => !string.IsNullOrWhiteSpace(profile.CnicDocumentUrl),
                "CnicBack" or "CnicBackDocument" => !string.IsNullOrWhiteSpace(profile.CnicBackDocumentUrl),
                _ => true
            };
    }
}
