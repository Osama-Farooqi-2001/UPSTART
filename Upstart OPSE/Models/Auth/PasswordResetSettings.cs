namespace Upstart.Models.Auth
{
    public class PasswordResetSettings
    {
        /// <summary>Hard ceiling for OTP lifetime (server-enforced).</summary>
        public const int MaxOtpExpiryMinutes = 10;

        public int OtpExpiryMinutes { get; set; } = MaxOtpExpiryMinutes;
        public int ResetTokenExpiryMinutes { get; set; } = 15;
        public int MaxFailedAttempts { get; set; } = 5;
        public int MaxOtpRequestsPerHour { get; set; } = 5;

        /// <summary>Effective OTP lifetime: at least 1 minute, at most 10 minutes.</summary>
        public int GetOtpExpiryMinutes()
        {
            var minutes = OtpExpiryMinutes <= 0 ? MaxOtpExpiryMinutes : OtpExpiryMinutes;
            return Math.Clamp(minutes, 1, MaxOtpExpiryMinutes);
        }
    }
}
