using System.Globalization;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace Upstart.Helpers
{
    /// <summary>
    /// Shared email format rules for signup, admin-create, forgot-password, and SP-aligned checks.
    /// </summary>
    public static class EmailValidator
    {
        /// <summary>
        /// Practical email pattern: local@domain.tld (no spaces; domain has a dot).
        /// Kept aligned with dbo.SP_USERS_INSERT_RECORDS validation.
        /// </summary>
        public const string Pattern = @"^[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)+$";

        public const string ErrorMessage = "Please enter a valid email address (example: name@example.com).";

        private static readonly Regex FormatRegex = new(Pattern,RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        public static bool IsValid(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return false;
            }

            var trimmed = email.Trim();

            if (trimmed.Length < 6 || trimmed.Length > 256)
            {
                return false;
            }

            if (trimmed.Contains(' ') || trimmed.Contains("..") || trimmed.Contains("@@"))
            {
                return false;
            }

            if (!FormatRegex.IsMatch(trimmed))
            {
                return false;
            }

            try
            {
                var parsed = new MailAddress(trimmed);
                return string.Equals(parsed.Address, trimmed, StringComparison.OrdinalIgnoreCase)
                       && parsed.Host.Contains('.')
                       && !parsed.Host.StartsWith('.')
                       && !parsed.Host.EndsWith('.');
            }
            catch (FormatException)
            {
                return false;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        public static string Normalize(string? email) =>
            (email ?? string.Empty).Trim().ToLowerInvariant();

        public static void EnsureValid(string? email)
        {
            if (!IsValid(email))
            {
                throw new InvalidOperationException(ErrorMessage);
            }
        }
    }
}
