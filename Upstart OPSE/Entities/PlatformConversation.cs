using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("PLATFORM_CONVERSATIONS")]
    public class PlatformConversation
    {
        [Key]
        [Column("ID")]
        public int Id { get; set; }

        [Column("PARTICIPANT_A_ID")]
        [MaxLength(450)]
        public string ParticipantAId { get; set; } = string.Empty;

        [Column("PARTICIPANT_B_ID")]
        [MaxLength(450)]
        public string ParticipantBId { get; set; } = string.Empty;

        [Column("CREATED_AT")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Column("LAST_MESSAGE_AT")]
        public DateTime? LastMessageAt { get; set; }

        [Column("IS_SUPPORT_THREAD")]
        public bool IsSupportThread { get; set; }

        [Column("IS_PINNED")]
        public bool IsPinned { get; set; }

        [Column("TITLE")]
        [MaxLength(200)]
        public string? Title { get; set; }

        public ICollection<PlatformMessage> Messages { get; set; } = new List<PlatformMessage>();
    }
}
