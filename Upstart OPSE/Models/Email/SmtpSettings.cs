namespace Upstart.Models.Email
{
    public class SmtpSettings
    {
        public string Server { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public string SenderName { get; set; } = "Upstart";
        public string SenderEmail { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        /// <summary>Per-operation SMTP timeout in milliseconds (connect/auth/send).</summary>
        public int TimeoutMs { get; set; } = 20000;

        /// <summary>Total send attempts including the first try.</summary>
        public int MaxAttempts { get; set; } = 3;

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(Server)
            && Port > 0
            && !string.IsNullOrWhiteSpace(SenderEmail)
            && !string.IsNullOrWhiteSpace(Username)
            && !string.IsNullOrWhiteSpace(Password);
    }
}
