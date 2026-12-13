using System.Collections.Concurrent;
using System.Net;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
using MimeKit;
using Upstart.Models.Email;

namespace Upstart.Services.Email
{
    /// <summary>
    /// Sends emails from dedicated HTML files under <c>Templates/Email</c>.
    /// C# supplies plain placeholder values only — no HTML bodies are built in code.
    /// </summary>
    public class EmailService : IEmailService
    {
        private const string LogoContentId = "upstart-logo";
        private const string DefaultReason = "No additional reason was provided.";
        private const string DefaultNotes = "None";

        private readonly SmtpSettings _settings;
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<EmailService> _logger;
        private readonly ConcurrentDictionary<string, string> _templateCache = new(StringComparer.OrdinalIgnoreCase);

        public EmailService(
            IOptions<SmtpSettings> settings,
            IConfiguration configuration,
            IWebHostEnvironment env,
            ILogger<EmailService> logger)
        {
            _settings = settings.Value;
            _configuration = configuration;
            _env = env;
            _logger = logger;
        }

        public Task SendPlatformNotificationEmailAsync(string toEmail, string title, string message) =>
            SendTemplateAsync(
                toEmail,
                title,
                "PlatformNotification.html",
                new Dictionary<string, string?>
                {
                    ["heading"] = title,
                    ["message"] = message,
                });

        public Task SendProfileVerifiedEmailAsync(string toEmail, string userName) =>
            SendTemplateAsync(
                toEmail,
                "Your Upstart profile is verified",
                "ProfileVerified.html",
                new Dictionary<string, string?> { ["user_name"] = userName });

        public Task SendProfileRevertedEmailAsync(string toEmail, string userName, string? reason) =>
            SendTemplateAsync(
                toEmail,
                "Action needed on your Upstart profile",
                "ProfileReverted.html",
                new Dictionary<string, string?>
                {
                    ["user_name"] = userName,
                    ["reason"] = TextOrDefault(reason, DefaultReason),
                });

        public Task SendItemApprovalEmailAsync(
            string toEmail,
            string userName,
            string itemName,
            bool isApproved,
            string? reason) =>
            SendTemplateAsync(
                toEmail,
                isApproved ? $"\"{itemName}\" was approved" : $"\"{itemName}\" needs changes",
                isApproved ? "ItemApproved.html" : "ItemRejected.html",
                new Dictionary<string, string?>
                {
                    ["user_name"] = userName,
                    ["item_name"] = itemName,
                    ["reason"] = TextOrDefault(reason, DefaultReason),
                });

        public Task SendPaymentStatusEmailAsync(
            string toEmail,
            string userName,
            string reference,
            decimal amount,
            bool isApproved,
            string? reason) =>
            SendTemplateAsync(
                toEmail,
                isApproved ? $"Payment {reference} approved" : $"Payment {reference} declined",
                isApproved ? "PaymentApproved.html" : "PaymentDeclined.html",
                new Dictionary<string, string?>
                {
                    ["user_name"] = userName,
                    ["reference"] = reference,
                    ["amount"] = amount.ToString("N2"),
                    ["reason"] = TextOrDefault(reason, DefaultReason),
                });

        public Task<bool> SendPasswordResetOtpEmailAsync(string toEmail, string otp, int expiryMinutes) =>
            SendTemplateAsync(
                toEmail,
                "Your Upstart password reset code",
                "PasswordResetOtp.html",
                new Dictionary<string, string?>
                {
                    ["otp"] = otp,
                    ["expiry_minutes"] = expiryMinutes.ToString(),
                });

        public Task<bool> SendSignupOtpEmailAsync(string toEmail, string otp, int expiryMinutes) =>
            SendTemplateAsync(
                toEmail,
                "Your Upstart verification code",
                "SignupOtp.html",
                new Dictionary<string, string?>
                {
                    ["otp"] = otp,
                    ["expiry_minutes"] = expiryMinutes.ToString(),
                });

