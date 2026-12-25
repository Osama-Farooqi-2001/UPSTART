using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Helpers;
using Upstart.Models;
using Upstart.Models.Platform;
using Upstart.Services.Email;

namespace Upstart.Services.Platform
{
    public class InquiryService : IInquiryService
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly INotificationService _notifications;
        private readonly IEmailService _emailService;
        private readonly ILogger<InquiryService> _logger;
        private readonly IConfiguration _configuration;

        public InquiryService(
            AppDbContext context,
            UserManager<ApplicationUser> userManager,
            INotificationService notifications,
            IEmailService emailService,
            ILogger<InquiryService> logger,
            IConfiguration configuration)
        {
            _context = context;
            _userManager = userManager;
            _notifications = notifications;
            _emailService = emailService;
            _logger = logger;
            _configuration = configuration;
        }

        public async Task<InquiryDetailDto> CreateAsync(string? fromUserId, CreateInquiryRequest request)
        {
            request ??= new CreateInquiryRequest();
            var subject = RequireSubject(request.Subject);
            var message = RequireMessage(request.Message);
            var category = NormalizeCategory(request.Category);

            var isGuest = string.IsNullOrWhiteSpace(fromUserId);
            if (isGuest)
            {
                if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
                {
                    throw new InvalidOperationException("A valid email address is required.");
                }
            }

            var adminIds = await GetAdminUserIdsAsync();
            var toUserIds = new List<string>();
            if (!string.IsNullOrWhiteSpace(request.ToUserId))
            {
                if (isGuest)
                {
                    throw new InvalidOperationException("Sign in as an entrepreneur to inquire a provider.");
                }

                var target = await _context.SetupPlatformMaster.AsNoTracking()
                    .FirstOrDefaultAsync(p => p.UserId == request.ToUserId.Trim());
                if (target == null)
                {
                    throw new InvalidOperationException("Provider not found.");
                }

                var targetRole = RoleNormalizer.Normalize(target.RoleName ?? string.Empty);
                var allowedTarget =
                    string.Equals(targetRole, AppRoles.Vendor, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(targetRole, AppRoles.Mentor, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(targetRole, AppRoles.Marketing, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(targetRole, AppRoles.Courier, StringComparison.OrdinalIgnoreCase);
                if (!allowedTarget)
                {
                    throw new InvalidOperationException(
                        "Direct inquiries can be sent to vendors, mentors, marketing providers, or couriers.");
                }

                toUserIds.Add(request.ToUserId.Trim());
            }
            else
            {
                toUserIds.AddRange(adminIds);
            }

            var guestName = string.IsNullOrWhiteSpace(request.FullName) ? "Guest" : request.FullName.Trim();
            var guestEmail = request.Email?.Trim();
            var body = isGuest
                ? $"From: {guestName} <{guestEmail}>\n\n{message}"
                : message;

            var isSupportInquiry = string.IsNullOrWhiteSpace(request.ToUserId);
            var inquiry = new PlatformInquiry
            {
                FromUserId = isGuest ? InquiryLimits.GuestUserId : fromUserId!,
                Subject = subject,
                Message = body,
                Category = category,
                ToUserIds = string.Join(",", toUserIds.Distinct()),
                CcAdminUserIds = isSupportInquiry ? string.Join(",", adminIds) : string.Empty,
                ToEmails = isGuest ? guestEmail : null,
                Status = InquiryStatuses.Open,
                CreatedAt = DateTime.UtcNow
            };

            _context.PlatformInquiries.Add(inquiry);
            await _context.SaveChangesAsync();

            await NotifyNewInquiryAsync(inquiry, guestName);
            if (!isGuest)
            {
                await UpsertReadAsync(fromUserId!, inquiry.InquiryId);
            }
            return await MapDetailAsync(inquiry, fromUserId);
        }

        public async Task<InquiryDetailDto> CreateQuoteAsync(string fromUserId, CreateQuoteInquiryRequest request)
        {
            request ??= new CreateQuoteInquiryRequest();
            if (string.IsNullOrWhiteSpace(request.ToUserId))
            {
                throw new InvalidOperationException("Target provider is required.");
            }

            var target = await _context.SetupPlatformMaster.AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == request.ToUserId.Trim());
            if (target == null)
            {
                throw new InvalidOperationException("Provider not found.");
            }

            var role = RoleNormalizer.Normalize(target.RoleName ?? string.Empty);
            var isVendor = string.Equals(role, AppRoles.Vendor, StringComparison.OrdinalIgnoreCase);
            var isMentor = string.Equals(role, AppRoles.Mentor, StringComparison.OrdinalIgnoreCase);
            var isPricingProvider =
                string.Equals(role, AppRoles.Marketing, StringComparison.OrdinalIgnoreCase)
                || string.Equals(role, AppRoles.Courier, StringComparison.OrdinalIgnoreCase);
            if (!isVendor && !isMentor && !isPricingProvider)
            {
                throw new InvalidOperationException(
                    "Inquiries can be sent to vendors, mentors, marketing providers, or couriers.");
            }

            var category = string.IsNullOrWhiteSpace(request.Category)
                ? (isVendor ? InquiryCategories.BulkQuote : isMentor ? InquiryCategories.General : InquiryCategories.Pricing)
                : request.Category.Trim();
            if (isPricingProvider
                && !string.Equals(category, InquiryCategories.Pricing, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Marketing and courier inquiries are for pricing quotes.");
            }

            return await CreateAsync(fromUserId, new CreateInquiryRequest
            {
                Subject = request.Subject,
                Message = request.Message,
                Category = category,
                ToUserId = request.ToUserId.Trim()
            });
        }

        public async Task<List<InquiryListItemDto>> GetMineAsync(string userId)
        {
            var rows = await _context.PlatformInquiries.AsNoTracking()
                .Where(i => i.FromUserId == userId)
                .ToListAsync();

            return await MapListItemsAsync(rows, userId);
        }

        public async Task<List<InquiryListItemDto>> GetInboxAsync(string userId, bool isAdmin)
        {
            var rows = await LoadInboxRowsAsync(userId, isAdmin);
            return await MapListItemsAsync(rows, userId);
        }

        public async Task<List<InquiryListItemDto>> GetThreadsAsync(string userId, bool isAdmin)
        {
            var mine = await _context.PlatformInquiries.AsNoTracking()
                .Where(i => i.FromUserId == userId)
                .ToListAsync();
            var inbox = await LoadInboxRowsAsync(userId, isAdmin);
            var merged = mine
                .Concat(inbox)
                .GroupBy(i => i.InquiryId)
                .Select(g => g.First())
                .ToList();

            return await MapListItemsAsync(merged, userId);
        }

        public async Task<int> GetUnreadCountAsync(string userId, bool isAdmin)
        {
            var threads = await GetThreadsAsync(userId, isAdmin);
            return threads.Sum(t => t.UnreadCount);
        }

        public async Task MarkReadAsync(string userId, int inquiryId, bool isAdmin)
        {
            var inquiry = await _context.PlatformInquiries.AsNoTracking()
                .FirstOrDefaultAsync(i => i.InquiryId == inquiryId)
                ?? throw new InvalidOperationException("Inquiry not found.");

            EnsureCanView(inquiry, userId, isAdmin);
            await UpsertReadAsync(userId, inquiryId);
        }

        public async Task<InquiryDetailDto> GetDetailAsync(string userId, int inquiryId, bool isAdmin)
        {
            var inquiry = await _context.PlatformInquiries.AsNoTracking()
                .FirstOrDefaultAsync(i => i.InquiryId == inquiryId)
                ?? throw new InvalidOperationException("Inquiry not found.");

            EnsureCanView(inquiry, userId, isAdmin);
            await UpsertReadAsync(userId, inquiryId);
            return await MapDetailAsync(inquiry, userId);
        }

        public async Task<InquiryDetailDto> ReplyAsync(string userId, int inquiryId, ReplyInquiryRequest request, bool isAdmin)
        {
            request ??= new ReplyInquiryRequest();
            var message = RequireReply(request.Message);

            var inquiry = await _context.PlatformInquiries
                .FirstOrDefaultAsync(i => i.InquiryId == inquiryId)
                ?? throw new InvalidOperationException("Inquiry not found.");

            EnsureCanReply(inquiry, userId, isAdmin);

            _context.PlatformInquiryReplies.Add(new PlatformInquiryReply
            {
                InquiryId = inquiryId,
                FromUserId = userId,
                Message = message,
                CreatedAt = DateTime.UtcNow
            });

            inquiry.Status = InquiryStatuses.Replied;
            await _context.SaveChangesAsync();
            await UpsertReadAsync(userId, inquiryId);

            await NotifyReplyAsync(inquiry, userId, message);
            return await MapDetailAsync(inquiry, userId);
        }

        private void EnsureCanView(PlatformInquiry inquiry, string userId, bool isAdmin)
        {
            if (string.Equals(inquiry.FromUserId, userId, StringComparison.OrdinalIgnoreCase)
                || SplitIds(inquiry.ToUserIds).Contains(userId, StringComparer.OrdinalIgnoreCase)
                || (isAdmin && SplitIds(inquiry.CcAdminUserIds).Contains(userId, StringComparer.OrdinalIgnoreCase)))
            {
                return;
            }

            throw new UnauthorizedAccessException("You cannot view this inquiry.");
        }

        private void EnsureCanReply(PlatformInquiry inquiry, string userId, bool isAdmin)
        {
            if (string.Equals(inquiry.FromUserId, userId, StringComparison.OrdinalIgnoreCase)
                || SplitIds(inquiry.ToUserIds).Contains(userId, StringComparer.OrdinalIgnoreCase)
                || (isAdmin && SplitIds(inquiry.CcAdminUserIds).Contains(userId, StringComparer.OrdinalIgnoreCase)))
            {
                return;
            }

            throw new UnauthorizedAccessException("You cannot reply to this inquiry.");
        }

        private static bool IsSupportInquiry(PlatformInquiry inquiry, List<string> adminIds)
        {
            var recipients = SplitIds(inquiry.ToUserIds).ToList();
            return recipients.Count > 0
                && recipients.All(id => adminIds.Contains(id, StringComparer.OrdinalIgnoreCase));
        }

        private async Task NotifyNewInquiryAsync(PlatformInquiry inquiry, string senderDisplayName)
        {
            var recipients = SplitIds(inquiry.ToUserIds)
                .Concat(SplitIds(inquiry.CcAdminUserIds))
                .Where(id => !string.IsNullOrWhiteSpace(id) && id != InquiryLimits.GuestUserId)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var title = $"New inquiry: {inquiry.Subject}";
            var body = $"{senderDisplayName} sent a {inquiry.Category} inquiry.";

            if (recipients.Count > 0)
            {
                await _notifications.NotifyUsersAsync(
                    recipients,
                    title,
                    body,
                    inquiry.FromUserId == InquiryLimits.GuestUserId ? recipients[0] : inquiry.FromUserId,
                    NotificationTypes.Inquiry);
            }

            foreach (var userId in recipients)
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user?.Email != null)
                {
                    await TryEmailAsync(() => _emailService.SendInquiryEmailAsync(
                        user.Email,
                        DisplayName(user),
                        senderDisplayName,
                        inquiry.Subject,
                        inquiry.Category,
                        inquiry.Message));
                }
            }

            var supportEmail = _configuration["Email:SupportAddress"]
                ?? _configuration["Smtp:From"]
                ?? inquiry.ToEmails;
            if (!string.IsNullOrWhiteSpace(supportEmail) && recipients.Count == 0)
            {
                await TryEmailAsync(() => _emailService.SendInquiryEmailAsync(
                    supportEmail!,
                    "Upstart Support",
                    senderDisplayName,
                    inquiry.Subject,
                    inquiry.Category,
                    inquiry.Message));
            }
        }

        private async Task NotifyReplyAsync(PlatformInquiry inquiry, string replierUserId, string replyMessage)
        {
            var replier = await _userManager.FindByIdAsync(replierUserId);
            var replierName = DisplayName(replier);

            if (inquiry.FromUserId == InquiryLimits.GuestUserId
                && !string.IsNullOrWhiteSpace(inquiry.ToEmails)
                && !string.Equals(inquiry.FromUserId, replierUserId, StringComparison.OrdinalIgnoreCase))
            {
                await TryEmailAsync(() => _emailService.SendInquiryReplyEmailAsync(
                    inquiry.ToEmails!,
                    "there",
                    replierName,
                    inquiry.Subject,
                    replyMessage));
                return;
            }

            var notifyIds = string.Equals(inquiry.FromUserId, replierUserId, StringComparison.OrdinalIgnoreCase)
                ? SplitIds(inquiry.ToUserIds).ToList()
                : new List<string> { inquiry.FromUserId };

            foreach (var notifyId in notifyIds.Where(id =>
                         !string.IsNullOrWhiteSpace(id) && id != InquiryLimits.GuestUserId))
            {
                await _notifications.NotifyUsersAsync(
                    new[] { notifyId },
                    $"Reply: {inquiry.Subject}",
                    $"{replierName} replied to the inquiry.",
                    replierUserId,
                    NotificationTypes.Inquiry);

                var recipient = await _userManager.FindByIdAsync(notifyId);
                if (recipient?.Email != null)
                {
                    await TryEmailAsync(() => _emailService.SendInquiryReplyEmailAsync(
                        recipient.Email,
                        DisplayName(recipient),
                        replierName,
                        inquiry.Subject,
                        replyMessage));
                }
            }
        }

        private async Task<List<PlatformInquiry>> LoadInboxRowsAsync(string userId, bool isAdmin)
        {
            var all = await _context.PlatformInquiries.AsNoTracking().ToListAsync();
            var adminIds = isAdmin ? await GetAdminUserIdsAsync() : new List<string>();
            return all.Where(i =>
            {
                if (isAdmin)
                {
                    return IsSupportInquiry(i, adminIds);
                }

                return SplitIds(i.ToUserIds).Contains(userId, StringComparer.OrdinalIgnoreCase);
            }).ToList();
        }

        private async Task<List<InquiryListItemDto>> MapListItemsAsync(List<PlatformInquiry> rows, string viewerUserId)
        {
            if (rows.Count == 0)
            {
                return new List<InquiryListItemDto>();
            }

            var inquiryIds = rows.Select(r => r.InquiryId).ToList();
            var replies = await _context.PlatformInquiryReplies.AsNoTracking()
                .Where(r => inquiryIds.Contains(r.InquiryId))
                .ToListAsync();
            var repliesByInquiry = replies
                .GroupBy(r => r.InquiryId)
                .ToDictionary(g => g.Key, g => g.OrderBy(r => r.CreatedAt).ToList());

            Dictionary<int, DateTime> reads;
            try
            {
                reads = await _context.PlatformInquiryReads.AsNoTracking()
                    .Where(r => r.UserId == viewerUserId && inquiryIds.Contains(r.InquiryId))
                    .ToDictionaryAsync(r => r.InquiryId, r => r.LastReadAt);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Inquiry read state is unavailable.");
                reads = new Dictionary<int, DateTime>();
            }

            var userIds = rows
                .SelectMany(r => SplitIds(r.ToUserIds).Append(r.FromUserId))
                .Where(id => !string.IsNullOrWhiteSpace(id) && id != InquiryLimits.GuestUserId)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var id in userIds)
            {
                names[id] = await ResolveNameAsync(id);
            }

            var roles = await _context.SetupPlatformMaster.AsNoTracking()
                .Where(p => userIds.Contains(p.UserId))
                .ToDictionaryAsync(p => p.UserId, p => RoleNormalizer.Normalize(p.RoleName));

            var adminIds = await GetAdminUserIdsAsync();
            var result = new List<InquiryListItemDto>();
            foreach (var row in rows)
            {
                repliesByInquiry.TryGetValue(row.InquiryId, out var threadReplies);
                threadReplies ??= new List<PlatformInquiryReply>();
                reads.TryGetValue(row.InquiryId, out var lastReadAt);
                result.Add(MapListItem(row, threadReplies, lastReadAt == default ? null : lastReadAt, viewerUserId, names, roles, adminIds));
            }

            return result
                .OrderByDescending(i => i.LastMessageAt)
                .ToList();
        }

