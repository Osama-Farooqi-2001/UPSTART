namespace Upstart.Models.Auth
{
    public class StartSignupResult
    {
        public bool OtpSent { get; set; }
        public string SessionId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        /// <summary>SETUP_USERS_PERSONAL_MASTER.UserName — use this to sign in after verification.</summary>
        public string Username { get; set; } = string.Empty;
        public int ExpiresInMinutes { get; set; }

        /// <summary>UTC instant when the OTP expires (for client countdown).</summary>
        public DateTime ExpiresAtUtc { get; set; }

        public string Message { get; set; } = string.Empty;
    }
}
