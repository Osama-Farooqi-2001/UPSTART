namespace Upstart.Models.Platform
{
    public class CreateInquiryRequest
    {
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Category { get; set; } = "General";
        public string? ToUserId { get; set; }
    }

    public class CreateQuoteInquiryRequest
    {
        public string ToUserId { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Category { get; set; } = "BulkQuote";
    }

    public class ReplyInquiryRequest
    {
        public string Message { get; set; } = string.Empty;
    }

    public class InquiryReplyDto
    {
        public int ReplyId { get; set; }
        public string FromUserId { get; set; } = string.Empty;
        public string FromName { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class InquiryListItemDto
    {
        public int InquiryId { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string FromUserId { get; set; } = string.Empty;
        public string FromName { get; set; } = string.Empty;
        public string? FromEmail { get; set; }
        public string? ToUserId { get; set; }
        public string? ToName { get; set; }
        public string? FromRole { get; set; }
        public string? ToRole { get; set; }
        public string Preview { get; set; } = string.Empty;
        public string LastMessage { get; set; } = string.Empty;
        public DateTime LastMessageAt { get; set; }
        public int ReplyCount { get; set; }
        public int UnreadCount { get; set; }
        public bool IsSupport { get; set; }
    }

    public class InquiryDetailDto : InquiryListItemDto
    {
        public string Message { get; set; } = string.Empty;
        public List<InquiryReplyDto> Replies { get; set; } = new();
    }
}
