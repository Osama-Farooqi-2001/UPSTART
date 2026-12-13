namespace Upstart.Models.Auth
{
    public class ForgotPasswordResult
    {
        public bool OtpSent { get; set; }
        public string SessionId { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public int ExpiresInMinutes { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
    }

    public class VerifyOtpResult
    {
        public bool ResetAllowed { get; set; }
        public string ResetToken { get; set; } = string.Empty;
        public string SessionId { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class ValidateResetSessionResult
    {
        public bool ResetAllowed { get; set; }
        public string Email { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string SessionId { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
