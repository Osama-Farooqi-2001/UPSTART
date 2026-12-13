namespace Upstart.Models.Auth
{
    public class RegisterResult
    {
        public string UserId { get; set; } = string.Empty;
        public bool EmailSent { get; set; }
        public string PopupMessage { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }
}
