using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Upstart.Helpers
{
    /// <summary>
    /// Single source of truth for password rules (signup, setup, reset, change).
    /// Mirrors the rules the app already enforces in services/DTOs: minimum length 8.
    /// Identity options in Program.cs are configured from these constants.
    /// </summary>
    public static class PasswordPolicy
    {
        public const int RequiredLength = 8;
        public const int RequiredUniqueChars = 1;
        public const bool RequireDigit = false;
        public const bool RequireLowercase = false;
        public const bool RequireUppercase = false;
        public const bool RequireNonAlphanumeric = false;

        public const string RequirementsMessage = "Password must be at least 8 characters.";

        public const string MismatchMessage = "Password and confirmation do not match.";

        public const string RequiredMessage = "Password is required.";

        /// <summary>Apply this policy to ASP.NET Identity password options.</summary>
        public static void ApplyTo(PasswordOptions options)
        {
            options.RequiredLength = RequiredLength;
            options.RequiredUniqueChars = RequiredUniqueChars;
            options.RequireDigit = RequireDigit;
            options.RequireLowercase = RequireLowercase;
            options.RequireUppercase = RequireUppercase;
            options.RequireNonAlphanumeric = RequireNonAlphanumeric;
        }

        public static bool IsValid(string? password)
        {
            var value = password ?? string.Empty;
            return value.Length >= RequiredLength;
        }

        /// <summary>Returns human-readable validation errors (empty when valid).</summary>
        public static IReadOnlyList<string> Validate(string? password)
        {
            if (string.IsNullOrEmpty(password))
            {
                return new[] { RequiredMessage };
            }

            if (password.Length < RequiredLength)
            {
                return new[] { RequirementsMessage };
            }

            return Array.Empty<string>();
        }

        public static void EnsureValid(string? password)
        {
            var errors = Validate(password);

            if (errors.Count > 0)
            {
                throw new InvalidOperationException(errors[0]);
            }
        }

        public static bool PasswordsMatch(string? password, string? confirmPassword) =>
            string.Equals(password ?? string.Empty, confirmPassword ?? string.Empty, StringComparison.Ordinal);

        public static void EnsureMatch(string? password, string? confirmPassword)
        {
            if (!PasswordsMatch(password, confirmPassword))
            {
                throw new InvalidOperationException(MismatchMessage);
            }
        }

        /// <summary>
        /// Validate password + optional confirmation. When <paramref name="confirmPassword"/>
        /// is null/omitted, confirmation is not required (keeps older clients working).
        /// </summary>
        public static IReadOnlyList<string> ValidateNewPassword(string? password,string? confirmPassword,bool requireConfirmation = true)
        {
            var errors = new List<string>();
            errors.AddRange(Validate(password));

            if (requireConfirmation|| !string.IsNullOrEmpty(confirmPassword))
            {
                if (!PasswordsMatch(password, confirmPassword))
                {
                    errors.Add(MismatchMessage);
                }
            }

            return errors;
        }

        public static void EnsureNewPassword(string? password,string? confirmPassword,bool requireConfirmation = true)
        {
            foreach (var error in ValidateNewPassword(password, confirmPassword, requireConfirmation))
            {
                throw new InvalidOperationException(error);
            }
        }
    }

    /// <summary>DataAnnotations attribute that applies <see cref="PasswordPolicy"/>.</summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class PasswordPolicyAttribute : ValidationAttribute
    {
        public PasswordPolicyAttribute() : base(() => PasswordPolicy.RequirementsMessage)
        {

        }

        public override bool IsValid(object? value)
        {
            if (value is null)
            {
                return false;
            }

            return PasswordPolicy.IsValid(Convert.ToString(value));
        }

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            var errors = PasswordPolicy.Validate(Convert.ToString(value));

            if (errors.Count == 0)
            {
                return ValidationResult.Success;
            }

            return new ValidationResult(errors[0]);
        }
    }
}
