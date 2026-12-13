using Upstart.Models.Auth;

namespace Upstart.Services.Auth
{
    /// <summary>
    /// Temporary credentials for admin-create (login password) and forgot-password (email OTP).
    /// </summary>
    public interface ITemporaryCredentialService
    {
        /// <summary>Admin-create: secure temporary login password (8+ chars).</summary>
        string GenerateTemporaryPassword();

        /// <summary>
        /// Admin-create path: set Identity temp password + MustChangePassword + store hash metadata.
        /// </summary>
        Task<string> IssueAsync(ApplicationUser user,string purpose,string? ipAddress,CancellationToken cancellationToken = default);

        /// <summary>Forgot-password: issue a 6-digit email OTP (does not change Identity password).</summary>
        Task<(string SessionId, string PlainOtp, DateTime ExpiresAtUtc)> IssueForgotPasswordOtpAsync(ApplicationUser user,string? ipAddress,CancellationToken cancellationToken = default);

        /// <summary>Forgot-password: resend a new 6-digit OTP for an existing session/email.</summary>
        Task<(string SessionId, string PlainOtp, DateTime ExpiresAtUtc)> ResendForgotPasswordOtpAsync(string email,string? sessionId,string? ipAddress,CancellationToken cancellationToken = default);

        /// <summary>Forgot-password: verify emailed OTP; marks session verified for password reset.</summary>
        Task VerifyForgotPasswordOtpAsync(string email,string? sessionId,string otp,CancellationToken cancellationToken = default);

        /// <summary>Ensure forgot-password session is verified and still valid before setting a new password.</summary>
        Task EnsureForgotPasswordVerifiedAsync(string email,string sessionId,CancellationToken cancellationToken = default);

        Task ConsumeAsync(ApplicationUser user, CancellationToken cancellationToken = default);

        Task ExpireAsync(ApplicationUser user, CancellationToken cancellationToken = default);

        /// <summary>True when entered value matches an active admin-create temporary password hash.</summary>
        Task<bool> MatchesAsync(ApplicationUser user,string plainPassword,CancellationToken cancellationToken = default);

        Task VerifyActiveAsync(ApplicationUser user, CancellationToken cancellationToken = default);

        Task VerifyCredentialAsync(ApplicationUser user,string plainPassword,CancellationToken cancellationToken = default);
    }
}
