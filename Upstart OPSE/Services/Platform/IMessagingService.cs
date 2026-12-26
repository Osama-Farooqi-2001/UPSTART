using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public interface IMessagingService
    {
        /// <summary>Ensures the permanent "upstart.support" system user and returns its id.</summary>
        Task<string> EnsureSupportUserAsync();
        /// <summary>Ensures the user's single pinned Upstart Support thread + one-time welcome message.</summary>
        Task SeedSupportInboxAsync(string newUserId);
        /// <summary>True when an Accepted connection exists between the two users (either direction).</summary>
        Task<bool> AreUsersConnectedAsync(string userIdA, string userIdB);
        Task<List<ConversationListItemDto>> GetConversationsAsync(string userId);
        Task<object> GetConversationAsync(string userId, int conversationId);
        Task<object> StartConversationAsync(string userId, StartConversationRequest request);
        Task<object> SendMessageAsync(string userId, int conversationId, SendMessageRequest request);
        Task MarkReadAsync(string userId, int conversationId);
        Task<int> GetUnreadCountAsync(string userId);
        Task ProcessUnreadEscalationsAsync(CancellationToken cancellationToken);
    }
}
