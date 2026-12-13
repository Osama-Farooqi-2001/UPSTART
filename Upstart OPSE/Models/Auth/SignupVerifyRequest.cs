using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Upstart.Models.Auth
{
    public class SignupVerifyRequest
    {
        [Required]
        [EmailAddress(ErrorMessage = "Please enter a valid email address (example: name@example.com).")]
        [RegularExpression(
            Helpers.EmailValidator.Pattern,
            ErrorMessage = Helpers.EmailValidator.ErrorMessage)]
        [MaxLength(256)]
        public string Email { get; set; } = string.Empty;

        public string? SessionId { get; set; }

        [JsonPropertyName("otp")]
        public string? Otp { get; set; }

        [JsonPropertyName("code")]
        public string? Code { get; set; }

        public string GetOtp() => (Otp ?? Code ?? string.Empty).Trim();
    }

    public class ResendSignupOtpRequest
    {
        [Required]
        [EmailAddress(ErrorMessage = "Please enter a valid email address (example: name@example.com).")]
        [RegularExpression(
            Helpers.EmailValidator.Pattern,
            ErrorMessage = Helpers.EmailValidator.ErrorMessage)]
        [MaxLength(256)]
        public string Email { get; set; } = string.Empty;

        public string? SessionId { get; set; }

        public string? Purpose { get; set; }
    }
}