        private static InquiryListItemDto MapListItem(
            PlatformInquiry inquiry,
            List<PlatformInquiryReply> replies,
            DateTime? lastReadAt,
            string viewerUserId,
            Dictionary<string, string> names,
            Dictionary<string, string> roles,
            List<string> adminIds)
        {
            var fromName = inquiry.FromUserId == InquiryLimits.GuestUserId
                ? ExtractGuestName(inquiry.Message)
                : names.GetValueOrDefault(inquiry.FromUserId) ?? "User";

            var toId = SplitIds(inquiry.ToUserIds).FirstOrDefault();
            var isSupport = IsSupportInquiry(inquiry, adminIds);
            var toName = isSupport
                ? "Upstart Support"
                : toId != null ? names.GetValueOrDefault(toId) ?? "User" : null;

            var lastReply = replies.LastOrDefault();
            var lastMessage = lastReply?.Message ?? inquiry.Message;
            var lastMessageAt = lastReply?.CreatedAt ?? inquiry.CreatedAt;
            var unread = CountUnread(inquiry, replies, lastReadAt, viewerUserId);

            return new InquiryListItemDto
            {
                InquiryId = inquiry.InquiryId,
                Subject = inquiry.Subject,
                Category = inquiry.Category,
                Status = inquiry.Status,
                CreatedAt = inquiry.CreatedAt,
                FromUserId = inquiry.FromUserId,
                FromName = fromName,
                FromEmail = inquiry.ToEmails,
                FromRole = inquiry.FromUserId == InquiryLimits.GuestUserId
                    ? "Guest"
                    : roles.GetValueOrDefault(inquiry.FromUserId),
                ToUserId = toId,
                ToName = toName,
                ToRole = isSupport ? "Support" : toId != null ? roles.GetValueOrDefault(toId) : null,
                Preview = Truncate(inquiry.Message, 140),
                LastMessage = Truncate(lastMessage, 140),
                LastMessageAt = lastMessageAt,
                ReplyCount = replies.Count,
                UnreadCount = unread,
                IsSupport = isSupport
            };
        }

