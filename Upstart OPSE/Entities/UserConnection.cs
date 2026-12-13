using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Upstart.Constants;

namespace Upstart.Entities
{
    /// <summary>
    /// Normalized pair-based connection request / relationship.
    /// Favorites (PLATFORM_USER_BOOKMARKS) remain a separate one-way shortlist.
    /// </summary>
    [Table("PLATFORM_USER_CONNECTIONS")]
    public class UserConnection
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(450)]
        public string RequesterUserId { get; set; } = string.Empty;

        [Required]
        [MaxLength(450)]
        public string TargetUserId { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = ConnectionStatuses.Pending;

        [MaxLength(ConnectionLimits.IntroMessageMaxLength)]
        public string? IntroMessage { get; set; }

        public bool UnverifiedRiskAcknowledged { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? AcceptedAt { get; set; }

        public DateTime? DeclinedAt { get; set; }

        public DateTime? CancelledAt { get; set; }
    }
}
