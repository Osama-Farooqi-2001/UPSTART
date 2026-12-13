using Microsoft.AspNetCore.Http;
using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public interface IOrderService
    {
        Task<OrderListItemDto> CreateOrderAsync(string buyerUserId, CreateOrderRequest request);
        Task<List<OrderListItemDto>> GetMyOrdersAsync(string userId);

        /// <summary>
        /// Orders where the caller is the provider/vendor (excludes their own purchases).
        /// When <paramref name="isPlatformAdmin"/> is true, returns all marketplace orders.
        /// </summary>
        Task<List<OrderListItemDto>> GetProviderOrdersAsync(string providerUserId, bool isPlatformAdmin = false);
        /// <summary>Orders with an IBFT proof awaiting a decision: the provider's own, or all for admins.</summary>
        Task<List<OrderListItemDto>> GetOrdersForPaymentReviewAsync(string userId, bool isAdmin);
        Task<OrderListItemDto?> GetOrderAsync(string userId, int orderId, bool isAdmin);
        Task<OrderListItemDto> CancelOrderAsync(string userId, int orderId, CancelOrderRequest request);
        Task<object> UploadIbftProofAsync(string userId, int orderId, IFormFile file, string? notes, string? transactionReference);
        Task<OrderListItemDto> VerifyPaymentAsync(string reviewerUserId, int orderId, VerifyPaymentRequest request);
        /// <summary>Vendor/admin marks marketplace order as out for delivery (notifies buyer).</summary>
        Task<OrderListItemDto> MarkOutForDeliveryAsync(string actorUserId, int orderId, bool isAdmin);
        /// <summary>Buyer confirms the order was received (gated on out-for-delivery).</summary>
        Task<OrderListItemDto> MarkOrderReceivedAsync(string buyerUserId, int orderId);
        Task<OrderListItemDto> SubmitPaymentAsync(string buyerUserId, int orderId);
        Task<object?> CreateStripeCheckoutAsync(string buyerUserId, int orderId, string? successUrl, string? cancelUrl);
        /// <summary>Buyer confirm after Stripe Checkout redirect (sandbox / when webhooks unavailable).</summary>
        /// <param name="isAdmin">Admins may sync any order (useful for demos when return URL was missed).</param>
        Task<OrderListItemDto> ConfirmStripeCheckoutAsync(string actorUserId, int orderId, bool isAdmin = false);
        Task HandleStripeWebhookAsync(string json, string signatureHeader);

        /// <summary>
        /// Background reconciliation: re-fetch open Stripe Checkout sessions and sync Paid / Failed.
        /// </summary>
        Task ReconcileStripePendingOrdersAsync(CancellationToken cancellationToken);

        Task ProcessPaymentVerificationRemindersAsync(CancellationToken cancellationToken);
        string GetInvoicePhysicalPath(string relativeUrl);
        Task<string> RegenerateInvoiceAsync(string userId, int orderId, bool isAdmin);
    }
}
