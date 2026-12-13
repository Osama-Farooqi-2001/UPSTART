using System.ComponentModel.DataAnnotations;

namespace Upstart.Models.Auth
{
    public class ForgotPasswordRequest
    {
        [Required]
        [EmailAddress(ErrorMessage = "Please enter a valid email address (example: name@example.com).")]
        [RegularExpression(
            Helpers.EmailValidator.Pattern,
            ErrorMessage = Helpers.EmailValidator.ErrorMessage)]
        [MaxLength(256)]
        public string Email { get; set; } = string.Empty;
    }
}
