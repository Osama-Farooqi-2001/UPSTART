using Upstart.Constants;

namespace Upstart.Helpers
{
    /// <summary>
    /// Maps any casing / legacy misspelling to the canonical <see cref="AppRoles"/> values.
    /// </summary>
    public static class RoleNormalizer
    {
        public static string Normalize(string? rawRole)
        {
            if (string.IsNullOrWhiteSpace(rawRole))
            {
                return string.Empty;
            }

            return rawRole.Trim().ToLowerInvariant() switch
            {
                "admin" => AppRoles.Admin,
                "entrepreneur" or "entrepreneure" => AppRoles.Entrepreneur,
                "mentor" => AppRoles.Mentor,
                "vendor" => AppRoles.Vendor,
                "marketing" or "markerting" => AppRoles.Marketing,
                "courier" or "courior" => AppRoles.Courier,
                _ => string.Empty
            };
        }

        public static bool IsValidRole(string? role) =>
            !string.IsNullOrWhiteSpace(Normalize(role));

        /// <summary>Identity / DB NormalizedName column (UPPER canonical).</summary>
        public static string ToNormalizedName(string? role)
        {
            var canonical = Normalize(role);
            return canonical.Length == 0 ? string.Empty : canonical.ToUpperInvariant();
        }
    }
}
