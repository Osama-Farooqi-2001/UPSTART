using Upstart.Models.Auth;

namespace Upstart.Services.Auth
{
    public interface IPasswordResetService
    {
        /// <summary>Email a 6-digit reset OTP (signup-style). Does not change the account password yet.</summary>
        Task<ForgotPasswordResult> SendResetOtpAsync(string email, string? ipAddress);

        /// <summary>Resend forgot-password OTP.</summary>
        Task<ForgotPasswordResult> ResendResetOtpAsync(string email, string? sessionId, string? ipAddress);

        /// <summary>Verify the emailed OTP; unlocks the reset-password step.</summary>
        Task<VerifyOtpResult> VerifyResetOtpAsync(string email, string? sessionId, string otp, string? ipAddress);

        /// <summary>Set a permanent password after OTP verification (sessionId required).</summary>
        Task ResetPasswordAfterOtpAsync(ResetPasswordRequest request, string? ipAddress);

        Task ChangePasswordAsync(ApplicationUser user, ChangePasswordRequest request, string? ipAddress);

        Task SetupPasswordAsync(ApplicationUser user, SetupPasswordRequest request, string? ipAddress);

        /// <summary>Legacy alias used by older call sites.</summary>
        Task<ForgotPasswordResult> SendTemporaryPasswordAsync(string email, string? ipAddress);
    }
}
