using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Helpers;
using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public class NotificationService : INotificationService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(AppDbContext context, ILogger<NotificationService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<List<NotificationListItemDto>> GetUserNotificationsAsync(string userId, bool unreadOnly)
        {
            var delivered = _context.UserNotifications.AsNoTracking().Where(n => n.UserId == userId);

            if (unreadOnly)
            {
                delivered = delivered.Where(n => !n.IsRead);
            }

            return await delivered
                .Join(
                    _context.PlatformNotifications.AsNoTracking(),
                    un => un.NotificationId,
                    n => n.Id,
                    (un, n) => new NotificationListItemDto
                    {
                        Id = un.Id,
                        NotificationId = n.Id,
                        Title = n.Title,
                        Message = n.Message,
                        Type = n.Type,
                        IsRead = un.IsRead,
                        ReadAt = un.ReadAt,
                        DeliveredAt = un.DeliveredAt,
                        CreatedAt = n.CreatedAt
                    })
                .OrderByDescending(n => n.DeliveredAt)
                .Take(200)
                .ToListAsync();
        }

        public Task<int> GetUnreadCountAsync(string userId) => _context.UserNotifications.CountAsync(n => n.UserId == userId && !n.IsRead);

        public async Task<NotificationListItemDto?> GetNotificationDetailAsync(string userId, int id)
        {
            // Callers send either the delivery row id or the platform notification id.
            return await _context.UserNotifications
                .AsNoTracking()
                .Where(un => un.UserId == userId && (un.Id == id || un.NotificationId == id))
                .Join(
                    _context.PlatformNotifications.AsNoTracking(),
                    un => un.NotificationId,
                    n => n.Id,
                    (un, n) => new NotificationListItemDto
                    {
                        Id = un.Id,
                        NotificationId = n.Id,
                        Title = n.Title,
                        Message = n.Message,
                        Type = n.Type,
                        IsRead = un.IsRead,
                        ReadAt = un.ReadAt,
                        DeliveredAt = un.DeliveredAt,
                        CreatedAt = n.CreatedAt
                    })
                .FirstOrDefaultAsync();
        }

        public async Task MarkAsReadAsync(string userId, int id)
        {
            var rows = await _context.UserNotifications
                .Where(un => un.UserId == userId && !un.IsRead && (un.Id == id || un.NotificationId == id))
                .ToListAsync();

            if (rows.Count == 0)
            {
                return;
            }

            foreach (var row in rows)
            {
                row.IsRead = true;
                row.ReadAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
        }

        public async Task<PlatformNotification> CreateAdminNotificationAsync(string adminUserId, CreateNotificationRequest request)
        {
            var targetRole = string.IsNullOrWhiteSpace(request.TargetRole) ? null : RoleNormalizer.Normalize(request.TargetRole);

            var notification = new PlatformNotification
            {
                Title = request.Title.Trim(),
                Message = request.Message.Trim(),
                Type = NotificationTypes.AdminBroadcast,
                TargetRole = targetRole,
                TargetUserId = string.IsNullOrWhiteSpace(request.TargetUserId) ? null : request.TargetUserId.Trim(),
                CreatedByUserId = adminUserId,
                CreatedAt = DateTime.UtcNow
            };

            _context.PlatformNotifications.Add(notification);
            await _context.SaveChangesAsync();

            var recipients = await ResolveRecipientsAsync(notification, request.TargetUserIds);
            await DeliverAsync(notification.Id, recipients);

            _logger.LogInformation(
                "Notification {NotificationId} delivered to {Count} user(s).", notification.Id, recipients.Count);

            return notification;
        }

        public async Task NotifyUsersAsync(
            IEnumerable<string> userIds,
            string title,
            string message,
            string createdByUserId,
            string type = "System")
        {
            var recipients = userIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct()
                .ToList();

            if (recipients.Count == 0)
            {
                return;
            }

            var notification = new PlatformNotification
            {
                Title = title.Trim(),
                Message = message.Trim(),
                Type = string.IsNullOrWhiteSpace(type) ? "System" : type.Trim(),
                CreatedByUserId = string.IsNullOrWhiteSpace(createdByUserId) ? recipients[0] : createdByUserId,
                CreatedAt = DateTime.UtcNow
            };

            _context.PlatformNotifications.Add(notification);
            await _context.SaveChangesAsync();
            await DeliverAsync(notification.Id, recipients);
        }

        public async Task SendProfileCompletionNotificationAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return;
            }

            var cutoff = DateTime.UtcNow.AddDays(-7);
            var alreadySent = await _context.UserNotifications
                .Where(un => un.UserId == userId)
                .Join(
                    _context.PlatformNotifications,
                    un => un.NotificationId,
                    n => n.Id,
                    (un, n) => n)
                .AnyAsync(n => n.Type == NotificationTypes.Profile && n.CreatedAt >= cutoff);

            if (alreadySent)
            {
                return;
            }

            var notification = new PlatformNotification
            {
                Title = "Welcome to Upstart",
                Message = "Complete your profile (bio, category, contact details and CNIC document) "
                          + "and submit it for verification to unlock the full platform.",
                Type = NotificationTypes.Profile,
                TargetUserId = userId,
                CreatedByUserId = userId,
                CreatedAt = DateTime.UtcNow
            };

            _context.PlatformNotifications.Add(notification);
            await _context.SaveChangesAsync();

            await DeliverAsync(notification.Id, new List<string> { userId });
        }

        private async Task<List<string>> ResolveRecipientsAsync(PlatformNotification notification, List<string>? explicitUserIds)
        {
            if (explicitUserIds is { Count: > 0 })
            {
                return explicitUserIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
            }

            if (!string.IsNullOrWhiteSpace(notification.TargetUserId))
            {
                return new List<string> { notification.TargetUserId };
            }

            if (!string.IsNullOrWhiteSpace(notification.TargetRole))
            {
                return await (
                    from p in _context.SetupPlatformMaster.AsNoTracking()
                    where p.RoleName == notification.TargetRole
                    join u in _context.Users.AsNoTracking() on p.UserId equals u.Id
                    where u.IsActive
                    select p.UserId
                ).ToListAsync();
            }

            return await _context.Users
                .AsNoTracking()
                .Where(u => u.IsActive)
                .Select(u => u.Id)
                .ToListAsync();
        }

        private async Task DeliverAsync(int notificationId, IReadOnlyCollection<string> userIds)
        {
            if (userIds.Count == 0)
            {
                return;
            }

            var existing = await _context.UserNotifications
                .Where(un => un.NotificationId == notificationId)
                .Select(un => un.UserId)
                .ToListAsync();

            var pending = userIds
                .Where(id => !string.IsNullOrWhiteSpace(id) && !existing.Contains(id))
                .Distinct()
                .Select(id => new UserNotification
                {
                    NotificationId = notificationId,
                    UserId = id,
                    IsRead = false,
                    DeliveredAt = DateTime.UtcNow
                })
                .ToList();

            if (pending.Count == 0)
            {
                return;
            }

            _context.UserNotifications.AddRange(pending);
            await _context.SaveChangesAsync();
        }
    }
}
