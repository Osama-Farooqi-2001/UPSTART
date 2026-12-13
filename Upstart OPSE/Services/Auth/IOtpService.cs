namespace Upstart.Services.Auth
{
    /// <summary>
    /// Small helper for one-time passcodes (OTP).
    /// Create / verify / resend are kept as separate methods on purpose.
    /// </summary>
    public interface IOtpService
    {
        /// <summary>Make a brand-new 6-digit code.</summary>
        string CreateOtp();

        /// <summary>Turn the plain OTP into a hash before we store it.</summary>
        string HashOtp(string otp);

        /// <summary>Check if what the user typed matches the hash we saved.</summary>
        bool VerifyOtp(string enteredOtp, string storedHash);

        /// <summary>
        /// Create + hash + expiry in one go.
        /// Used by both "first send" and "resend".
        /// </summary>
        OtpTicket IssueOtp(int expiryMinutes);

        /// <summary>
        /// Same as IssueOtp — kept as its own method so "resend" reads clearly in callers.
        /// </summary>
        OtpTicket ResendOtp(int expiryMinutes);
    }

    /// <summary>Plain OTP + hash + when it stops working.</summary>
    public class OtpTicket
    {
        public string PlainOtp { get; set; } = string.Empty;
        public string OtpHash { get; set; } = string.Empty;
        public DateTime ExpiresAtUtc { get; set; }
    }
}
