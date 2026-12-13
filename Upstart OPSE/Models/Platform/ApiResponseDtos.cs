namespace Upstart.Models.Platform
{
    public class MentorAvailabilityDto
    {
        public string MentorUserId { get; set; } = string.Empty;
        public int SlotMinutes { get; set; } = 45;
        public int MaxSlotsPerDay { get; set; } = 6;
        public string TimeZone { get; set; } = "PKT";
        public int UtcOffsetHours { get; set; } = 5;
        public IReadOnlyList<AvailabilitySlotDto> Slots { get; set; } = Array.Empty<AvailabilitySlotDto>();
        public bool UsingCustomTemplates { get; set; }
    }

    public class MentorWeeklyAvailabilityDto
    {
        public string MentorUserId { get; set; } = string.Empty;
        public List<string> DefaultSlotTimes { get; set; } = new();
        public List<MentorWeeklyDayDto> Days { get; set; } = new();
        public List<AvailabilitySlotDto> UpcomingOpenSlots { get; set; } = new();
    }

    public class MentorWeeklyDayDto
    {
        public int Weekday { get; set; }
        public string WeekdayName { get; set; } = string.Empty;
        public bool Enabled { get; set; }
        public List<string> Times { get; set; } = new();
    }

    public class SaveMentorWeeklyAvailabilityRequest
    {
        public List<MentorWeeklyDayDto> Days { get; set; } = new();
    }

    public class AvailabilitySlotDto
    {
        public DateTime StartUtc { get; set; }
        public DateTime EndUtc { get; set; }
        public string Label { get; set; } = string.Empty;
        public bool IsAvailable { get; set; } = true;

        /// <summary>Slot date in Pakistan Standard Time (yyyy-MM-dd).</summary>
        public string PktDate { get; set; } = string.Empty;

        /// <summary>Slot start/end in PKT (HH:mm).</summary>
        public string PktStart { get; set; } = string.Empty;
        public string PktEnd { get; set; } = string.Empty;
    }

    public class PublicPlatformStatsDto
    {
        public int TotalUsers { get; set; }
        public int Entrepreneurs { get; set; }
        public int Mentors { get; set; }
        public int Vendors { get; set; }
        public int VerifiedProviders { get; set; }
    }
}