        private async Task<InquiryListItemDto> MapListItemAsync(PlatformInquiry inquiry, string viewerUserId)
        {
            var mapped = await MapListItemsAsync(new List<PlatformInquiry> { inquiry }, viewerUserId ?? string.Empty);
            return mapped[0];
        }

        private async Task<InquiryDetailDto> MapDetailAsync(PlatformInquiry inquiry, string? viewerUserId)
        {
            var list = await MapListItemAsync(inquiry, viewerUserId ?? string.Empty);
            var replies = await _context.PlatformInquiryReplies.AsNoTracking()
                .Where(r => r.InquiryId == inquiry.InquiryId)
                .OrderBy(r => r.CreatedAt)
                .ToListAsync();

            var replyDtos = new List<InquiryReplyDto>();
            foreach (var reply in replies)
            {
                replyDtos.Add(new InquiryReplyDto
                {
                    ReplyId = reply.ReplyId,
                    FromUserId = reply.FromUserId,
                    FromName = await ResolveNameAsync(reply.FromUserId),
                    Message = reply.Message,
                    CreatedAt = reply.CreatedAt
                });
            }

            return new InquiryDetailDto
            {
                InquiryId = list.InquiryId,
                Subject = list.Subject,
                Category = list.Category,
                Status = list.Status,
                CreatedAt = list.CreatedAt,
                FromUserId = list.FromUserId,
                FromName = list.FromName,
                FromEmail = list.FromEmail,
                FromRole = list.FromRole,
                ToUserId = list.ToUserId,
                ToName = list.ToName,
                ToRole = list.ToRole,
                Preview = list.Preview,
                LastMessage = list.LastMessage,
                LastMessageAt = list.LastMessageAt,
                ReplyCount = list.ReplyCount,
                UnreadCount = 0,
                IsSupport = list.IsSupport,
                Message = inquiry.Message,
                Replies = replyDtos
            };
        }

