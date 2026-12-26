using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Models;
using Upstart.Models.Auth;
using Upstart.Models.Platform;
using Upstart.Services.Email;

namespace Upstart.Services.Platform
{
    /// <summary>Constants for the permanent "Upstart Support" system account and its welcome message.</summary>
    public static class SupportAccount
    {
        public const string UserName = "upstart.support";
        public const string Email = "support@upstart.local";
        public const string FirstName = "Upstart";
        public const string LastName = "Support";
        public const string ThreadTitle = "Upstart Support";

        public const string WelcomeMessage = "Welcome to Upstart! Please contact us whenever you need support. We're always here to help you.";

        public const string ColdMessageLimitMessage = "You can only send one message until your connection request is accepted. " + "Please wait for the other user to accept your connection before sending more messages.";
    }

    public class MessagingService : IMessagingService
    {
        // Serialises first-time provisioning of the support account and welcome messages inside this process.
        private static readonly SemaphoreSlim SupportUserLock = new(1, 1);
        private static readonly SemaphoreSlim SeedLock = new(1, 1);

        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly INotificationService _notifications;
        private readonly IEmailService _email;
        private readonly SuperAdminSettings _superAdmin;
        private readonly ILogger<MessagingService> _logger;

        public MessagingService(AppDbContext context, UserManager<ApplicationUser> userManager, INotificationService notifications, IEmailService email, IOptions<SuperAdminSettings> superAdmin, ILogger<MessagingService> logger)
        {
            _context = context;
            _userManager = userManager;
            _notifications = notifications;
            _email = email;
            _superAdmin = superAdmin.Value;
            _logger = logger;
        }

        // ------------------------------------------------------------------
        // Support account + seeding
        // ------------------------------------------------------------------

        /// <summary>
        /// Returns the id of the permanent "upstart.support" Identity user, creating it (and its
        /// Admin platform role row) on first use. The account has no password and is locked out of sign-in.
        /// </summary>
        public async Task<string> EnsureSupportUserAsync()
        {
            var existing = await _context.Users.AsNoTracking()
                .Where(u => u.UserName == SupportAccount.UserName)
                .Select(u => u.Id)
                .FirstOrDefaultAsync();

            if (existing != null
                && await _context.SetupPlatformMaster.AsNoTracking().AnyAsync(p => p.UserId == existing))
            {
                return existing;
            }

            await SupportUserLock.WaitAsync();
            try
            {
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.UserName == SupportAccount.UserName);

                if (user == null)
                {
                    user = new ApplicationUser
                    {
                        Id = Guid.NewGuid().ToString(),
                        UserName = SupportAccount.UserName,
                        Email = SupportAccount.Email,
                        EmailConfirmed = true,
                        FirstName = SupportAccount.FirstName,
                        LastName = SupportAccount.LastName,
                        CNIC = "00000-0000000-0",
                        DateOfBirth = new DateTime(2020, 1, 1),
                        CreatedDate = DateTime.UtcNow,
                        CreatedBy = "SYSTEM",
                        IsActive = true,
                        IsVerified = true,
                        VerifiedDate = DateTime.UtcNow,
                        VerifiedBy = "SYSTEM",
                        IsSuperAdmin = false,
                        // System account: no password is ever set and sign-in is permanently locked.
                        LockoutEnabled = true,
                        LockoutEnd = new DateTimeOffset(2999, 12, 31, 0, 0, 0, TimeSpan.Zero)
                    };

                    var created = await _userManager.CreateAsync(user);
                    if (!created.Succeeded)
                    {
                        throw new InvalidOperationException(
                            "Unable to create the Upstart Support account: "
                            + string.Join("; ", created.Errors.Select(e => e.Description)));
                    }

                    _logger.LogInformation("Created Upstart Support system account {UserId}.", user.Id);
                }

                var adminRoleId = await _context.Roles.AsNoTracking()
                    .Where(r => r.NormalizedName == AppRoles.Admin.ToUpperInvariant())
                    .Select(r => r.Id)
                    .FirstOrDefaultAsync();

                if (!await _context.SetupPlatformMaster.AnyAsync(p => p.UserId == user.Id))
                {
                    _context.SetupPlatformMaster.Add(new SetupPlatformMaster
                    {
                        UserId = user.Id,
                        UserName = user.UserName ?? SupportAccount.UserName,
                        RoleId = adminRoleId ?? string.Empty,
                        RoleName = AppRoles.Admin,
                        IsRejected = false,
                        CreatedDate = DateTime.UtcNow,
                        CreatedBy = "SYSTEM",
                        ConcurrencyStamp = Guid.NewGuid().ToString("N")
                    });
                    await _context.SaveChangesAsync();
                }

                if (adminRoleId != null)
                {
                    try
                    {
                        if (!await _userManager.IsInRoleAsync(user, AppRoles.Admin))
                        {
                            await _userManager.AddToRoleAsync(user, AppRoles.Admin);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Could not add Upstart Support to the Admin Identity role.");
                    }
                }

                return user.Id;
            }
            finally
            {
                SupportUserLock.Release();
            }
        }

