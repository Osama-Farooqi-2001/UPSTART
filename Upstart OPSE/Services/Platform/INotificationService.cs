using Upstart.Entities;
using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public interface INotificationService
    {
        Task<List<NotificationListItemDto>> GetUserNotificationsAsync(string userId, bool unreadOnly);

        Task<int> GetUnreadCountAsync(string userId);

        Task<NotificationListItemDto?> GetNotificationDetailAsync(string userId, int id);

        Task MarkAsReadAsync(string userId, int id);

        Task<PlatformNotification> CreateAdminNotificationAsync(string adminUserId, CreateNotificationRequest request);

        Task SendProfileCompletionNotificationAsync(string userId);

        /// <summary>System / workflow notification to specific users (orders, messages, payments).</summary>
        Task NotifyUsersAsync(IEnumerable<string> userIds,string title,string message,string createdByUserId,string type = "System");
    }
}
