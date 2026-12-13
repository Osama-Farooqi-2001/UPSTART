using System.ComponentModel.DataAnnotations;

namespace Upstart.Models.Platform
{
    public class SetUserActiveRequest
    {
        [Required]
        public bool IsActive { get; set; }
    }
}
