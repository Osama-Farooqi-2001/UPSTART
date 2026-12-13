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

            var inquiry = new PlatformInquiry
            {
                FromUserId = isGuest ? InquiryLimits.GuestUserId : fromUserId!,
                Subject = subject,
                Message = body,
                Category = category,
                ToUserIds = string.Join(",", toUserIds.Distinct()),
                CcAdminUserIds = string.Join(",", adminIds),
                ToEmails = isGuest ? guestEmail : null,
                Status = InquiryStatuses.Open,
                CreatedAt = DateTime.UtcNow
            };

            _context.PlatformInquiries.Add(inquiry);
            await _context.SaveChangesAsync();

            await NotifyNewInquiryAsync(inquiry, guestName);
            return await MapDetailAsync(inquiry);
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
            if (!ServiceProviderRoles.All.Contains(role, StringComparer.OrdinalIgnoreCase)
                && !string.Equals(role, AppRoles.Admin, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Quotes can only be sent to service providers.");
            }

            return await CreateAsync(fromUserId, new CreateInquiryRequest
            {
                Subject = request.Subject,
                Message = request.Message,
                Category = string.IsNullOrWhiteSpace(request.Category) ? InquiryCategories.BulkQuote : request.Category,
                ToUserId = request.ToUserId.Trim()
            });
        }

        public async Task<List<InquiryListItemDto>> GetMineAsync(string userId)
        {
            var rows = await _context.PlatformInquiries.AsNoTracking()
                .Where(i => i.FromUserId == userId)
                .OrderByDescending(i => i.CreatedAt)
                .ToListAsync();

            var result = new List<InquiryListItemDto>();
            foreach (var row in rows)
            {
                result.Add(await MapListItemAsync(row));
            }

            return result;
        }

        public async Task<List<InquiryListItemDto>> GetInboxAsync(string userId, bool isAdmin)
        {
            var all = await _context.PlatformInquiries.AsNoTracking()
                .OrderByDescending(i => i.CreatedAt)
                .ToListAsync();

            var filtered = all.Where(i =>
            {
                if (isAdmin)
                {
                    return true;
                }

                return SplitIds(i.ToUserIds).Contains(userId, StringComparer.OrdinalIgnoreCase);
            }).ToList();

            var result = new List<InquiryListItemDto>();
            foreach (var row in filtered)
            {
                result.Add(await MapListItemAsync(row));
            }

            return result;
        }

        public async Task<InquiryDetailDto> GetDetailAsync(string userId, int inquiryId, bool isAdmin)
        {
            var inquiry = await _context.PlatformInquiries.AsNoTracking()
                .FirstOrDefaultAsync(i => i.InquiryId == inquiryId)
                ?? throw new InvalidOperationException("Inquiry not found.");

            EnsureCanView(inquiry, userId, isAdmin);
            return await MapDetailAsync(inquiry);
        }

        public async Task<InquiryDetailDto> ReplyAsync(string userId, int inquiryId, ReplyInquiryRequest request, bool isAdmin)
        {
            request ??= new ReplyInquiryRequest();
            var message = RequireMessage(request.Message);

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

            await NotifyReplyAsync(inquiry, userId, message);
            return await MapDetailAsync(inquiry);
        }

        private void EnsureCanView(PlatformInquiry inquiry, string userId, bool isAdmin)
        {
            if (isAdmin
                || string.Equals(inquiry.FromUserId, userId, StringComparison.OrdinalIgnoreCase)
                || SplitIds(inquiry.ToUserIds).Contains(userId, StringComparer.OrdinalIgnoreCase)
                || SplitIds(inquiry.CcAdminUserIds).Contains(userId, StringComparer.OrdinalIgnoreCase))
            {
                return;
            }

            throw new UnauthorizedAccessException("You cannot view this inquiry.");
        }

        private void EnsureCanReply(PlatformInquiry inquiry, string userId, bool isAdmin)
        {
            if (isAdmin
                || SplitIds(inquiry.ToUserIds).Contains(userId, StringComparer.OrdinalIgnoreCase)
                || SplitIds(inquiry.CcAdminUserIds).Contains(userId, StringComparer.OrdinalIgnoreCase))
            {
                return;
            }

            throw new UnauthorizedAccessException("You cannot reply to this inquiry.");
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

            if (!string.IsNullOrWhiteSpace(inquiry.FromUserId)
                && inquiry.FromUserId != InquiryLimits.GuestUserId)
            {
                await _notifications.NotifyUsersAsync(
                    new[] { inquiry.FromUserId },
                    $"Reply: {inquiry.Subject}",
                    $"{replierName} replied to your inquiry.",
                    replierUserId,
                    NotificationTypes.Inquiry);

                var sender = await _userManager.FindByIdAsync(inquiry.FromUserId);
                if (sender?.Email != null)
                {
                    await TryEmailAsync(() => _emailService.SendInquiryReplyEmailAsync(
                        sender.Email,
                        DisplayName(sender),
                        replierName,
                        inquiry.Subject,
                        replyMessage));
                }
            }
            else if (!string.IsNullOrWhiteSpace(inquiry.ToEmails))
            {
                await TryEmailAsync(() => _emailService.SendInquiryReplyEmailAsync(
                    inquiry.ToEmails!,
                    "there",
                    replierName,
                    inquiry.Subject,
                    replyMessage));
            }
        }

        private async Task<InquiryListItemDto> MapListItemAsync(PlatformInquiry inquiry)
        {
            var replyCount = await _context.PlatformInquiryReplies.AsNoTracking()
                .CountAsync(r => r.InquiryId == inquiry.InquiryId);

            var fromName = inquiry.FromUserId == InquiryLimits.GuestUserId
                ? ExtractGuestName(inquiry.Message)
                : await ResolveNameAsync(inquiry.FromUserId);

            var toId = SplitIds(inquiry.ToUserIds).FirstOrDefault();
            var toName = toId != null ? await ResolveNameAsync(toId) : null;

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
                ToUserId = toId,
                ToName = toName,
                Preview = Truncate(inquiry.Message, 140),
                ReplyCount = replyCount
            };
        }

        private async Task<InquiryDetailDto> MapDetailAsync(PlatformInquiry inquiry)
        {
            var list = await MapListItemAsync(inquiry);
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
                ToUserId = list.ToUserId,
                ToName = list.ToName,
                Preview = list.Preview,
                ReplyCount = list.ReplyCount,
                Message = inquiry.Message,
                Replies = replyDtos
            };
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