        public Task<bool> SendTemporaryPasswordEmailAsync(string toEmail, string temporaryPassword, int expiryMinutes) =>
            SendTemplateAsync(
                toEmail,
                "Your Upstart temporary password",
                "TemporaryPassword.html",
                new Dictionary<string, string?>
                {
                    ["temporary_password"] = temporaryPassword,
                    ["expiry_minutes"] = expiryMinutes.ToString(),
                    ["login_url"] = GetLoginUrl(),
                });

        public Task<bool> SendWelcomeEmailAsync(string toEmail, string firstName, string role) =>
            SendTemplateAsync(
                toEmail,
                "Welcome to Upstart",
                "Welcome.html",
                new Dictionary<string, string?>
                {
                    ["first_name"] = firstName,
                    ["role"] = role,
                });

        public Task<bool> SendPlatformUsernameEmailAsync(string toEmail, string firstName, string platformUserName) =>
            SendTemplateAsync(
                toEmail,
                "Your Upstart username",
                "PlatformUsername.html",
                new Dictionary<string, string?>
                {
                    ["first_name"] = firstName,
                    ["platform_username"] = platformUserName,
                });

        public Task<bool> SendAccountCredentialsEmailAsync(
            string toEmail,
            string firstName,
            string role,
            string platformUserName,
            string temporaryPassword) =>
            SendTemplateAsync(
                toEmail,
                "Your Upstart account credentials",
                "AccountCredentials.html",
                new Dictionary<string, string?>
                {
                    ["first_name"] = firstName,
                    ["role"] = role,
                    ["platform_username"] = platformUserName,
                    ["temporary_password"] = temporaryPassword,
                    ["login_url"] = GetLoginUrl(),
                });

        public Task<bool> SendAccountWelcomeCredentialsEmailAsync(
            string toEmail,
            string firstName,
            string role,
            string platformUserName,
            string plainPassword,
            bool createdByAdmin) =>
            SendTemplateAsync(
                toEmail,
                "Welcome to Upstart — your account details",
                createdByAdmin ? "AccountWelcomeCredentialsAdmin.html" : "AccountWelcomeCredentials.html",
                new Dictionary<string, string?>
                {
                    ["first_name"] = firstName,
                    ["role"] = role,
                    ["platform_username"] = platformUserName,
                    ["password"] = plainPassword,
                });

        public Task<bool> SendLoginAlertEmailAsync(
            string toEmail,
            string displayName,
            DateTime loggedInAtUtc,
            string? ipAddress)
        {
            var utc = DateTime.SpecifyKind(loggedInAtUtc, DateTimeKind.Utc);
            var localTime = ConvertToPakistanTime(utc);

            return SendTemplateAsync(
                toEmail,
                "Upstart login alert",
                "LoginAlert.html",
                new Dictionary<string, string?>
                {
                    ["display_name"] = displayName,
                    ["login_time_local"] = localTime.ToString("dddd, dd MMMM yyyy 'at' hh:mm:ss tt"),
                    ["login_time_utc"] = utc.ToString("yyyy-MM-dd HH:mm:ss") + " UTC",
                    ["ip_address"] = string.IsNullOrWhiteSpace(ipAddress) ? "Unknown" : ipAddress.Trim(),
                });
        }

        private static DateTime ConvertToPakistanTime(DateTime utc)
        {
            foreach (var id in new[] { "Pakistan Standard Time", "Asia/Karachi" })
            {
                try
                {
                    var zone = TimeZoneInfo.FindSystemTimeZoneById(id);
                    return TimeZoneInfo.ConvertTimeFromUtc(utc, zone);
                }
                catch (TimeZoneNotFoundException)
                {
                }
                catch (InvalidTimeZoneException)
                {
                }
            }

            // PKT is UTC+5 year-round.
            return utc.AddHours(5);
        }