        /// <summary>
        /// Ensures the user has exactly one pinned "Upstart Support" thread with the support account and
        /// that the welcome message has been inserted once. No conversations are seeded with human admins.
        /// </summary>
        public async Task SeedSupportInboxAsync(string newUserId)
        {
            if (string.IsNullOrWhiteSpace(newUserId))
            {
                return;
            }

            var supportId = await EnsureSupportUserAsync();
            if (newUserId == supportId)
            {
                return;
            }

            await SeedLock.WaitAsync();
            try
            {
                await EnsureSupportConversationAsync(newUserId, supportId);
                await CollapseDuplicateSupportThreadsAsync(newUserId, supportId);
            }
            finally
            {
                SeedLock.Release();
            }
        }

        public async Task<bool> AreUsersConnectedAsync(string userIdA, string userIdB)
        {
            if (string.IsNullOrWhiteSpace(userIdA) || string.IsNullOrWhiteSpace(userIdB))
            {
                return false;
            }

            return await _context.UserConnections.AsNoTracking().AnyAsync(c =>
                c.Status == ConnectionStatuses.Accepted
                && ((c.RequesterUserId == userIdA && c.TargetUserId == userIdB)
                    || (c.RequesterUserId == userIdB && c.TargetUserId == userIdA)));
        }

        // ------------------------------------------------------------------
        // Queries
        // ------------------------------------------------------------------

