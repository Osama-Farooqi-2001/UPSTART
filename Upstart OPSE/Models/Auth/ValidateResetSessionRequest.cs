using System.Text.Json.Serialization;

namespace Upstart.Models.Auth
{
    public class ValidateResetSessionRequest
    {
        public string? Email { get; set; }
        public string? UserId { get; set; }
        public string? SessionId { get; set; }

        [JsonPropertyName("resetToken")]
        public string? ResetToken { get; set; }

        [JsonPropertyName("token")]
        public string? Token { get; set; }

        public string GetResetToken() => (ResetToken ?? Token ?? string.Empty).Trim();

        public IEnumerable<string> Validate()
        {
            if (string.IsNullOrWhiteSpace(Email))
            {
                yield return "Email is required.";
            }

            if (string.IsNullOrWhiteSpace(GetResetToken()))
            {
                yield return "Reset token is missing. Please verify your OTP again.";
            }
        }
    }
}