        public Task<bool> SendConnectionRequestEmailAsync(
            string toEmail,
            string recipientName,
            string requesterName,
            string? introMessage)
        {
            var hasIntro = !string.IsNullOrWhiteSpace(introMessage);
            var values = new Dictionary<string, string?>
            {
                ["recipient_name"] = recipientName,
                ["requester_name"] = requesterName,
            };
            if (hasIntro)
            {
                values["intro_message"] = introMessage!.Trim();
            }

            return SendTemplateAsync(
                toEmail,
                $"{requesterName} sent you a connection request on Upstart",
                hasIntro ? "ConnectionRequestWithIntro.html" : "ConnectionRequest.html",
                values);
        }

        public Task<bool> SendConnectionAcceptedEmailAsync(string toEmail, string requesterName, string accepterName) =>
            SendTemplateAsync(
                toEmail,
                $"{accepterName} accepted your connection request",
                "ConnectionAccepted.html",
                new Dictionary<string, string?>
                {
                    ["requester_name"] = requesterName,
                    ["accepter_name"] = accepterName,
                });

        public Task SendLowStockAlertEmailAsync(
            string toEmail,
            string recipientName,
            string productName,
            int currentQuantity,
            int threshold,
            string? vendorOwnerName = null)
        {
            var isAdminCopy = !string.IsNullOrWhiteSpace(vendorOwnerName);
            var values = new Dictionary<string, string?>
            {
                ["recipient_name"] = recipientName,
                ["product_name"] = productName,
                ["current_quantity"] = currentQuantity.ToString(),
                ["threshold"] = threshold.ToString(),
            };
            if (isAdminCopy)
            {
                values["vendor_name"] = vendorOwnerName;
            }

            return SendTemplateAsync(
                toEmail,
                $"Low Stock Alert – Restocking Required for {productName}",
                isAdminCopy ? "LowStockAlertAdmin.html" : "LowStockAlertVendor.html",
                values);
        }

        public Task SendNewOrderPaymentProofEmailAsync(
            string toEmail,
            string providerName,
            string orderNumber,
            decimal amount) =>
            SendTemplateAsync(
                toEmail,
                "New Order Received – Payment Proof Awaiting Approval",
                "NewOrderPaymentProof.html",
                new Dictionary<string, string?>
                {
                    ["provider_name"] = providerName,
                    ["order_number"] = orderNumber,
                    ["amount"] = amount.ToString("N2"),
                });

        public Task SendOrderOutForDeliveryEmailAsync(string toEmail, string userName, string orderNumber) =>
            SendTemplateAsync(
                toEmail,
                $"Order {orderNumber} is out for delivery",
                "OrderOutForDelivery.html",
                new Dictionary<string, string?>
                {
                    ["user_name"] = userName,
                    ["order_number"] = orderNumber,
                });

        public Task SendOrderReceivedEmailAsync(string toEmail, string userName, string orderNumber) =>
            SendTemplateAsync(
                toEmail,
                $"Order {orderNumber} was marked received",
                "OrderReceived.html",
                new Dictionary<string, string?>
                {
                    ["user_name"] = userName,
                    ["order_number"] = orderNumber,
                });

        public Task<bool> SendInquiryEmailAsync(
            string toEmail,
            string recipientName,
            string senderName,
            string subject,
            string category,
            string message) =>
            SendTemplateAsync(
                toEmail,
                $"New inquiry: {subject}",
                "Inquiry.html",
                new Dictionary<string, string?>
                {
                    ["recipient_name"] = recipientName,
                    ["sender_name"] = senderName,
                    ["category"] = category,
                    ["subject"] = subject,
                    ["message"] = message,
                });

        public Task<bool> SendInquiryReplyEmailAsync(
            string toEmail,
            string recipientName,
            string replierName,
            string subject,
            string replyMessage) =>
            SendTemplateAsync(
                toEmail,
                $"Reply to your inquiry: {subject}",
                "InquiryReply.html",
                new Dictionary<string, string?>
                {
                    ["recipient_name"] = recipientName,
                    ["replier_name"] = replierName,
                    ["subject"] = subject,
                    ["reply_message"] = replyMessage,
                });

