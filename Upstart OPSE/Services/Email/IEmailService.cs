namespace Upstart.Services.Email
{
    public interface IEmailService
    {
        Task SendPlatformNotificationEmailAsync(string toEmail, string title, string message);

        Task SendProfileVerifiedEmailAsync(string toEmail, string userName);

        Task SendProfileRevertedEmailAsync(string toEmail, string userName, string? reason);

        Task SendItemApprovalEmailAsync(string toEmail, string userName, string itemName, bool isApproved, string? reason);

        Task SendPaymentStatusEmailAsync(string toEmail, string userName, string reference, decimal amount, bool isApproved, string? reason);

        /// <summary>Returns false when SMTP delivery failed so callers can fall back to a logged dev code.</summary>
        Task<bool> SendPasswordResetOtpEmailAsync(string toEmail, string otp, int expiryMinutes);

        /// <summary>Returns false when SMTP delivery failed so callers can fall back to a logged dev code.</summary>
        Task<bool> SendSignupOtpEmailAsync(string toEmail, string otp, int expiryMinutes);

        /// <summary>Emails the temporary password used after "forgot password".</summary>
        Task<bool> SendTemporaryPasswordEmailAsync(string toEmail, string temporaryPassword, int expiryMinutes);

        /// <summary>Welcome email after a successful signup / admin create (no secrets).</summary>
        Task<bool> SendWelcomeEmailAsync(string toEmail, string firstName, string role);

        /// <summary>Tells the user their generated platform username (e.g. firstname.lastname).</summary>
        Task<bool> SendPlatformUsernameEmailAsync(string toEmail, string firstName, string platformUserName);

        /// <summary>
        /// Credential email for admin-created users: username, role, temporary password, login URL.
        /// </summary>
        Task<bool> SendAccountCredentialsEmailAsync(string toEmail,string firstName,string role,string platformUserName,string temporaryPassword);

        /// <summary>
        /// First-time account email: welcome + username + password
        /// (self-signup combined template).
        /// </summary>
        Task<bool> SendAccountWelcomeCredentialsEmailAsync(string toEmail,string firstName,string role,string platformUserName,string plainPassword,bool createdByAdmin);

        /// <summary>Security notice emailed on every successful login.</summary>
        Task<bool> SendLoginAlertEmailAsync(string toEmail,string displayName,DateTime loggedInAtUtc,string? ipAddress);

        /// <summary>Email when an entrepreneur sends a connection request.</summary>
        Task<bool> SendConnectionRequestEmailAsync(string toEmail,string recipientName,string requesterName,string? introMessage);

        /// <summary>Email when a connection request is accepted.</summary>
        Task<bool> SendConnectionAcceptedEmailAsync(string toEmail,string requesterName,string accepterName);

        /// <summary>
        /// Low-stock alert for a marketplace vendor and/or platform admins.
        /// When <paramref name="forAdminCopy"/> is true, the body names the vendor that owns the product.
        /// </summary>
        Task SendLowStockAlertEmailAsync(
            string toEmail,
            string recipientName,
            string productName,
            int currentQuantity,
            int threshold,
            string? vendorOwnerName = null);

        /// <summary>New order received — payment proof awaiting provider approval.</summary>
        Task SendNewOrderPaymentProofEmailAsync(string toEmail,string providerName,string orderNumber,decimal amount);

        /// <summary>Buyer notice: order is out for delivery.</summary>
        Task SendOrderOutForDeliveryEmailAsync(string toEmail, string userName, string orderNumber);

        /// <summary>Vendor notice: buyer confirmed the order was received.</summary>
        Task SendOrderReceivedEmailAsync(string toEmail, string userName, string orderNumber);

        /// <summary>New platform inquiry / quote request.</summary>
        Task<bool> SendInquiryEmailAsync(string toEmail, string recipientName, string senderName, string subject, string category, string message);

        /// <summary>Reply posted on an inquiry.</summary>
        Task<bool> SendInquiryReplyEmailAsync(string toEmail, string recipientName, string replierName, string subject, string replyMessage);

        /// <summary>Mentor booking created / confirmed / cancelled.</summary>
        Task<bool> SendBookingStatusEmailAsync(string toEmail, string recipientName, string otherPartyName, string status, DateTime scheduledAt, string? notes);

        /// <summary>Session moved to a new time — notify mentor and entrepreneur.</summary>
        Task<bool> SendBookingRescheduledEmailAsync(
            string toEmail,
            string recipientName,
            string otherPartyName,
            DateTime previousScheduledAt,
            DateTime newScheduledAt,
            string? notes);

    }
}

