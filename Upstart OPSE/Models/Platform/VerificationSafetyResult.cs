namespace Upstart.Models.Platform
{
    public class VerificationSafetyResult
    {
        public bool Allowed { get; set; }
        public string ReasonCode { get; set; } = string.Empty;
        public string VerificationStatus { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public bool IsVerified { get; set; }
        public bool IsRejected { get; set; }
    }
}