        public Task<bool> SendBookingStatusEmailAsync(
            string toEmail,
            string recipientName,
            string otherPartyName,
            string status,
            DateTime scheduledAt,
            string? notes) =>
            SendTemplateAsync(
                toEmail,
                $"Mentor booking {status}: {scheduledAt:yyyy-MM-dd HH:mm} UTC",
                "BookingStatus.html",
                new Dictionary<string, string?>
                {
                    ["recipient_name"] = recipientName,
                    ["other_party_name"] = otherPartyName,
                    ["status"] = status,
                    ["scheduled_at"] = scheduledAt.ToString("u"),
                    ["notes"] = TextOrDefault(notes, DefaultNotes),
                });

        public Task<bool> SendBookingRescheduledEmailAsync(
            string toEmail,
            string recipientName,
            string otherPartyName,
            DateTime previousScheduledAt,
            DateTime newScheduledAt,
            string? notes)
        {
            var pkt = TimeSpan.FromHours(5);
            var previousPkt = previousScheduledAt.Kind == DateTimeKind.Utc
                ? previousScheduledAt + pkt
                : DateTime.SpecifyKind(previousScheduledAt, DateTimeKind.Utc) + pkt;
            var newPkt = newScheduledAt.Kind == DateTimeKind.Utc
                ? newScheduledAt + pkt
                : DateTime.SpecifyKind(newScheduledAt, DateTimeKind.Utc) + pkt;

            return SendTemplateAsync(
                toEmail,
                $"Session rescheduled: {newPkt:yyyy-MM-dd HH:mm} PKT",
                "BookingRescheduled.html",
                new Dictionary<string, string?>
                {
                    ["recipient_name"] = recipientName,
                    ["other_party_name"] = otherPartyName,
                    ["previous_time"] = $"{previousPkt:yyyy-MM-dd HH:mm} PKT",
                    ["new_time"] = $"{newPkt:yyyy-MM-dd HH:mm} PKT",
                    ["notes"] = TextOrDefault(notes, DefaultNotes),
                });
        }

        private async Task<bool> SendTemplateAsync(
            string toEmail,
            string subject,
            string templateFileName,
            IReadOnlyDictionary<string, string?> values)
        {
            string html;
            try
            {
                html = Render(templateFileName, values);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to render email template {Template} for \"{Subject}\".", templateFileName, subject);
                return false;
            }

            return await TrySendAsync(toEmail, subject, html).ConfigureAwait(false);
        }

        private string Render(string templateFileName, IReadOnlyDictionary<string, string?> values)
        {
            var html = LoadTemplate(templateFileName);
            foreach (var pair in values)
            {
                html = html.Replace(
                    $"{{{{{pair.Key}}}}}",
                    WebUtility.HtmlEncode(pair.Value ?? string.Empty),
                    StringComparison.Ordinal);
            }

            return html;
        }

        private string LoadTemplate(string templateFileName)
        {
            return _templateCache.GetOrAdd(templateFileName, name =>
            {
                var candidates = new[]
                {
                    Path.Combine(_env.ContentRootPath ?? string.Empty, "Templates", "Email", name),
                    Path.Combine(AppContext.BaseDirectory, "Templates", "Email", name),
                    Path.Combine(_env.ContentRootPath ?? string.Empty, "bin", "Debug", "net9.0", "Templates", "Email", name),
                    Path.Combine(Directory.GetCurrentDirectory(), "Templates", "Email", name),
                };

                foreach (var path in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
                    {
                        _logger.LogInformation("Loaded email template {Template} from {Path}.", name, path);
                        return File.ReadAllText(path);
                    }
                }

                _logger.LogError(
                    "Email template missing: {Template}. Searched: {Paths}",
                    name,
                    string.Join(" | ", candidates));
                throw new FileNotFoundException($"Email template not found: {name}");
            });
        }

        private string GetLoginUrl()
        {
            var baseUrl = (_configuration["Frontend:BaseUrl"] ?? "http://localhost:5173").TrimEnd('/');
            return $"{baseUrl}/login";
        }

