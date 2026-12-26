using System.ComponentModel.DataAnnotations;
using Upstart.Constants;

namespace Upstart.Models.Platform
{
    public class CreateConnectionRequest
    {
        /// <summary>Preferred target id. Frontend may also send RecipientUserId.</summary>
        public string TargetUserId { get; set; } = string.Empty;

        /// <summary>Alias used by some frontend clients.</summary>
        public string? RecipientUserId { get; set; }

        [MaxLength(ConnectionLimits.IntroMessageMaxLength)]
        public string? IntroMessage { get; set; }

        /// <summary>Alias for IntroMessage.</summary>
        [MaxLength(ConnectionLimits.IntroMessageMaxLength)]
        public string? Message { get; set; }

        /// <summary>Alias for IntroMessage.</summary>
        [MaxLength(ConnectionLimits.IntroMessageMaxLength)]
        public string? Introduction { get; set; }

        public bool UnverifiedRiskAcknowledged { get; set; }

        /// <summary>Alias for UnverifiedRiskAcknowledged.</summary>
        public bool AcknowledgedUnverifiedRisk { get; set; }

        public string ResolveTargetUserId() =>
            !string.IsNullOrWhiteSpace(TargetUserId)
                ? TargetUserId.Trim()
                : (RecipientUserId ?? string.Empty).Trim();

        public string? ResolveIntroMessage() =>
            IntroMessage ?? Message ?? Introduction;

        public bool ResolveUnverifiedRiskAcknowledged() =>
            UnverifiedRiskAcknowledged || AcknowledgedUnverifiedRisk;
    }

    public class ConnectionUserSummaryDto
    {
        public string UserId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? UserName { get; set; }
        public string Role { get; set; } = string.Empty;
        public string? ProfilePicture { get; set; }
    }

    public class ConnectionDto
    {
        public int Id { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? IntroMessage { get; set; }
        public bool UnverifiedRiskAcknowledged { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public DateTime? AcceptedAt { get; set; }
        public DateTime? DeclinedAt { get; set; }
        public DateTime? CancelledAt { get; set; }
        public ConnectionUserSummaryDto? Requester { get; set; }
        public ConnectionUserSummaryDto? Target { get; set; }
        public ConnectionUserSummaryDto? OtherUser { get; set; }
    }

    public class ConnectionRequestListItemDto
    {
        public int ConnectionId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? UserName { get; set; }
        public string Role { get; set; } = string.Empty;
        public string? ProfilePicture { get; set; }
        public string? IntroMessage { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Status { get; set; } = ConnectionStatuses.Pending;
    }

    public class ConnectionStatusDto
    {
        public string OtherUserId { get; set; } = string.Empty;
        public string ConnectionStatus { get; set; } = ConnectionRelationshipStatuses.None;
        public int? ConnectionId { get; set; }
    }

    public class ConnectionStatusBatchRequest
    {
        public List<string> UserIds { get; set; } = new();
    }
}
