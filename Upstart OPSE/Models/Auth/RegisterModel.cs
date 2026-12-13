using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Upstart.Helpers;

namespace Upstart.Models.Auth
{
    public class RegisterModel : IValidatableObject
    {
        [Required, MaxLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [MaxLength(50)]
        public string? MiddleName { get; set; }

        [Required, MaxLength(50)]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address (example: name@example.com).")]
        [RegularExpression(
            EmailValidator.Pattern,
            ErrorMessage = EmailValidator.ErrorMessage)]
        [MaxLength(256)]
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Optional. Platform usernames are auto-generated as firstname.lastname (+ numeric suffix).
        /// </summary>
        [MaxLength(50)]
        public string? Username { get; set; }

        [Required(ErrorMessage = PasswordPolicy.RequiredMessage)]
        [PasswordPolicy]
        public string Password { get; set; } = string.Empty;

        /// <summary>Optional confirmation; validated when the client sends it.</summary>
        [JsonPropertyName("confirmPassword")]
        public string? ConfirmPassword { get; set; }

        [Required]
        public string Role { get; set; } = string.Empty;

        [MaxLength(15)]
        [RegularExpression(@"^\d{5}-\d{7}-\d{1}$", ErrorMessage = "CNIC must be in format 12345-1234567-1.")]
        public string? CNIC { get; set; }

        [MaxLength(250)]
        public string? Address { get; set; }

        [MaxLength(250)]
        public string? Address2 { get; set; }

        public DateTime? DateOfBirth { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var email = (Email ?? string.Empty).Trim();
            if (email.Length > 0 && !EmailValidator.IsValid(email))
            {
                yield return new ValidationResult(
                    EmailValidator.ErrorMessage,
                    new[] { nameof(Email) });
            }

            if (ConfirmPassword != null
                && !PasswordPolicy.PasswordsMatch(Password, ConfirmPassword))
            {
                yield return new ValidationResult(
                    PasswordPolicy.MismatchMessage,
                    new[] { nameof(ConfirmPassword) });
            }
        }
    }
}
