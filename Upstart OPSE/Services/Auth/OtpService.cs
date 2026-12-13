using System.Security.Cryptography;
using System.Text;

namespace Upstart.Services.Auth
{
    /// <summary>
    /// Basic OTP helpers — no database here, just create / hash / verify.
    /// Callers (signup, etc.) decide where to save the hash.
    /// </summary>
    public class OtpService : IOtpService
    {
        // ---------------------------------------------------------------
        // 1) CREATE — make a random 6-digit code (000000 – 999999)
        // ---------------------------------------------------------------
        public string CreateOtp()
        {
            // crypto-safe random, not Random.Next (which is weaker)
            return RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        }

        // ---------------------------------------------------------------
        // 2) HASH — we never store the plain OTP in the database
        // ---------------------------------------------------------------
        public string HashOtp(string otp)
        {
            var clean = (otp ?? string.Empty).Trim();
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(clean));
            return Convert.ToHexString(bytes);
        }

        // ---------------------------------------------------------------
        // 3) VERIFY — compare typed code against the saved hash
        // ---------------------------------------------------------------
        public bool VerifyOtp(string enteredOtp, string storedHash)
        {
            if (string.IsNullOrWhiteSpace(enteredOtp) || string.IsNullOrWhiteSpace(storedHash))
            {
                return false;
            }

            var enteredHash = HashOtp(enteredOtp);

            // fixed-time compare so attackers can't guess by timing
            var a = Encoding.UTF8.GetBytes(enteredHash);
            var b = Encoding.UTF8.GetBytes(storedHash);
            return a.Length == b.Length && CryptographicOperations.FixedTimeEquals(a, b);
        }

        // ---------------------------------------------------------------
        // 4) ISSUE — create + hash + expiry (first email send)
        // ---------------------------------------------------------------
        public OtpTicket IssueOtp(int expiryMinutes)
        {
            var plain = CreateOtp();
            // Hard ceiling: OTP may never live longer than 10 minutes.
            var minutes = Math.Clamp(expiryMinutes <= 0 ? 10 : expiryMinutes, 1, 10);

            return new OtpTicket
            {
                PlainOtp = plain,
                OtpHash = HashOtp(plain),
                ExpiresAtUtc = DateTime.UtcNow.AddMinutes(minutes)
            };
        }

        // ---------------------------------------------------------------
        // 5) RESEND — same as issue; separate method so call sites stay clear
        // ---------------------------------------------------------------
        public OtpTicket ResendOtp(int expiryMinutes)
        {
            // resend just means "issue a brand-new code"
            return IssueOtp(expiryMinutes);
        }
    }
}
