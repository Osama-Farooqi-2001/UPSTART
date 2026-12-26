using Upstart.Models.Platform;
namespace Upstart.Services.Platform
{
    public interface IConnectionService
    {
        Task<ConnectionDto> SendRequestAsync(string requesterUserId, CreateConnectionRequest request);
        Task<List<ConnectionRequestListItemDto>> GetIncomingPendingAsync(string userId);
        Task<List<ConnectionRequestListItemDto>> GetOutgoingPendingAsync(string userId);
        Task<List<ConnectionRequestListItemDto>> GetMyConnectionsAsync(string userId);
        Task<ConnectionDto> AcceptAsync(string actorUserId, int connectionId);
        Task<ConnectionDto> DeclineAsync(string actorUserId, int connectionId);
        Task<ConnectionDto> CancelAsync(string actorUserId, int connectionId);
        /// <summary>Ends an accepted connection. Either participant may do this.</summary>
        Task<ConnectionDto> RevokeAsync(string actorUserId, int connectionId);
        Task<ConnectionStatusDto> GetRelationshipStatusAsync(string actorUserId, string otherUserId);
        Task<List<ConnectionStatusDto>> GetRelationshipStatusesAsync(string actorUserId, IEnumerable<string> otherUserIds);
        Task<string> GetRelationshipStatusLabelAsync(string actorUserId, string otherUserId);
    }
}