        private static string TextOrDefault(string? value, string fallback) =>
            string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

        private async Task<bool> TrySendAsync(string toEmail, string subject, string htmlBody)
        {
            if (string.IsNullOrWhiteSpace(toEmail))
            {
                _logger.LogWarning("Skipping email \"{Subject}\": no recipient address.", subject);
                return false;
            }

            if (IsNonDeliverablePlaceholderAddress(toEmail))
            {
                _logger.LogDebug(
                    "Suppressed SMTP send \"{Subject}\" to placeholder recipient {Recipient}.",
                    subject,
                    toEmail);
                return true;
            }

            if (!_settings.IsConfigured)
            {
                _logger.LogError(
                    "Skipping email \"{Subject}\": SmtpSettings incomplete (Server/Port/SenderEmail/Username/Password required).",
                    subject);
                return false;
            }

            var attempts = Math.Max(1, _settings.MaxAttempts);
            Exception? lastError = null;

            for (var attempt = 1; attempt <= attempts; attempt++)
            {
                try
                {
                    var message = new MimeMessage();
                    message.From.Add(new MailboxAddress(
                        string.IsNullOrWhiteSpace(_settings.SenderName) ? "Upstart" : _settings.SenderName,
                        _settings.SenderEmail));
                    message.To.Add(MailboxAddress.Parse(toEmail.Trim()));
                    message.Subject = subject;

                    var builder = new BodyBuilder { HtmlBody = htmlBody };
                    TryAttachLogo(builder);
                    message.Body = builder.ToMessageBody();

                    using var client = new SmtpClient
                    {
                        Timeout = Math.Clamp(_settings.TimeoutMs, 5000, 120000)
                    };

                    // Brevo / most transactional SMTP: STARTTLS on 587, SSL on 465.
                    var secure =
                        _settings.Port == 465
                            ? SecureSocketOptions.SslOnConnect
                            : SecureSocketOptions.StartTls;

                    await client.ConnectAsync(_settings.Server, _settings.Port, secure).ConfigureAwait(false);

                    if (!string.IsNullOrWhiteSpace(_settings.Username))
                    {
                        await client.AuthenticateAsync(_settings.Username, _settings.Password).ConfigureAwait(false);
                    }

                    await client.SendAsync(message).ConfigureAwait(false);
                    await client.DisconnectAsync(true).ConfigureAwait(false);

                    _logger.LogInformation(
                        "Email \"{Subject}\" sent to {Recipient} (attempt {Attempt}/{Attempts}).",
                        subject,
                        toEmail,
                        attempt,
                        attempts);
                    return true;
                }
                catch (Exception ex)
                {
                    lastError = ex;
                    _logger.LogWarning(
                        ex,
                        "SMTP attempt {Attempt}/{Attempts} failed for \"{Subject}\" → {Recipient} via {Server}:{Port}.",
                        attempt,
                        attempts,
                        subject,
                        toEmail,
                        _settings.Server,
                        _settings.Port);

                    if (attempt < attempts)
                    {
                        await Task.Delay(TimeSpan.FromMilliseconds(400 * attempt)).ConfigureAwait(false);
                    }
                }
            }

            _logger.LogError(
                lastError,
                "Failed to send email \"{Subject}\" to {Recipient} via {Server}:{Port} after {Attempts} attempt(s).",
                subject,
                toEmail,
                _settings.Server,
                _settings.Port,
                attempts);
            return false;
        }

        private static bool IsNonDeliverablePlaceholderAddress(string email)
        {
            var trimmed = email.Trim();
            var at = trimmed.LastIndexOf('@');
            if (at < 0 || at >= trimmed.Length - 1)
            {
                return false;
            }

            var domain = trimmed[(at + 1)..].TrimEnd('.').ToLowerInvariant();
            if (domain is "example.com"
                or "example.org"
                or "example.net"
                or "example.edu"
                or "test.com"
                or "localhost"
                or "invalid"
                or "local"
                or "test")
            {
                return true;
            }

            return domain.EndsWith(".example.com", StringComparison.Ordinal)
                || domain.EndsWith(".example.org", StringComparison.Ordinal)
                || domain.EndsWith(".example.net", StringComparison.Ordinal)
                || domain.EndsWith(".example.edu", StringComparison.Ordinal)
                || domain.EndsWith(".test.com", StringComparison.Ordinal);
        }

