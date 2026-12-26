using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Helpers;
using Upstart.Models;
using Upstart.Models.Platform;
using Upstart.Services.Auth;
using Upstart.Services.Email;

namespace Upstart.Services.Platform
{
    public class ConnectionService : IConnectionService
    {
        private readonly AppDbContext _context;
        private readonly IRoleService _roleService;
        private readonly IVerificationStatusService _verificationStatus;
        private readonly IEmailService _emailService;
        private readonly ILogger<ConnectionService> _logger;

        public ConnectionService(AppDbContext context,IRoleService roleService,IVerificationStatusService verificationStatus,IEmailService emailService,ILogger<ConnectionService> logger)
        {
            _context = context;
            _roleService = roleService;
            _verificationStatus = verificationStatus;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<ConnectionDto> SendRequestAsync(string requesterUserId, CreateConnectionRequest request)
        {
            if (string.IsNullOrWhiteSpace(requesterUserId))
            {
                throw new InvalidOperationException("You must be signed in to send a connection request.");
            }

            request ??= new CreateConnectionRequest();
            var targetUserId = request.ResolveTargetUserId();
            if (targetUserId.Length == 0)
            {
                throw new InvalidOperationException("A target user is required.");
            }

            if (string.Equals(requesterUserId, targetUserId, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("You cannot connect with yourself.");
            }

            var intro = NormalizeIntro(request.ResolveIntroMessage());

            var unverifiedRiskAcknowledged = request.ResolveUnverifiedRiskAcknowledged();

            var requester = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == requesterUserId)?? throw new InvalidOperationException("Requester not found.");

            if (!requester.IsActive)
            {
                throw new InvalidOperationException("Your account is not eligible to send connection requests.");
            }

            var target = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == targetUserId)?? throw new InvalidOperationException("Target user not found.");

            if (!IsEligibleConnectionTarget(target))
            {
                throw new InvalidOperationException("This user is not eligible to receive connection requests.");
            }

            var requesterRole = await _roleService.GetUserRoleAsync(requesterUserId);

            var targetRole = await _roleService.GetUserRoleAsync(targetUserId);

            ValidateRelationshipRoles(requesterRole, targetRole);

            var existingAccepted = await FindPairConnectionAsync(requesterUserId, targetUserId, ConnectionStatuses.Accepted);

            if (existingAccepted != null)
            {
                return await MapConnectionAsync(existingAccepted, requesterUserId);
            }

            var existingPending = await FindPairConnectionAsync(requesterUserId, targetUserId, ConnectionStatuses.Pending);

            if (existingPending != null)
            {
                throw new InvalidOperationException("A pending connection request already exists for this pair.");
            }

            var effectivelyVerified = await _verificationStatus.IsEffectivelyVerifiedAsync(targetUserId);

            if (!effectivelyVerified && !unverifiedRiskAcknowledged)
            {
                throw new InvalidOperationException(
                    "This user is not verified. Acknowledge the unverified-risk warning before sending a connection request.");
            }

            var connection = new UserConnection
            {
                RequesterUserId = requesterUserId,
                TargetUserId = targetUserId,
                Status = ConnectionStatuses.Pending,
                IntroMessage = intro,
                UnverifiedRiskAcknowledged = !effectivelyVerified && unverifiedRiskAcknowledged,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.UserConnections.Add(connection);

            await _context.SaveChangesAsync();

            var requesterName = DisplayName(requester);

            var targetName = DisplayName(target);

            await NotifyAsync(targetUserId,requesterUserId,"New connection request",$"{requesterName} sent you a connection request.");

            await TryEmailAsync(target.Email,() => _emailService.SendConnectionRequestEmailAsync(target.Email!,targetName,requesterName,intro));

            return await MapConnectionAsync(connection, requesterUserId);
        }

        public async Task<List<ConnectionRequestListItemDto>> GetIncomingPendingAsync(string userId)
        {
            var rows = await (
                from c in _context.UserConnections.AsNoTracking()
                where c.TargetUserId == userId && c.Status == ConnectionStatuses.Pending
                join u in _context.Users.AsNoTracking() on c.RequesterUserId equals u.Id
                join p in _context.SetupPlatformMaster.AsNoTracking() on c.RequesterUserId equals p.UserId into platforms
                from p in platforms.DefaultIfEmpty()
                join prof in _context.UserProfiles.AsNoTracking() on c.RequesterUserId equals prof.UserId into profiles
                from prof in profiles.DefaultIfEmpty()
                orderby c.CreatedAt descending
                select new { Connection = c, User = u, Platform = p, Profile = prof })
                .ToListAsync();

            return rows.Select(r => new ConnectionRequestListItemDto
            {
                ConnectionId = r.Connection.Id,
                UserId = r.User.Id,
                FullName = DisplayName(r.User),
                UserName = r.User.UserName,
                Role = RoleNormalizer.Normalize(r.Platform?.RoleName ?? string.Empty),
                ProfilePicture = r.Profile?.ProfileImageUrl,
                IntroMessage = r.Connection.IntroMessage,
                CreatedAt = r.Connection.CreatedAt,
                Status = r.Connection.Status
            }).ToList();
        }

        public async Task<List<ConnectionRequestListItemDto>> GetOutgoingPendingAsync(string userId)
        {
            var rows = await (
                from c in _context.UserConnections.AsNoTracking()
                where c.RequesterUserId == userId && c.Status == ConnectionStatuses.Pending
                join u in _context.Users.AsNoTracking() on c.TargetUserId equals u.Id
                join p in _context.SetupPlatformMaster.AsNoTracking() on c.TargetUserId equals p.UserId into platforms
                from p in platforms.DefaultIfEmpty()
                join prof in _context.UserProfiles.AsNoTracking() on c.TargetUserId equals prof.UserId into profiles
                from prof in profiles.DefaultIfEmpty()
                orderby c.CreatedAt descending
                select new { Connection = c, User = u, Platform = p, Profile = prof })
                .ToListAsync();

            return rows.Select(r => new ConnectionRequestListItemDto
            {
                ConnectionId = r.Connection.Id,
                UserId = r.User.Id,
                FullName = DisplayName(r.User),
                UserName = r.User.UserName,
                Role = RoleNormalizer.Normalize(r.Platform?.RoleName ?? string.Empty),
                ProfilePicture = r.Profile?.ProfileImageUrl,
                IntroMessage = r.Connection.IntroMessage,
                CreatedAt = r.Connection.CreatedAt,
                Status = r.Connection.Status
            }).ToList();
        }

        public async Task<List<ConnectionRequestListItemDto>> GetMyConnectionsAsync(string userId)
        {
            var rows = await (
                from c in _context.UserConnections.AsNoTracking()
                where c.Status == ConnectionStatuses.Accepted
                      && (c.RequesterUserId == userId || c.TargetUserId == userId)
                select c)
                .ToListAsync();

            var otherIds = rows
                .Select(c => c.RequesterUserId == userId ? c.TargetUserId : c.RequesterUserId)
                .Distinct()
                .ToList();

            var users = await _context.Users.AsNoTracking()
                .Where(u => otherIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id);

            var platforms = await _context.SetupPlatformMaster.AsNoTracking()
                .Where(p => otherIds.Contains(p.UserId))
                .ToDictionaryAsync(p => p.UserId);

            var profiles = await _context.UserProfiles.AsNoTracking()
                .Where(p => otherIds.Contains(p.UserId))
                .ToDictionaryAsync(p => p.UserId);

            return rows
                .OrderByDescending(c => c.AcceptedAt ?? c.UpdatedAt)
                .Select(c =>
                {
                    var otherId = c.RequesterUserId == userId ? c.TargetUserId : c.RequesterUserId;
                    users.TryGetValue(otherId, out var user);
                    platforms.TryGetValue(otherId, out var platform);
                    profiles.TryGetValue(otherId, out var profile);

                    return new ConnectionRequestListItemDto
                    {
                        ConnectionId = c.Id,
                        UserId = otherId,
                        FullName = user == null ? string.Empty : DisplayName(user),
                        UserName = user?.UserName,
                        Role = RoleNormalizer.Normalize(platform?.RoleName ?? string.Empty),
                        ProfilePicture = profile?.ProfileImageUrl,
                        IntroMessage = c.IntroMessage,
                        CreatedAt = c.AcceptedAt ?? c.CreatedAt,
                        Status = c.Status
                    };
                })
                .Where(x => !string.IsNullOrWhiteSpace(x.UserId))
                .ToList();
        }

        public async Task<ConnectionDto> AcceptAsync(string actorUserId, int connectionId)
        {
            var connection = await LoadMutableAsync(connectionId);
            
            EnsurePending(connection);

            if (!string.Equals(connection.TargetUserId, actorUserId, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("Only the recipient can accept this connection request.");
            }

            var requesterRole = await _roleService.GetUserRoleAsync(connection.RequesterUserId);

            
            var targetRole = await _roleService.GetUserRoleAsync(connection.TargetUserId);
            
            ValidateRelationshipRoles(requesterRole, targetRole);

            
            var now = DateTime.UtcNow;
            
            connection.Status = ConnectionStatuses.Accepted;
            
            connection.AcceptedAt = now;
            
            connection.UpdatedAt = now;
            
            await _context.SaveChangesAsync();

            var actor = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == actorUserId);
            
            var requester = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == connection.RequesterUserId);

            var accepterName = actor == null ? "A user" : DisplayName(actor);
            
            var requesterName = requester == null ? "there" : DisplayName(requester);

            await NotifyAsync(connection.RequesterUserId,actorUserId,"Connection accepted",$"{accepterName} accepted your connection request.");

            if (requester != null)
            {
                await TryEmailAsync(
                    requester.Email,
                    () => _emailService.SendConnectionAcceptedEmailAsync(
                        requester.Email!,
                        requesterName,
                        accepterName));
            }

            return await MapConnectionAsync(connection, actorUserId);
        }

