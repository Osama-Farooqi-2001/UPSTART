using System.ComponentModel.DataAnnotations;
using Upstart.Helpers;

namespace Upstart.Models.Auth
{
    /// <summary>
    /// Used after the user logs in with a temporary password
    /// and wants to pick a real password of their own.
    /// </summary>
    public class ChangePasswordRequest : IValidatableObject
    {
        /// <summary>Optional when the user is already logged in (JWT).</summary>
        public string? Email { get; set; }

        [Required]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = PasswordPolicy.RequiredMessage)]
        [PasswordPolicy]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirm password is required.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!PasswordPolicy.PasswordsMatch(NewPassword, ConfirmPassword))
            {
                yield return new ValidationResult(
                    PasswordPolicy.MismatchMessage,
                    new[] { nameof(ConfirmPassword) });
            }
        }
    }
}
