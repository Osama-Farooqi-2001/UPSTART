namespace Upstart.Models.Platform
{
    public class StoredProcedureActionResult
    {
        public bool? Success { get; set; }
        public string? Message { get; set; }
    }

    public class SendNotificationSpResult
    {
        public bool? Success { get; set; }
        public int? NotificationId { get; set; }
    }

    public class AdminDashboardStatsDto
    {
        public int ActiveUsers { get; set; }
        public int InactiveUsers { get; set; }
        public int PendingVerifications { get; set; }
        public int VerifiedProviders { get; set; }
        public int VerifiedUsers { get; set; }
        public int RejectedUsers { get; set; }
        public int UnverifiedUsers { get; set; }
        public int TotalBookings { get; set; }
        public int TotalUsers { get; set; }
        public int TotalBookmarks { get; set; }
        public int UnreadNotifications { get; set; }
        public int TotalNotifications { get; set; }
        public int TotalEntrepreneurs { get; set; }
        public int TotalMentors { get; set; }
        public int TotalVendors { get; set; }
        public int TotalMarketing { get; set; }
        public int TotalCouriers { get; set; }
    }

    public class MentorDashboardStatsDto
    {
        public int PendingBookings { get; set; }
        public int CompletedSessions { get; set; }
        public int MyServices { get; set; }
        public decimal? AverageRating { get; set; }
        public int? ReviewCount { get; set; }
    }

    public class ProviderDashboardStatsDto
    {
        public int ServiceListings { get; set; }
        public decimal? AverageRating { get; set; }
        public int? ReviewCount { get; set; }
        public int BookmarksReceived { get; set; }
    }

    public class MarketingDashboardStatsDto
    {
        public int ServiceListings { get; set; }
        public decimal? AverageRating { get; set; }
        public int? ReviewCount { get; set; }
        public int FavoritesReceived { get; set; }
    }

    public class EntrepreneurDashboardStatsDto
    {
        public int MyBookings { get; set; }
        public int FavoritesCount { get; set; }
        public int UnreadNotifications { get; set; }
        public int AvailableMentors { get; set; }
        public int AvailableVendors { get; set; }
    }

    public class UserReportDto
    {
        public int TotalUsers { get; set; }
        public int ActiveUsers { get; set; }
        public int InactiveUsers { get; set; }
        public int NewUsers { get; set; }
    }

    public class BookingReportRowDto
    {
        public string? Status { get; set; }
        public int? TotalBookings { get; set; }
    }

    public class ApproveVerificationRequest
    {
        public string UserId { get; set; } = string.Empty;
        public string? Notes { get; set; }
    }

    public class RejectVerificationRequest
    {
        public string UserId { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
    }

    public class PendingVerificationSpDto
    {
        public string UserId { get; set; } = string.Empty;
        public string? UserName { get; set; }
        public string? Email { get; set; }
        public string? RoleName { get; set; }
        public string? VerificationStatus { get; set; }
        public bool? IsProfileComplete { get; set; }
        public DateTime? CreatedDate { get; set; }
    }

    public class SearchProviderSpDto
    {
        public string UserId { get; set; } = string.Empty;
        public string? RoleName { get; set; }
        public string? VerificationStatus { get; set; }
        public decimal? AverageRating { get; set; }
        public int? ReviewCount { get; set; }
    }
}
