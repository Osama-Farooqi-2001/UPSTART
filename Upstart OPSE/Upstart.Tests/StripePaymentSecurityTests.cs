using Upstart.Entities;
using Upstart.Models.Platform;
using Upstart.Services.Platform.StripeSecurity;
using Xunit;

namespace Upstart.Tests
{
    public class StripePaymentSecurityTests
    {
        private static StripeSettings TestSettings() => new()
        {
            SecretKey = "sk_test_dummy",
            PublishableKey = "pk_test_dummy",
            RequireTestMode = true,
            AllowedReturnUrlHosts = new[] { "localhost", "127.0.0.1" },
            RequireDashboardReturnPath = true,
            SuccessUrl = "http://localhost:5173/dashboard?view=order-details&payment=success",
            CancelUrl = "http://localhost:5173/dashboard?view=order-details&payment=cancelled"
        };

        [Fact]
        public void Rejects_Live_Secret_When_RequireTestMode()
        {
            var s = TestSettings();
            s.SecretKey = "sk_live_not_allowed";
            Assert.Throws<InvalidOperationException>(() => StripePaymentSecurity.AssertConfiguredForSandbox(s));
        }

        [Fact]
        public void Rejects_Open_Redirect_Host()
        {
            var s = TestSettings();
            Assert.Throws<InvalidOperationException>(() =>
                StripePaymentSecurity.ResolveReturnUrl(
                    "https://evil.example/phish",
                    s.SuccessUrl,
                    42,
                    s,
                    "Success"));
        }

        [Fact]
        public void Allows_Localhost_Dashboard_Return()
        {
            var s = TestSettings();
            var url = StripePaymentSecurity.ResolveReturnUrl(
                "http://localhost:5173/dashboard?view=order-details&payment=success",
                s.SuccessUrl,
                99,
                s,
                "Success");
            Assert.Contains("orderId=99", url, StringComparison.Ordinal);
            Assert.Contains("payment=success", url, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("view=order-details", url, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("localhost", url, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Cancel_Return_Sets_Payment_Cancelled()
        {
            var s = TestSettings();
            var url = StripePaymentSecurity.ResolveReturnUrl(
                null,
                s.CancelUrl,
                7,
                s,
                "Cancel");
            Assert.Contains("payment=cancelled", url, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("orderId=7", url, StringComparison.Ordinal);
        }

        [Fact]
        public void Amount_Uses_Order_Total()
        {
            var order = new PlatformOrder
            {
                TotalAmount = 1500.50m,
                PriceSnapshot = 100m,
                Quantity = 2
            };
            Assert.Equal(150050, StripePaymentSecurity.AmountMinorUnits(order));
        }
    }
}