        public async Task<List<ConversationListItemDto>> GetConversationsAsync(string userId)
        {
            var supportId = await EnsureSupportUserAsync();
            var isSupportAccount = userId == supportId;

            if (!isSupportAccount)
            {
                await SeedSupportInboxAsync(userId);
            }

            var isStaff = isSupportAccount || await IsStaffAsync(userId);
            // Human admins can also work the support account's inbox (they reply as Upstart Support).
            var includeSupportInbox = isStaff && !isSupportAccount;

            var conversations = await _context.PlatformConversations
                .AsNoTracking()
                .Where(c =>
                    (c.ParticipantAId == userId || c.ParticipantBId == userId
                        || (includeSupportInbox && (c.ParticipantAId == supportId || c.ParticipantBId == supportId)))
                    && (c.LastMessageAt != null
                        // Own support thread is always listed (welcome message) for non-staff users.
                        || ((c.ParticipantAId == supportId || c.ParticipantBId == supportId)
                            && (c.ParticipantAId == userId || c.ParticipantBId == userId))))
                .ToListAsync();

            var viewerByConversation = conversations.ToDictionary(
                c => c.Id,
                c => (c.ParticipantAId == userId || c.ParticipantBId == userId) ? userId : supportId);

            var otherIds = conversations
                .Select(c =>
                {
                    var viewer = viewerByConversation[c.Id];
                    return c.ParticipantAId == viewer ? c.ParticipantBId : c.ParticipantAId;
                })
                .Distinct()
                .ToList();

            var users = await _context.Users.AsNoTracking()
                .Where(u => otherIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id);

            var roles = await _context.SetupPlatformMaster.AsNoTracking()
                .Where(p => otherIds.Contains(p.UserId))
                .ToDictionaryAsync(p => p.UserId, p => p.RoleName);

            var conversationIds = conversations.Select(c => c.Id).ToList();
            var messages = await _context.PlatformMessages.AsNoTracking()
                .Where(m => conversationIds.Contains(m.ConversationId))
                .ToListAsync();

            var messagesByConversation = messages
                .GroupBy(m => m.ConversationId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(m => m.SentAt).ToList());

            var rows = new List<(ConversationListItemDto Dto, DateTime SortAt)>();

            foreach (var c in conversations)
            {
                var viewer = viewerByConversation[c.Id];
                var viewingAsSupport = viewer == supportId;
                var otherId = c.ParticipantAId == viewer ? c.ParticipantBId : c.ParticipantAId;
                users.TryGetValue(otherId, out var other);
                roles.TryGetValue(otherId, out var role);

                messagesByConversation.TryGetValue(c.Id, out var thread);
                thread ??= new List<PlatformMessage>();

                // Admin / support inboxes only show threads with real (non-welcome) activity.
                if (isStaff)
                {
                    var hasRealActivity = c.LastMessageAt != null
                        && thread.Any(m => !IsWelcome(m, supportId));
                    if (!hasRealActivity)
                    {
                        continue;
                    }
                }

                var unread = thread.Count(m => !m.IsRead && m.SenderId != viewer);

                var hasOverHour = thread.Any(m => !m.IsRead && m.SenderId != viewer && DateTime.UtcNow - m.SentAt > TimeSpan.FromHours(1));

                var peerIsSupportAccount = !viewingAsSupport && otherId == supportId;
                string display;
                if (peerIsSupportAccount)
                {
                    display = SupportAccount.ThreadTitle;
                }
                else
                {
                    display = other == null ? otherId : $"{other.FirstName} {other.LastName}".Trim();
                    if (string.IsNullOrWhiteSpace(display))
                    {
                        display = other?.UserName ?? otherId;
                    }
                }

                rows.Add((new ConversationListItemDto
                {
                    Id = c.Id,
                    OtherUserId = otherId,
                    OtherDisplayName = display,
                    OtherRole = peerIsSupportAccount ? "Support" : role,
                    Title = peerIsSupportAccount ? SupportAccount.ThreadTitle : c.Title,
                    IsPinned = !viewingAsSupport && (c.IsPinned || peerIsSupportAccount),
                    IsSupportThread = peerIsSupportAccount || c.IsSupportThread,
                    ViewedAsSupport = viewingAsSupport,
                    LastMessageAt = c.LastMessageAt,
                    LastMessagePreview = thread.FirstOrDefault()?.Content,
                    UnreadCount = unread,
                    HasUnreadOverOneHour = hasOverHour
                }, c.LastMessageAt ?? c.CreatedAt));
            }

            return rows
                .OrderByDescending(r => r.Dto.IsPinned || (r.Dto.IsSupportThread && !r.Dto.ViewedAsSupport))
                .ThenByDescending(r => r.SortAt)
                .Take(100)
                .Select(r => r.Dto)
                .ToList();
        }

