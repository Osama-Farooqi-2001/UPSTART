using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Upstart.Models.Auth
{
    public class LoginModel
    {
        [Required]
        [JsonPropertyName("username")]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }
}
