using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("PLATFORM_MESSAGES")]
    public class PlatformMessage
    {
        [Key]
        [Column("ID")]
        public int Id { get; set; }

        [Column("CONVERSATION_ID")]
        public int ConversationId { get; set; }

        [Column("SENDER_ID")]
        [MaxLength(450)]
        public string SenderId { get; set; } = string.Empty;

        [Column("CONTENT")]
        [MaxLength(4000)]
        public string Content { get; set; } = string.Empty;

        [Column("SENT_AT")]
        public DateTime SentAt { get; set; } = DateTime.UtcNow;

        [Column("IS_READ")]
        public bool IsRead { get; set; }

        [Column("READ_AT")]
        public DateTime? ReadAt { get; set; }

        [Column("ESCALATION_SENT_AT")]
        public DateTime? EscalationSentAt { get; set; }

        /// <summary>Pinned messages (e.g. the automatic Upstart Support welcome). Maps to PLATFORM_MESSAGES.IS_PINNED.</summary>
        [Column("IS_PINNED")]
        public bool IsPinned { get; set; }

        [ForeignKey(nameof(ConversationId))]
        public PlatformConversation? Conversation { get; set; }

        [NotMapped]
        public bool IsUnreadOverOneHour =>
            !IsRead && EscalationSentAt == null && DateTime.UtcNow - SentAt > TimeSpan.FromHours(1);
    }
}
