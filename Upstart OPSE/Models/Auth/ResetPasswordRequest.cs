using System.Text.Json.Serialization;
using Upstart.Helpers;

namespace Upstart.Models.Auth
{
    public class ResetPasswordRequest
    {
        public string? Email { get; set; }
        public string? UserId { get; set; }
        public string? SessionId { get; set; }

        [JsonPropertyName("resetToken")]
        public string? ResetToken { get; set; }

        /// <summary>Frontend alias for resetToken.</summary>
        [JsonPropertyName("token")]
        public string? Token { get; set; }

        /// <summary>Optional: allow reset in one step with the email OTP (when resetToken was not obtained).</summary>
        [JsonPropertyName("otp")]
        public string? Otp { get; set; }

        [JsonPropertyName("code")]
        public string? Code { get; set; }

        [JsonPropertyName("newPassword")]
        public string? NewPassword { get; set; }

        /// <summary>Frontend alias for newPassword.</summary>
        [JsonPropertyName("password")]
        public string? Password { get; set; }

        [JsonPropertyName("confirmPassword")]
        public string? ConfirmPassword { get; set; }

        /// <summary>Frontend alias for confirmPassword.</summary>
        [JsonPropertyName("confirm")]
        public string? Confirm { get; set; }

        public string GetPassword() => (NewPassword ?? Password ?? string.Empty).Trim();

        public string GetConfirmPassword() =>
            (ConfirmPassword ?? Confirm ?? NewPassword ?? Password ?? string.Empty).Trim();

        public string GetResetToken() => (ResetToken ?? Token ?? string.Empty).Trim();

        public string GetOtp() => (Otp ?? Code ?? string.Empty).Trim();

        /// <summary>Validation for OTP-verified reset (email + sessionId + new password).</summary>
        public IEnumerable<string> ValidateForOtpSession()
        {
            if (string.IsNullOrWhiteSpace(Email))
            {
                yield return "Email is required.";
            }

            if (string.IsNullOrWhiteSpace(SessionId))
            {
                yield return "Reset session is missing. Please verify your email code again.";
            }

            foreach (var error in PasswordPolicy.ValidateNewPassword(GetPassword(), GetConfirmPassword()))
            {
                yield return error;
            }
        }

        public IEnumerable<string> Validate()
        {
            if (string.IsNullOrWhiteSpace(Email))
            {
                yield return "Email is required.";
            }

            if (string.IsNullOrWhiteSpace(GetResetToken())
                && string.IsNullOrWhiteSpace(GetOtp())
                && string.IsNullOrWhiteSpace(SessionId))
            {
                yield return "Reset session is invalid. Please verify your email code again.";
            }

            foreach (var error in PasswordPolicy.ValidateNewPassword(GetPassword(), GetConfirmPassword()))
            {
                yield return error;
            }
        }
    }
}