        public async Task<object> GetConversationAsync(string userId, int conversationId)
        {
            var (conversation, actorId) = await RequireAccessAsync(userId, conversationId);
            var supportId = await EnsureSupportUserAsync();
            var isSupportThread = conversation.IsSupportThread
                || conversation.ParticipantAId == supportId
                || conversation.ParticipantBId == supportId;
            var connected = isSupportThread
                || await AreUsersConnectedAsync(conversation.ParticipantAId, conversation.ParticipantBId);
            var sentByMe = await _context.PlatformMessages.AsNoTracking()
                .CountAsync(m => m.ConversationId == conversationId && m.SenderId == actorId);
            var coldRestricted = !isSupportThread && !connected;
            var canSend = !coldRestricted || sentByMe < 1;

            var otherId = conversation.ParticipantAId == actorId
                ? conversation.ParticipantBId
                : conversation.ParticipantAId;
            if (isSupportThread && actorId == supportId)
            {
                otherId = conversation.ParticipantAId == supportId
                    ? conversation.ParticipantBId
                    : conversation.ParticipantAId;
            }

            var otherUser = await _context.Users.AsNoTracking()
                .Where(u => u.Id == otherId)
                .Select(u => new { u.Id, u.UserName, u.FirstName, u.LastName })
                .FirstOrDefaultAsync();
            var otherDisplay = (isSupportThread || otherId == supportId) && actorId != supportId
                ? SupportAccount.ThreadTitle
                : string.Join(' ', new[] { otherUser?.FirstName, otherUser?.LastName }
                    .Where(p => !string.IsNullOrWhiteSpace(p)));
            if (string.IsNullOrWhiteSpace(otherDisplay))
            {
                otherDisplay = otherUser?.UserName ?? otherId;
            }

            var messages = await _context.PlatformMessages.AsNoTracking()
                .Where(m => m.ConversationId == conversationId)
                .OrderByDescending(m => m.IsPinned)
                .ThenBy(m => m.SentAt)
                .Select(m => new
                {
                    m.Id,
                    m.SenderId,
                    m.Content,
                    m.SentAt,
                    createdAt = m.SentAt,
                    m.IsRead,
                    m.ReadAt,
                    m.IsPinned,
                    isMine = m.SenderId == actorId,
                    unreadOverOneHour = !m.IsRead && DateTime.UtcNow - m.SentAt > TimeSpan.FromHours(1)
                })
                .ToListAsync();

            return new
            {
                conversation = new
                {
                    conversation.Id,
                    conversation.Title,
                    conversation.IsPinned,
                    conversation.IsSupportThread,
                    otherUserId = otherId,
                    otherDisplayName = otherDisplay,
                    otherRole = (isSupportThread || otherId == supportId) && actorId != supportId ? "Support" : null
                },
                participantAId = conversation.ParticipantAId,
                participantBId = conversation.ParticipantBId,
                // Identity the caller acts as in this thread (support account for admins working the support inbox).
                viewerId = actorId,
                coldMessagingRestricted = coldRestricted,
                canSendMessage = canSend,
                connectionAccepted = connected,
                coldLimitMessage = SupportAccount.ColdMessageLimitMessage,
                messages
            };
        }

        // ------------------------------------------------------------------
        // Commands
        // ------------------------------------------------------------------

        public async Task<object> StartConversationAsync(string userId, StartConversationRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.OtherUserId) || request.OtherUserId == userId)
            {
                throw new InvalidOperationException("A valid recipient is required.");
            }

            var supportId = await EnsureSupportUserAsync();

            PlatformConversation conversation;
            if (request.OtherUserId == supportId)
            {
                await SeedLock.WaitAsync();
                try
                {
                    conversation = await EnsureSupportConversationAsync(userId, supportId);
                }
                finally
                {
                    SeedLock.Release();
                }
            }
            else
            {
                conversation = await EnsureConversationAsync(userId, request.OtherUserId, title: null, pin: false, isSupport: false);
            }

            if (!string.IsNullOrWhiteSpace(request.InitialMessage))
            {
                // SendMessageAsync enforces the cold-messaging restriction.
                await SendMessageAsync(userId, conversation.Id, new SendMessageRequest { Content = request.InitialMessage });
            }