        public async Task<ConnectionDto> DeclineAsync(string actorUserId, int connectionId)
        {
            var connection = await LoadMutableAsync(connectionId);

            EnsurePending(connection);

            if (!string.Equals(connection.TargetUserId, actorUserId, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("Only the recipient can decline this connection request.");
            }

            var now = DateTime.UtcNow;

            connection.Status = ConnectionStatuses.Declined;

            connection.DeclinedAt = now;

            connection.UpdatedAt = now;

            await _context.SaveChangesAsync();

            // LinkedIn-style: decline is silent — no in-app notification and no email.
            // Requester sees Connect again on the public profile.

            return await MapConnectionAsync(connection, actorUserId);
        }

        public async Task<ConnectionDto> CancelAsync(string actorUserId, int connectionId)
        {
            var connection = await LoadMutableAsync(connectionId);

            EnsurePending(connection);

            if (!string.Equals(connection.RequesterUserId, actorUserId, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("Only the requester can cancel this connection request.");
            }

            var now = DateTime.UtcNow;

            connection.Status = ConnectionStatuses.Cancelled;

            connection.CancelledAt = now;

            connection.UpdatedAt = now;

            await _context.SaveChangesAsync();

            return await MapConnectionAsync(connection, actorUserId);
        }

        public async Task<ConnectionDto> RevokeAsync(string actorUserId, int connectionId)
        {
            var connection = await LoadMutableAsync(connectionId);

            // Check membership first so outsiders cannot learn a connection's state.
            if (!string.Equals(connection.RequesterUserId, actorUserId, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(connection.TargetUserId, actorUserId, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("Only a connection participant can revoke it.");
            }

            if (!string.Equals(connection.Status, ConnectionStatuses.Accepted, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Only an accepted connection can be revoked.");
            }

            var now = DateTime.UtcNow;
            connection.Status = ConnectionStatuses.Cancelled;
            connection.CancelledAt = now;
            connection.UpdatedAt = now;

            await _context.SaveChangesAsync();

            return await MapConnectionAsync(connection, actorUserId);
        }

        public async Task<List<ConnectionStatusDto>> GetRelationshipStatusesAsync(string actorUserId, IEnumerable<string> otherUserIds)
        {
            var ids = otherUserIds
                .Select(id => (id ?? string.Empty).Trim())
                .Where(id => id.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var rows = await _context.UserConnections.AsNoTracking()
                .Where(c =>
                    (c.RequesterUserId == actorUserId && ids.Contains(c.TargetUserId))
                    || (c.TargetUserId == actorUserId && ids.Contains(c.RequesterUserId)))
                .OrderByDescending(c => c.UpdatedAt).ThenByDescending(c => c.Id)
                .ToListAsync();

            // Rows are newest first, so the first one seen per peer is the current relationship.
            var latestByPeer = new Dictionary<string, UserConnection>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in rows)
            {
                var peerId = string.Equals(row.RequesterUserId, actorUserId, StringComparison.OrdinalIgnoreCase)
                    ? row.TargetUserId
                    : row.RequesterUserId;
                latestByPeer.TryAdd(peerId, row);
            }

            return ids.Select(id =>
            {
                var connection = latestByPeer.GetValueOrDefault(id);
                return new ConnectionStatusDto
                {
                    OtherUserId = id,
                    ConnectionStatus = ToRelationshipLabel(connection, actorUserId),
                    ConnectionId = connection?.Id
                };
            }).ToList();
        }

        public async Task<ConnectionStatusDto> GetRelationshipStatusAsync(string actorUserId, string otherUserId)
        {
            var other = (otherUserId ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(actorUserId) || other.Length == 0)
            {
                return new ConnectionStatusDto
                {
                    OtherUserId = other,
                    ConnectionStatus = ConnectionRelationshipStatuses.None
                };
            }

            var connection = await FindLatestPairConnectionAsync(actorUserId, other);

            var label = ToRelationshipLabel(connection, actorUserId);

            return new ConnectionStatusDto
            {
                OtherUserId = other,
                ConnectionStatus = label,
                ConnectionId = connection?.Id
            };
        }

        public async Task<string> GetRelationshipStatusLabelAsync(string actorUserId, string otherUserId)
        {
            var status = await GetRelationshipStatusAsync(actorUserId, otherUserId);

            return status.ConnectionStatus;
        }

        private static void ValidateRelationshipRoles(string requesterRole, string targetRole)
        {
            var requester = RoleNormalizer.Normalize(requesterRole);

            var target = RoleNormalizer.Normalize(targetRole);

            if (requester != AppRoles.Entrepreneur)
            {
                throw new InvalidOperationException("Only entrepreneurs can send connection requests.");
            }

            if (target == AppRoles.Entrepreneur)
            {
                throw new InvalidOperationException("Entrepreneurs cannot connect with other entrepreneurs.");
            }

            if (!ServiceProviderRoles.All.Contains(target))
            {
                throw new InvalidOperationException("Connection requests may only be sent to mentors, vendors, marketing, or courier users.");
            }
        }

        private static bool IsEligibleConnectionTarget(ApplicationUser target)
        {
            if (!target.IsActive)
            {
                return false;
            }

            return true;
        }

        private static string? NormalizeIntro(string? introMessage)
        {
            if (string.IsNullOrWhiteSpace(introMessage))
            {
                return null;
            }

            var trimmed = introMessage.Trim();
            if (trimmed.Length > ConnectionLimits.IntroMessageMaxLength)
            {
                throw new InvalidOperationException($"Intro message cannot exceed {ConnectionLimits.IntroMessageMaxLength} characters.");
            }

            return trimmed;
        }

        private async Task<UserConnection> LoadMutableAsync(int connectionId)
        {
            return await _context.UserConnections.FirstOrDefaultAsync(c => c.Id == connectionId)?? throw new InvalidOperationException("Connection request not found.");
        }

        private static void EnsurePending(UserConnection connection)
        {
            if (!string.Equals(connection.Status, ConnectionStatuses.Pending, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Only pending connection requests can be updated.");
            }
        }

        private Task<UserConnection?> FindPairConnectionAsync(string userA, string userB, string status) =>
            _context.UserConnections
                .FirstOrDefaultAsync(c =>
                    c.Status == status
                    && ((c.RequesterUserId == userA && c.TargetUserId == userB)
                        || (c.RequesterUserId == userB && c.TargetUserId == userA)));

        private async Task<UserConnection?> FindLatestPairConnectionAsync(string userA, string userB)
        {
            return await _context.UserConnections.AsNoTracking()
                .Where(c =>
                    (c.RequesterUserId == userA && c.TargetUserId == userB)
                    || (c.RequesterUserId == userB && c.TargetUserId == userA))
                .OrderByDescending(c => c.UpdatedAt).ThenByDescending(c => c.Id).FirstOrDefaultAsync();
        }

        private static string ToRelationshipLabel(UserConnection? connection, string actorUserId)
        {
            if (connection == null)
            {
                return ConnectionRelationshipStatuses.None;
            }

            if (string.Equals(connection.Status, ConnectionStatuses.Accepted, StringComparison.OrdinalIgnoreCase))
            {
                return ConnectionRelationshipStatuses.Connected;
            }

            if (string.Equals(connection.Status, ConnectionStatuses.Pending, StringComparison.OrdinalIgnoreCase))
            {
                return string.Equals(connection.RequesterUserId, actorUserId, StringComparison.OrdinalIgnoreCase)
                    ? ConnectionRelationshipStatuses.PendingOutgoing
                    : ConnectionRelationshipStatuses.PendingIncoming;
            }

            // Declined / cancelled → treat as None so Connect is available again.
            return ConnectionRelationshipStatuses.None;
        }

        private async Task<ConnectionDto> MapConnectionAsync(UserConnection connection, string viewerUserId)
        {
            var requester = await BuildUserSummaryAsync(connection.RequesterUserId);

            var target = await BuildUserSummaryAsync(connection.TargetUserId);
            
            var other = string.Equals(connection.RequesterUserId, viewerUserId, StringComparison.OrdinalIgnoreCase) ? target : requester;

            return new ConnectionDto
            {
                Id = connection.Id,
                Status = connection.Status,
                IntroMessage = connection.IntroMessage,
                UnverifiedRiskAcknowledged = connection.UnverifiedRiskAcknowledged,
                CreatedAt = connection.CreatedAt,
                UpdatedAt = connection.UpdatedAt,
                AcceptedAt = connection.AcceptedAt,
                DeclinedAt = connection.DeclinedAt,
                CancelledAt = connection.CancelledAt,
                Requester = requester,
                Target = target,
                OtherUser = other
            };
        }

        private async Task<ConnectionUserSummaryDto?> BuildUserSummaryAsync(string userId)
        {
            var row = await (
                from u in _context.Users.AsNoTracking()
                where u.Id == userId
                join p in _context.SetupPlatformMaster.AsNoTracking() on u.Id equals p.UserId into platforms
                from p in platforms.DefaultIfEmpty()
                join prof in _context.UserProfiles.AsNoTracking() on u.Id equals prof.UserId into profiles
                from prof in profiles.DefaultIfEmpty()
                select new { User = u, Platform = p, Profile = prof })
                .FirstOrDefaultAsync();

            if (row?.User == null)
            {
                return null;
            }

            return new ConnectionUserSummaryDto
            {
                UserId = row.User.Id,
                FullName = DisplayName(row.User),
                UserName = row.User.UserName,
                Role = RoleNormalizer.Normalize(row.Platform?.RoleName ?? string.Empty),
                ProfilePicture = row.Profile?.ProfileImageUrl
            };
        }

        private async Task NotifyAsync(string recipientUserId, string createdByUserId, string title, string message)
        {
            try
            {
                var notification = new PlatformNotification
                {
                    Title = title,
                    Message = message,
                    Type = NotificationTypes.Connection,
                    TargetUserId = recipientUserId,
                    CreatedByUserId = createdByUserId,
                    CreatedAt = DateTime.UtcNow
                };

                _context.PlatformNotifications.Add(notification);

                await _context.SaveChangesAsync();

                _context.UserNotifications.Add(new UserNotification
                {
                    NotificationId = notification.Id,
                    UserId = recipientUserId,
                    DeliveredAt = DateTime.UtcNow
                });

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,"Could not send connection notification to {RecipientUserId}.",recipientUserId);
            }
        }

        private async Task TryEmailAsync(string? toEmail, Func<Task<bool>> send)
        {
            if (string.IsNullOrWhiteSpace(toEmail))
            {
                _logger.LogWarning("Skipping connection email: recipient has no email address.");

                return;
            }

            try
            {
                await send();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not send connection email to {Email}.", toEmail);
            }
        }

        private static string DisplayName(ApplicationUser user)
        {
            var name = string.Join(' ', new[] { user.FirstName, user.LastName }.Where(part => !string.IsNullOrWhiteSpace(part)));

            return name.Length == 0 ? user.UserName ?? user.Email ?? string.Empty : name;
        }
    }
}