        private void TryAttachLogo(BodyBuilder builder)
        {
            var logoPath = ResolveLogoPath();
            if (logoPath is null)
            {
                _logger.LogWarning("Upstart logo not found for email embedding; sending without inline logo.");
                return;
            }

            try
            {
                var contentType = DetectImageContentType(logoPath);
                // Explicit media type so clients treat this as an inline image, not a generic attachment.
                var linked = builder.LinkedResources.Add(logoPath, contentType);
                linked.ContentId = LogoContentId;
                linked.ContentDisposition = new ContentDisposition(ContentDisposition.Inline)
                {
                    FileName = Path.GetFileName(logoPath),
                };
                if (linked is MimePart part)
                {
                    part.ContentTransferEncoding = ContentEncoding.Base64;
                }
                _logger.LogInformation(
                    "Embedded Upstart logo from {LogoPath} as cid:{ContentId} ({MediaType}/{MediaSubtype}).",
                    logoPath,
                    LogoContentId,
                    contentType.MediaType,
                    contentType.MediaSubtype);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not attach Upstart logo to email from {LogoPath}.", logoPath);
            }
        }

        private static ContentType DetectImageContentType(string path)
        {
            try
            {
                Span<byte> header = stackalloc byte[12];
                using var stream = File.OpenRead(path);
                var read = stream.Read(header);
                if (read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
                {
                    return new ContentType("image", "jpeg");
                }

                if (read >= 8
                    && header[0] == 0x89
                    && header[1] == 0x50
                    && header[2] == 0x4E
                    && header[3] == 0x47)
                {
                    return new ContentType("image", "png");
                }

                if (read >= 6
                    && header[0] == (byte)'G'
                    && header[1] == (byte)'I'
                    && header[2] == (byte)'F')
                {
                    return new ContentType("image", "gif");
                }

                if (read >= 12
                    && header[0] == (byte)'R'
                    && header[1] == (byte)'I'
                    && header[2] == (byte)'F'
                    && header[3] == (byte)'F'
                    && header[8] == (byte)'W'
                    && header[9] == (byte)'E'
                    && header[10] == (byte)'B'
                    && header[11] == (byte)'P')
                {
                    return new ContentType("image", "webp");
                }
            }
            catch
            {
                // Fall through to extension-based guess.
            }

            var ext = Path.GetExtension(path);
            if (ext.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
                || ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase))
            {
                return new ContentType("image", "jpeg");
            }

            if (ext.Equals(".gif", StringComparison.OrdinalIgnoreCase))
            {
                return new ContentType("image", "gif");
            }

            if (ext.Equals(".webp", StringComparison.OrdinalIgnoreCase))
            {
                return new ContentType("image", "webp");
            }

            return new ContentType("image", "png");
        }

        private string? ResolveLogoPath()
        {
            var candidates = new[]
            {
                Path.Combine(_env.WebRootPath ?? string.Empty, "images", "upstart-logo.png"),
                Path.Combine(_env.ContentRootPath ?? string.Empty, "wwwroot", "images", "upstart-logo.png"),
                Path.Combine(_env.ContentRootPath ?? string.Empty, "Assets", "Email", "upstart-logo.png"),
                Path.Combine(AppContext.BaseDirectory, "Assets", "Email", "upstart-logo.png"),
                Path.Combine(AppContext.BaseDirectory, "wwwroot", "images", "upstart-logo.png"),
                Path.Combine(Directory.GetCurrentDirectory(), "Assets", "Email", "upstart-logo.png"),
                Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "upstart-logo.png"),
            };

            foreach (var path in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
                {
                    return path;
                }
            }

            return null;
        }
    }
}
