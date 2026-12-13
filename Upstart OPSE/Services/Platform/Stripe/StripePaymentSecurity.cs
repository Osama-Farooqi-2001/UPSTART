using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Stripe.Checkout;
using Upstart.Entities;
using Upstart.Models.Platform;

namespace Upstart.Services.Platform.StripeSecurity
{
    public interface IStripeCheckoutRateLimiter
    {
        bool TryAcquire(string userId);
    }

    /// <summary>Per-buyer throttle for Stripe checkout + confirm (abuse / card-testing protection).</summary>
    public sealed class StripeCheckoutRateLimiter : IStripeCheckoutRateLimiter
    {
        private readonly IMemoryCache _cache;
        private const int LimitPerMinute = 8;

        public StripeCheckoutRateLimiter(IMemoryCache cache) => _cache = cache;

        public bool TryAcquire(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return false;
            }

            var key = $"stripe:rl:{userId}:{DateTime.UtcNow:yyyyMMddHHmm}";
            var count = _cache.GetOrCreate(key, e =>
            {
                e.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2);
                return 0;
            });

            if (count >= LimitPerMinute)
            {
                return false;
            }

            _cache.Set(key, count + 1, TimeSpan.FromMinutes(2));
            return true;
        }
    }

    /// <summary>
    /// Industry-style Stripe guards for FYP sandbox: test keys only, return-URL allowlist,
    /// amount/currency binding, metadata integrity, webhook event de-dupe.
    /// </summary>
    public static class StripePaymentSecurity
    {
        private static readonly ConcurrentDictionary<string, byte> ProcessedEvents = new(StringComparer.Ordinal);

        public static void AssertConfiguredForSandbox(StripeSettings settings)
        {
            if (string.IsNullOrWhiteSpace(settings.SecretKey)
                || !settings.SecretKey.StartsWith("sk_", StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Stripe SecretKey is missing. Set Stripe:SecretKey or env STRIPE_SECRET_KEY (sk_test_…).");
            }

            if (settings.RequireTestMode)
            {
                if (!settings.SecretKey.StartsWith("sk_test_", StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        "Stripe RequireTestMode is on — only sk_test_ secret keys are allowed (no live sk_live_).");
                }

                if (!string.IsNullOrWhiteSpace(settings.PublishableKey)
                    && !settings.PublishableKey.StartsWith("pk_test_", StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        "Stripe RequireTestMode is on — PublishableKey must be pk_test_.");
                }
            }

            if (!string.IsNullOrWhiteSpace(settings.PublishableKey)
                && settings.PublishableKey.StartsWith("sk_", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("PublishableKey must be a pk_ key, never a secret key.");
            }
        }

        public static void AssertWebhookSecret(StripeSettings settings, bool isDevelopment)
        {
            if (!string.IsNullOrWhiteSpace(settings.WebhookSecret))
            {
                if (settings.RequireTestMode
                    && !settings.WebhookSecret.StartsWith("whsec_", StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("Stripe WebhookSecret must start with whsec_.");
                }

                return;
            }

            if (!isDevelopment && settings.RequireWebhookInProduction)
            {
                throw new InvalidOperationException(
                    "Stripe WebhookSecret is required outside Development. Set Stripe:WebhookSecret or STRIPE_WEBHOOK_SECRET.");
            }
        }

        public static string Currency(StripeSettings settings) =>
            string.IsNullOrWhiteSpace(settings.Currency)
                ? "pkr"
                : settings.Currency.Trim().ToLowerInvariant();

        /// <summary>Amount Stripe expects in the smallest currency unit (paisa for PKR).</summary>
        public static long AmountMinorUnits(PlatformOrder order)
        {
            var total = order.TotalAmount > 0
                ? order.TotalAmount
                : order.PriceSnapshot * Math.Max(1, order.Quantity);
            if (total <= 0)
            {
                throw new InvalidOperationException("Order total must be greater than zero for card payment.");
            }

            return (long)decimal.Round(total * 100m, 0, MidpointRounding.AwayFromZero);
        }

        public static string ResolveReturnUrl(
            string? requested,
            string configuredFallback,
            int orderId,
            StripeSettings settings,
            string which)
        {
            var candidate = string.IsNullOrWhiteSpace(requested) ? configuredFallback : requested.Trim();
            if (string.IsNullOrWhiteSpace(candidate))
            {
                throw new InvalidOperationException($"{which} URL is not configured.");
            }

            if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new InvalidOperationException($"Invalid {which} URL.");
            }

            if (!IsHostAllowed(uri, settings))
            {
                throw new InvalidOperationException(
                    $"{which} URL host '{uri.Host}' is not allow-listed. Update Stripe:AllowedReturnUrlHosts.");
            }

            // Block open redirects into unexpected paths (must stay on dashboard).
            if (!uri.AbsolutePath.StartsWith("/dashboard", StringComparison.OrdinalIgnoreCase)
                && settings.RequireDashboardReturnPath)
            {
                throw new InvalidOperationException($"{which} URL must point to the /dashboard path.");
            }

            // Always land on My Orders with a payment flag so the SPA can sync Stripe → Upstart.
            var paymentFlag = which.Equals("Cancel", StringComparison.OrdinalIgnoreCase)
                ? "cancelled"
                : "success";

            return EnsureDashboardOrderReturnUrl(uri, orderId, paymentFlag);
        }

        /// <summary>
        /// Forces <c>/dashboard?view=orders&amp;payment=…&amp;orderId=…</c> so Stripe return
        /// always opens My Orders and the SPA can confirm without webhooks.
        /// </summary>
        public static string EnsureDashboardOrderReturnUrl(Uri baseUri, int orderId, string paymentFlag)
        {
            var path = string.IsNullOrWhiteSpace(baseUri.AbsolutePath) || baseUri.AbsolutePath == "/"
                ? "/dashboard"
                : baseUri.AbsolutePath;

            if (!path.StartsWith("/dashboard", StringComparison.OrdinalIgnoreCase))
                path = "/dashboard";

            var flag = string.IsNullOrWhiteSpace(paymentFlag) ? "success" : paymentFlag.Trim();
            var builder = new UriBuilder(baseUri.Scheme, baseUri.Host, baseUri.Port, path)
            {
                Query =
                    $"view=orders&payment={Uri.EscapeDataString(flag)}&orderId={orderId}"
            };
            return builder.Uri.ToString();
        }

        public static void AssertSessionMatchesOrder(Session session, PlatformOrder order, string expectedCurrency)
        {
            if (session == null)
            {
                throw new InvalidOperationException("Stripe session is missing.");
            }

            if (!string.Equals(session.Id, order.StripeCheckoutSessionId, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Stripe session does not match this order.");
            }

            if (session.Metadata != null
                && session.Metadata.TryGetValue("orderId", out var metaOrderId)
                && !string.Equals(metaOrderId, order.OrderId.ToString(), StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Stripe session metadata orderId mismatch.");
            }

            if (!string.IsNullOrWhiteSpace(session.ClientReferenceId)
                && !string.Equals(session.ClientReferenceId, order.OrderId.ToString(), StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Stripe client_reference_id mismatch.");
            }

            if (session.Metadata != null
                && session.Metadata.TryGetValue("buyerUserId", out var buyer)
                && !string.Equals(buyer, order.BuyerUserId, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Stripe session buyer binding mismatch.");
            }

            if (!string.IsNullOrWhiteSpace(session.Currency)
                && !string.Equals(session.Currency, expectedCurrency, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Stripe currency does not match the order.");
            }

            var expected = AmountMinorUnits(order);
            if (session.AmountTotal.HasValue && session.AmountTotal.Value != expected)
            {
                throw new InvalidOperationException(
                    $"Stripe amount mismatch (session {session.AmountTotal.Value} vs order {expected}). Payment was not applied.");
            }

            // Payment mode: only trust an explicitly paid session.
            if (!string.Equals(session.PaymentStatus, "paid", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Stripe payment_status is '{session.PaymentStatus}', expected 'paid'.");
            }
        }

        public static bool TryMarkEventProcessed(string? eventId)
        {
            if (string.IsNullOrWhiteSpace(eventId))
            {
                return true;
            }

            // Process-local de-dupe; DB Paid check remains the durable guard.
            return ProcessedEvents.TryAdd(eventId, 0);
        }

        public static string BuildIdempotencyKey(PlatformOrder order) =>
            $"upstart-order-{order.OrderId}-{order.OrderNumber}-{AmountMinorUnits(order)}";

        private static bool IsHostAllowed(Uri uri, StripeSettings settings)
        {
            var hosts = settings.AllowedReturnUrlHosts;
            if (hosts == null || hosts.Length == 0)
            {
                return uri.IsLoopback
                       || string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase)
                       || string.Equals(uri.Host, "127.0.0.1", StringComparison.OrdinalIgnoreCase);
            }

            return hosts.Any(h =>
                !string.IsNullOrWhiteSpace(h)
                && string.Equals(h.Trim(), uri.Host, StringComparison.OrdinalIgnoreCase));
        }

    }
}
