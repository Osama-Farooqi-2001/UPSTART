using System.ComponentModel.DataAnnotations;

namespace Upstart.Models.Email
{
    public class PlatformNotificationRequest
    {
        [Required, EmailAddress]
        public string ToEmail { get; set; } = string.Empty;

        [Required]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Message { get; set; } = string.Empty;
    }

    public class ProfileStatusEmailRequest
    {
        [Required, EmailAddress]
        public string ToEmail { get; set; } = string.Empty;

        [Required]
        public string UserName { get; set; } = string.Empty;

        public string? Reason { get; set; }
    }

    public class ItemApprovalEmailRequest
    {
        [Required, EmailAddress]
        public string ToEmail { get; set; } = string.Empty;

        [Required]
        public string UserName { get; set; } = string.Empty;

        [Required]
        public string ItemName { get; set; } = string.Empty;

        public bool IsApproved { get; set; }

        public string? Reason { get; set; }
    }

    public class PaymentStatusEmailRequest
    {
        [Required, EmailAddress]
        public string ToEmail { get; set; } = string.Empty;

        [Required]
        public string UserName { get; set; } = string.Empty;

        [Required]
        public string Reference { get; set; } = string.Empty;

        [Required]
        public decimal Amount { get; set; }

        public bool IsApproved { get; set; }

        public string? Reason { get; set; }
    }
}
