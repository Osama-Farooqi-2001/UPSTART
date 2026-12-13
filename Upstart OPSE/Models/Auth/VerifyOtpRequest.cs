using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Upstart.Models.Auth
{
    public class VerifyOtpRequest
    {
        [Required]
        [EmailAddress(ErrorMessage = "Please enter a valid email address (example: name@example.com).")]
        [RegularExpression(
            Helpers.EmailValidator.Pattern,
            ErrorMessage = Helpers.EmailValidator.ErrorMessage)]
        [MaxLength(256)]
        public string Email { get; set; } = string.Empty;

        /// <summary>Optional if session can be resolved from email.</summary>
        public string? UserId { get; set; }

        /// <summary>Optional if session can be resolved from email.</summary>
        public string? SessionId { get; set; }

        [JsonPropertyName("otp")]
        public string? Otp { get; set; }

        /// <summary>Frontend alias — some forms send "code" instead of "otp".</summary>
        [JsonPropertyName("code")]
        public string? Code { get; set; }

        /// <summary>signup | reset-password</summary>
        public string? Purpose { get; set; }

        public string GetOtp() => (Otp ?? Code ?? string.Empty).Trim();
    }
}
