namespace Upstart.Models.Auth
{
    public class AuthLoginResponse
    {
        public string Token { get; set; } = string.Empty;
        public DateTime Expiration { get; set; }
        public string Role { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public bool IsSuperAdmin { get; set; }
        public string DashboardRoute { get; set; } = string.Empty;
        public bool RequiresProfileCompletion { get; set; }

        /// <summary>Authoritative missing required profile fields for the user's role.</summary>
        public IReadOnlyList<string> MissingProfileFields { get; set; } = Array.Empty<string>();

        public bool IsProfileComplete { get; set; }

        /// <summary>True when the user must establish a permanent password (temp credential login).</summary>
        public bool RequiresPasswordChange { get; set; }

        /// <summary>
        /// Explicit status for React: "PASSWORD_SETUP_REQUIRED" when a temporary credential was used.
        /// </summary>
        public string? PasswordSetupStatus { get; set; }
    }
}
