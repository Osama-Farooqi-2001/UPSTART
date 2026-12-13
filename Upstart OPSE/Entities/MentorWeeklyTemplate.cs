using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("PLATFORM_MENTOR_WEEKLY_TEMPLATES")]
    public class MentorWeeklyTemplate
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(450)]
        public string MentorId { get; set; } = string.Empty;

        /// <summary>0 = Sunday … 6 = Saturday (same as <see cref="DayOfWeek"/>).</summary>
        public byte Weekday { get; set; }

        [Required]
        [MaxLength(20)]
        public string SlotTime { get; set; } = string.Empty;

        public TimeSpan SlotTimeValue { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