            return await GetConversationAsync(userId, conversation.Id);
        }

        public async Task<object> SendMessageAsync(string userId, int conversationId, SendMessageRequest request)
        {
            var content = (request.Content ?? string.Empty).Trim();
            if (content.Length == 0)
            {
                throw new InvalidOperationException("Message content is required.");
            }

            var (conversation, actorId) = await RequireAccessAsync(userId, conversationId);
            await EnforceColdMessagingRuleAsync(conversation, actorId);

            var message = new PlatformMessage
            {
                ConversationId = conversationId,
                SenderId = actorId,
                Content = content,
                SentAt = DateTime.UtcNow,
                IsRead = false
            };

            _context.PlatformMessages.Add(message);
            conversation.LastMessageAt = message.SentAt;
            await _context.SaveChangesAsync();

            return new
            {
                message.Id,
                message.SenderId,
                message.Content,
                message.SentAt,
                message.IsRead,
                message.IsPinned
            };
        }

        public async Task<int> GetUnreadCountAsync(string userId)
        {
            var conversations = await GetConversationsAsync(userId);
            return conversations.Sum(c => c.UnreadCount);
        }

        public async Task MarkReadAsync(string userId, int conversationId)
        {
            var (_, actorId) = await RequireAccessAsync(userId, conversationId);

            var unread = await _context.PlatformMessages
                .Where(m => m.ConversationId == conversationId && !m.IsRead && m.SenderId != actorId)
                .ToListAsync();

            foreach (var m in unread)
            {
                m.IsRead = true;
                m.ReadAt = DateTime.UtcNow;
            }

            if (unread.Count > 0)
            {
                await _context.SaveChangesAsync();
            }
        }

        public async Task ProcessUnreadEscalationsAsync(CancellationToken cancellationToken)
        {
            var cutoff = DateTime.UtcNow.AddHours(-1);
            var stale = await _context.PlatformMessages
                .Include(m => m.Conversation)
                .Where(m => !m.IsRead
                            && m.EscalationSentAt == null
                            && m.SentAt <= cutoff)
                .Take(100)
                .ToListAsync(cancellationToken);

            if (stale.Count == 0)
            {
                return;
            }

            var supportId = await _context.Users.AsNoTracking()
                .Where(u => u.UserName == SupportAccount.UserName)
                .Select(u => u.Id)
                .FirstOrDefaultAsync(cancellationToken);

            List<string>? adminIds = null;

            foreach (var message in stale)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var conversation = message.Conversation;

                if (conversation == null)
                {
                    continue;
                }

                var recipientId = conversation.ParticipantAId == message.SenderId ? conversation.ParticipantBId : conversation.ParticipantAId;

                // Unread messages to the Upstart Support account are escalated to human admins instead.
                if (supportId != null && recipientId == supportId)
                {
                    adminIds ??= await (
                        from p in _context.SetupPlatformMaster.AsNoTracking()
                        where p.RoleName == AppRoles.Admin && p.UserId != supportId
                        join u in _context.Users.AsNoTracking() on p.UserId equals u.Id
                        where u.IsActive
                        select u.Id).ToListAsync(cancellationToken);

                    if (adminIds.Count > 0)
                    {
                        await _notifications.NotifyUsersAsync(
                            adminIds,
                            "Support message waiting",
                            $"A support message has been unread for over 1 hour: \"{Truncate(message.Content, 120)}\"",
                            message.SenderId,
                            "Message");
                    }

                    message.EscalationSentAt = DateTime.UtcNow;

                    continue;
                }

                await _notifications.NotifyUsersAsync(
                    new[] { recipientId },
                    "Unread message waiting",
                    $"You have an unread message for over 1 hour: \"{Truncate(message.Content, 120)}\"",
                    message.SenderId,
                    "Message");

                var recipient = await _context.Users.AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Id == recipientId, cancellationToken);
                if (recipient?.Email != null)
                {
                    try
                    {
                        await _email.SendPlatformNotificationEmailAsync(
                            recipient.Email,
                            "Unread message — Upstart",
                            $"A message in your Upstart inbox has been unread for over 1 hour.\n\nPreview: {Truncate(message.Content, 200)}");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed unread escalation email for message {MessageId}", message.Id);
                    }
                }

                message.EscalationSentAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        /// <summary>
        /// Cold messaging: outside support threads, participants without an Accepted connection may only
        /// send a single message until the connection is accepted.
        /// </summary>
        private async Task EnforceColdMessagingRuleAsync(PlatformConversation conversation, string senderId)
        {
            var supportId = await EnsureSupportUserAsync();

            var isSupportThread = conversation.IsSupportThread
                || conversation.ParticipantAId == supportId
                || conversation.ParticipantBId == supportId;

            if (isSupportThread)
            {
                return;
            }

            if (await AreUsersConnectedAsync(conversation.ParticipantAId, conversation.ParticipantBId))
            {
                return;
            }

            var alreadySent = await _context.PlatformMessages.AsNoTracking()
                .CountAsync(m => m.ConversationId == conversation.Id && m.SenderId == senderId);

            if (alreadySent >= 1)
            {
                throw new InvalidOperationException(SupportAccount.ColdMessageLimitMessage);
            }
        }

        private async Task<bool> IsStaffAsync(string userId)
        {
            var user = await _context.Users.AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new { u.IsSuperAdmin, u.UserName })
                .FirstOrDefaultAsync();

            if (user == null)
            {
                return false;
            }

            if (user.IsSuperAdmin)
            {
                return true;
            }

            if (user.UserName != null && (_superAdmin.UserNames ?? Array.Empty<string>()).Any(n => string.Equals(n?.Trim(), user.UserName, StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }

            return await _context.SetupPlatformMaster.AsNoTracking().AnyAsync(p => p.UserId == userId && p.RoleName == AppRoles.Admin);
        }

        private static bool IsWelcome(PlatformMessage message, string supportId) => message.SenderId == supportId && message.Content == SupportAccount.WelcomeMessage;

        /// <summary>
        /// Older inboxes could keep both the shared Upstart Support thread and a second
        /// conversation with the same support account or a legacy per-admin support seed.
        /// Merge those into the single canonical support thread.
        /// </summary>
        private async Task CollapseDuplicateSupportThreadsAsync(string userId, string supportId)
        {
            var mine = await _context.PlatformConversations
                .Where(c => c.ParticipantAId == userId || c.ParticipantBId == userId)
                .ToListAsync();

            var supportLike = mine.Where(c => IsSupportLikeConversation(c, userId, supportId)).ToList();
            if (supportLike.Count == 0)
            {
                return;
            }

            var canonical = supportLike.FirstOrDefault(c => OtherParticipantId(c, userId) == supportId)
                ?? await EnsureSupportConversationAsync(userId, supportId);

            foreach (var extra in supportLike.Where(c => c.Id != canonical.Id).ToList())
            {
                await MergeConversationIntoAsync(canonical, extra, supportId);
            }

            var (orderedA, orderedB) = OrderParticipants(userId, supportId);
            canonical.ParticipantAId = orderedA;
            canonical.ParticipantBId = orderedB;
            canonical.IsSupportThread = true;
            canonical.IsPinned = true;
            canonical.Title = SupportAccount.ThreadTitle;

            await _context.SaveChangesAsync();
        }

        private static bool IsSupportLikeConversation(PlatformConversation conversation, string userId, string supportId)
        {
            var otherId = OtherParticipantId(conversation, userId);
            return otherId == supportId
                || conversation.IsSupportThread
                || string.Equals(conversation.Title, SupportAccount.ThreadTitle, StringComparison.OrdinalIgnoreCase);
        }

        private static string OtherParticipantId(PlatformConversation conversation, string userId) =>
            conversation.ParticipantAId == userId ? conversation.ParticipantBId : conversation.ParticipantAId;

        private async Task MergeConversationIntoAsync(PlatformConversation keep, PlatformConversation drop, string supportId)
        {
            var keepMessages = await _context.PlatformMessages
                .Where(m => m.ConversationId == keep.Id)
                .ToListAsync();
            var dropMessages = await _context.PlatformMessages
                .Where(m => m.ConversationId == drop.Id)
                .ToListAsync();
            var keepHasWelcome = keepMessages.Any(m => IsWelcome(m, supportId));

            foreach (var message in dropMessages)
            {
                if (keepHasWelcome && IsWelcome(message, supportId))
                {
                    _context.PlatformMessages.Remove(message);
                    continue;
                }

                message.ConversationId = keep.Id;
                if (IsWelcome(message, supportId))
                {
                    keepHasWelcome = true;
                }
            }

            if (drop.LastMessageAt != null
                && (keep.LastMessageAt == null || drop.LastMessageAt > keep.LastMessageAt))
            {
                keep.LastMessageAt = drop.LastMessageAt;
            }

            await _context.SaveChangesAsync();
            _context.PlatformConversations.Remove(drop);
            await _context.SaveChangesAsync();
        }

        private async Task<PlatformConversation> EnsureSupportConversationAsync(string userId, string supportId)
        {
            var conversation = await EnsureConversationAsync(userId, supportId, SupportAccount.ThreadTitle, pin: true, isSupport: true);

            if (conversation.Title != SupportAccount.ThreadTitle)
            {
                conversation.Title = SupportAccount.ThreadTitle;
                await _context.SaveChangesAsync();
            }

            var welcomeExists = await _context.PlatformMessages.AsNoTracking().AnyAsync(m => m.ConversationId == conversation.Id && m.SenderId == supportId && m.Content == SupportAccount.WelcomeMessage);

            if (!welcomeExists)
            {
                var sentAt = DateTime.UtcNow;

                _context.PlatformMessages.Add(new PlatformMessage
                {
                    ConversationId = conversation.Id,
                    SenderId = supportId,
                    Content = SupportAccount.WelcomeMessage,
                    SentAt = sentAt,
                    IsRead = false,
                    IsPinned = true,
                    // Automatic message: never escalate it as an "unread for 1 hour" alert.
                    EscalationSentAt = sentAt
                });

                if (conversation.LastMessageAt == null || conversation.LastMessageAt < sentAt)
                {
                    conversation.LastMessageAt = sentAt;
                }

                await _context.SaveChangesAsync();
            }

            return conversation;
        }

        private async Task<PlatformConversation> EnsureConversationAsync(string userId, string otherUserId, string? title, bool pin, bool isSupport)
        {
            var (a, b) = OrderParticipants(userId, otherUserId);

            var existing = await _context.PlatformConversations.FirstOrDefaultAsync(c =>
                (c.ParticipantAId == a && c.ParticipantBId == b)
                || (c.ParticipantAId == b && c.ParticipantBId == a));

            if (existing != null)
            {
                var dirty = false;

                if (pin && !existing.IsPinned)
                {
                    existing.IsPinned = true; dirty = true;
                }

                if (isSupport && !existing.IsSupportThread)
                {
                    existing.IsSupportThread = true; dirty = true;
                }

                if (!string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(existing.Title))
                {
                    existing.Title = title;
                    dirty = true;
                }

                if (dirty)
                {
                    await _context.SaveChangesAsync();
                }
                return existing;
            }

            var conversation = new PlatformConversation
            {
                ParticipantAId = a,
                ParticipantBId = b,
                CreatedAt = DateTime.UtcNow,
                IsPinned = pin,
                IsSupportThread = isSupport,
                Title = title
            };

            _context.PlatformConversations.Add(conversation);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Race on unique index — drop our failed insert and re-read
                _context.Entry(conversation).State = EntityState.Detached;
                existing = await _context.PlatformConversations.FirstAsync(c =>
                    (c.ParticipantAId == a && c.ParticipantBId == b)
                    || (c.ParticipantAId == b && c.ParticipantBId == a));
                return existing;
            }

            return conversation;
        }

        /// <summary>
        /// Participants have access. Human admins/super admins may also open threads with the support
        /// account, in which case they act as the support account (replies come from "Upstart Support").
        /// </summary>
        private async Task<(PlatformConversation Conversation, string ActorId)> RequireAccessAsync(string userId, int conversationId)
        {
            var conversation = await _context.PlatformConversations.FirstOrDefaultAsync(c => c.Id == conversationId) ?? throw new InvalidOperationException("Conversation not found.");

            if (conversation.ParticipantAId == userId || conversation.ParticipantBId == userId)
            {
                return (conversation, userId);
            }

            var supportId = await _context.Users.AsNoTracking()
                .Where(u => u.UserName == SupportAccount.UserName)
                .Select(u => u.Id)
                .FirstOrDefaultAsync();

            if (supportId != null && (conversation.ParticipantAId == supportId || conversation.ParticipantBId == supportId) && await IsStaffAsync(userId))
            {
                return (conversation, supportId);
            }

            throw new UnauthorizedAccessException("You are not a participant in this conversation.");
        }

        private static (string A, string B) OrderParticipants(string user1, string user2)
        {
            return string.CompareOrdinal(user1, user2) <= 0 ? (user1, user2) : (user2, user1);
        }

        private static string Truncate(string value, int max) => value.Length <= max ? value : value[..(max - 1)] + "…";
    }
}
