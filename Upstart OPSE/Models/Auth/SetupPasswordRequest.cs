using System.ComponentModel.DataAnnotations;
using Upstart.Helpers;

namespace Upstart.Models.Auth
{
    /// <summary>
    /// Completes first-login / forgot-password permanent password setup.
    /// User identity must come from the authenticated temporary JWT — not from the body.
    /// </summary>
    public class SetupPasswordRequest : IValidatableObject
    {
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
