using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Services.Email;
using Upstart.Services.Platform;
using Xunit;

namespace Upstart.Tests
{
    public class StockAlertServiceTests
    {
        private sealed class RecordingEmail : IEmailService
        {
            public int LowStockEmails { get; private set; }
            public int LastQty { get; private set; }

            public Task SendPlatformNotificationEmailAsync(string toEmail, string title, string message) => Task.CompletedTask;
            public Task SendProfileVerifiedEmailAsync(string toEmail, string userName) => Task.CompletedTask;
            public Task SendProfileRevertedEmailAsync(string toEmail, string userName, string? reason) => Task.CompletedTask;
            public Task SendItemApprovalEmailAsync(string toEmail, string userName, string itemName, bool isApproved, string? reason) => Task.CompletedTask;
            public Task SendPaymentStatusEmailAsync(string toEmail, string userName, string reference, decimal amount, bool isApproved, string? reason) => Task.CompletedTask;
            public Task<bool> SendPasswordResetOtpEmailAsync(string toEmail, string otp, int expiryMinutes) => Task.FromResult(true);
            public Task<bool> SendSignupOtpEmailAsync(string toEmail, string otp, int expiryMinutes) => Task.FromResult(true);
            public Task<bool> SendTemporaryPasswordEmailAsync(string toEmail, string temporaryPassword, int expiryMinutes) => Task.FromResult(true);
            public Task<bool> SendWelcomeEmailAsync(string toEmail, string firstName, string role) => Task.FromResult(true);
            public Task<bool> SendPlatformUsernameEmailAsync(string toEmail, string firstName, string platformUserName) => Task.FromResult(true);
            public Task<bool> SendAccountCredentialsEmailAsync(string toEmail, string firstName, string role, string platformUserName, string temporaryPassword) => Task.FromResult(true);
            public Task<bool> SendAccountWelcomeCredentialsEmailAsync(string toEmail, string firstName, string role, string platformUserName, string plainPassword, bool createdByAdmin) => Task.FromResult(true);
            public Task<bool> SendLoginAlertEmailAsync(string toEmail, string displayName, DateTime loggedInAtUtc, string? ipAddress) => Task.FromResult(true);
            public Task<bool> SendConnectionRequestEmailAsync(string toEmail, string recipientName, string requesterName, string? introMessage) => Task.FromResult(true);
            public Task<bool> SendConnectionAcceptedEmailAsync(string toEmail, string requesterName, string accepterName) => Task.FromResult(true);
            public Task SendNewOrderPaymentProofEmailAsync(string toEmail, string providerName, string orderNumber, decimal amount) => Task.CompletedTask;
            public Task SendOrderOutForDeliveryEmailAsync(string toEmail, string userName, string orderNumber) => Task.CompletedTask;
            public Task SendOrderReceivedEmailAsync(string toEmail, string userName, string orderNumber) => Task.CompletedTask;
            public Task<bool> SendInquiryEmailAsync(string toEmail, string recipientName, string senderName, string subject, string category, string message) => Task.FromResult(true);
            public Task<bool> SendInquiryReplyEmailAsync(string toEmail, string recipientName, string replierName, string subject, string replyMessage) => Task.FromResult(true);
            public Task<bool> SendBookingStatusEmailAsync(string toEmail, string recipientName, string otherPartyName, string status, DateTime scheduledAt, string? notes) => Task.FromResult(true);
            public Task<bool> SendBookingRescheduledEmailAsync(string toEmail, string recipientName, string otherPartyName, DateTime previousScheduledAt, DateTime newScheduledAt, string? notes) => Task.FromResult(true);

            public Task SendLowStockAlertEmailAsync(
                string toEmail,
                string recipientName,
                string productName,
                int currentQuantity,
                int threshold,
                string? vendorOwnerName = null)
            {
                LowStockEmails++;
                LastQty = currentQuantity;
                return Task.CompletedTask;
            }
        }

        private static AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase("stock-alert-" + Guid.NewGuid().ToString("N"))
                .Options;
            return new AppDbContext(options);
        }

        [Fact]
        public async Task Low_Stock_Email_Sends_Once_Per_Cycle_And_Resets_On_Restock()
        {
            await using var db = CreateContext();
            var vendor = new ApplicationUser
            {
                Id = "vendor-1",
                UserName = "vendor.one",
                Email = "vendor@example.com",
                FirstName = "Ada",
                LastName = "Vendor"
            };
            db.Users.Add(vendor);

            var product = new MarketplaceItem
            {
                VendorId = vendor.Id,
                Name = "Widgets",
                CurrentQuantity = 11,
                ReservedQuantity = 0,
                StockThreshold = InventoryDefaults.LowStockThreshold,
                ManageStock = true,
                Status = ProductStatuses.Published,
                ApprovalStatus = ProductStatuses.Approved,
                IsActive = true
            };
            db.MarketplaceItems.Add(product);
            await db.SaveChangesAsync();

            var email = new RecordingEmail();
            var sut = new StockAlertService(db, email, NullLogger<StockAlertService>.Instance);

            product.CurrentQuantity = 10;
            await sut.EvaluateAfterStockChangeAsync(product);
            Assert.Equal(1, email.LowStockEmails);
            Assert.Equal(10, email.LastQty);

            product.CurrentQuantity = 5;
            await sut.EvaluateAfterStockChangeAsync(product);
            Assert.Equal(1, email.LowStockEmails);

            product.CurrentQuantity = 0;
            await sut.EvaluateAfterStockChangeAsync(product);
            Assert.Equal(1, email.LowStockEmails);

            product.CurrentQuantity = 105;
            await sut.EvaluateAfterStockChangeAsync(product);
            Assert.False((await db.StockAlertStates.AsNoTracking().FirstAsync()).AlertActive);

            product.CurrentQuantity = 10;
            await sut.EvaluateAfterStockChangeAsync(product);
            Assert.Equal(2, email.LowStockEmails);
        }

        [Fact]
        public void Inventory_Status_Labels_Match_Threshold()
        {
            var item = new MarketplaceItem
            {
                ManageStock = true,
                CurrentQuantity = 15,
                ReservedQuantity = 0,
                StockThreshold = 10
            };
            Assert.Equal("In Stock", item.InventoryStatusLabel);
            Assert.False(item.IsLowStock);

            item.CurrentQuantity = 10;
            Assert.Equal("Low Stock", item.InventoryStatusLabel);
            Assert.True(item.IsLowStock);

            item.CurrentQuantity = 0;
            Assert.Equal("Out of Stock", item.InventoryStatusLabel);
            Assert.True(item.IsOutOfStock);
            Assert.False(item.IsLowStock);
        }
    }
}