        private static int CountUnread(
            PlatformInquiry inquiry,
            List<PlatformInquiryReply> replies,
            DateTime? lastReadAt,
            string viewerUserId)
        {
            var unread = 0;
            if (!string.Equals(inquiry.FromUserId, viewerUserId, StringComparison.OrdinalIgnoreCase)
                && (lastReadAt == null || inquiry.CreatedAt > lastReadAt))
            {
                unread++;
            }

            unread += replies.Count(r =>
                !string.Equals(r.FromUserId, viewerUserId, StringComparison.OrdinalIgnoreCase)
                && (lastReadAt == null || r.CreatedAt > lastReadAt));

            return unread;
        }

        private async Task UpsertReadAsync(string userId, int inquiryId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return;
            }

            var existing = await _context.PlatformInquiryReads
                .FirstOrDefaultAsync(r => r.InquiryId == inquiryId && r.UserId == userId);
            if (existing == null)
            {
                _context.PlatformInquiryReads.Add(new PlatformInquiryRead
                {
                    InquiryId = inquiryId,
                    UserId = userId,
                    LastReadAt = DateTime.UtcNow
                });
            }
            else
            {
                existing.LastReadAt = DateTime.UtcNow;
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Inquiry read state could not be saved.");
            }
        }

        private async Task<List<string>> GetAdminUserIdsAsync()
        {
            var admins = await _context.SetupPlatformMaster.AsNoTracking()
                .Where(p => p.RoleName == AppRoles.Admin)
                .Select(p => p.UserId)
                .ToListAsync();

            return admins
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private async Task<string> ResolveNameAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId) || userId == InquiryLimits.GuestUserId)
            {
                return "Guest";
            }

            var user = await _userManager.FindByIdAsync(userId);
            return DisplayName(user) ?? "User";
        }

        private static string DisplayName(ApplicationUser? user)
        {
            if (user == null)
            {
                return "User";
            }

            var name = $"{user.FirstName} {user.LastName}".Trim();
            return string.IsNullOrWhiteSpace(name) ? (user.UserName ?? "User") : name;
        }

        private static string NormalizeCategory(string? category)
        {
            var value = string.IsNullOrWhiteSpace(category) ? InquiryCategories.General : category.Trim();
            return InquiryCategories.All.FirstOrDefault(c =>
                string.Equals(c, value, StringComparison.OrdinalIgnoreCase))
                ?? InquiryCategories.General;
        }

        private static string RequireSubject(string? subject)
        {
            var value = (subject ?? string.Empty).Trim();
            if (value.Length < 3)
            {
                throw new InvalidOperationException("Subject must be at least 3 characters.");
            }

            return value.Length > InquiryLimits.SubjectMaxLength
                ? value[..InquiryLimits.SubjectMaxLength]
                : value;
        }

        private static string RequireMessage(string? message)
        {
            var value = (message ?? string.Empty).Trim();
            if (value.Length < 5)
            {
                throw new InvalidOperationException("Message must be at least 5 characters.");
            }

            return value.Length > InquiryLimits.MessageMaxLength
                ? value[..InquiryLimits.MessageMaxLength]
                : value;
        }

        private static string RequireReply(string? message)
        {
            var value = (message ?? string.Empty).Trim();
            if (value.Length < 1)
            {
                throw new InvalidOperationException("Message is required.");
            }

            return value.Length > InquiryLimits.MessageMaxLength
                ? value[..InquiryLimits.MessageMaxLength]
                : value;
        }

        private static IEnumerable<string> SplitIds(string? csv) =>
            (csv ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        private static string Truncate(string value, int max) =>
            string.IsNullOrEmpty(value) || value.Length <= max ? value : value[..max] + "…";

        private static string ExtractGuestName(string message)
        {
            if (message.StartsWith("From:", StringComparison.OrdinalIgnoreCase))
            {
                var line = message.Split('\n')[0];
                var namePart = line.Replace("From:", "", StringComparison.OrdinalIgnoreCase).Trim();
                var angle = namePart.IndexOf('<');
                if (angle > 0)
                {
                    return namePart[..angle].Trim();
                }

                return namePart;
            }

            return "Guest";
        }

        private async Task TryEmailAsync(Func<Task<bool>> send)
        {
            try
            {
                await send();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Inquiry email delivery failed.");
            }
        }
    }
}
