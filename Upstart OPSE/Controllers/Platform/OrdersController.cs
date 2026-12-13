using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Upstart.Constants;
using Upstart.Helpers;
using Upstart.Models.Platform;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/orders")]
    [Authorize]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orders;

        public OrdersController(IOrderService orders) => _orders = orders;

        /// <summary>Admin role or Super Admin claim (JWT IsSuperAdmin=true).</summary>
        private bool IsPlatformAdmin()
        {
            if (string.Equals(User.FindFirstValue("IsSuperAdmin"), "true", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (User.IsInRole(AppRoles.Admin))
            {
                return true;
            }

            // JWT claim-type mapping sometimes leaves roles under "role" / long URI types.
            foreach (var claim in User.Claims)
            {
                if (!IsRoleClaim(claim.Type))
                {
                    continue;
                }

                if (string.Equals(
                        RoleNormalizer.Normalize(claim.Value),
                        AppRoles.Admin,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsRoleClaim(string type) =>
            string.Equals(type, ClaimTypes.Role, StringComparison.OrdinalIgnoreCase)
            || string.Equals(type, "role", StringComparison.OrdinalIgnoreCase)
            || type.EndsWith("/role", StringComparison.OrdinalIgnoreCase);

        private bool CanAccessProviderOrders()
        {
            if (IsPlatformAdmin())
            {
                return true;
            }

            foreach (var role in new[]
                     {
                         AppRoles.Vendor, AppRoles.Mentor, AppRoles.Marketing, AppRoles.Courier, AppRoles.Admin
                     })
            {
                if (User.IsInRole(role))
                {
                    return true;
                }
            }

            foreach (var claim in User.Claims)
            {
                if (!IsRoleClaim(claim.Type))
                {
                    continue;
                }

                var normalized = RoleNormalizer.Normalize(claim.Value);
                if (normalized is AppRoles.Vendor or AppRoles.Mentor or AppRoles.Marketing
                    or AppRoles.Courier or AppRoles.Admin)
                {
                    return true;
                }
            }

            return false;
        }

        [HttpGet("me")]
        public async Task<IActionResult> MyOrders()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            // Platform admins managing the marketplace need the full order book here too
            // (admin SPA "Orders" / My Orders deep-links still hit this endpoint).
            if (IsPlatformAdmin())
            {
                var all = await _orders.GetProviderOrdersAsync(userId, isPlatformAdmin: true);
                return Ok(new { count = all.Count, items = all });
            }

            var items = await _orders.GetMyOrdersAsync(userId);

            return Ok(new { count = items.Count, items });
        }

        /// <summary>
        /// Vendor sales for the caller — or every marketplace order for platform Admin / Super Admin.
        /// </summary>
        [HttpGet("provider")]
        public async Task<IActionResult> ProviderOrders()
        {
            if (!CanAccessProviderOrders())
            {
                return Forbid();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var items = await _orders.GetProviderOrdersAsync(userId, IsPlatformAdmin());

            return Ok(new { count = items.Count, items });
        }

        /// <summary>Payments awaiting review: the vendor/provider's own orders, or every order for admins.</summary>
        [HttpGet("review")]
        public async Task<IActionResult> PaymentsToReview()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var items = await _orders.GetOrdersForPaymentReviewAsync(userId, IsPlatformAdmin());

            return Ok(new { count = items.Count, items });
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var isAdmin = IsPlatformAdmin();

                var order = await _orders.GetOrderAsync(userId, id, isAdmin);

                return order == null ? NotFound(new { message = "Order not found." }) : Ok(order);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateOrderRequest request)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var order = await _orders.CreateOrderAsync(userId, request);

                return Ok(order);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("{id:int}/cancel")]
        public async Task<IActionResult> Cancel(int id, [FromBody] CancelOrderRequest request)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var order = await _orders.CancelOrderAsync(userId, id, request);

                return Ok(order);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("{id:int}/ibft-proof")]
        [HttpPost("{id:int}/payment-proof")]
        [RequestSizeLimit(10_000_000)]
        public async Task<IActionResult> UploadIbft(int id, IFormFile file, [FromForm] string? notes, [FromForm] string? transactionReference)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var result = await _orders.UploadIbftProofAsync(userId, id, file, notes, transactionReference);

                return Ok(result);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("{id:int}/verify-payment")]
        public async Task<IActionResult> Verify(int id, [FromBody] VerifyPaymentRequest request)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var order = await _orders.VerifyPaymentAsync(userId, id, request);

                return Ok(order);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("{id:int}/out-for-delivery")]
        [Authorize(Roles = "Vendor,Admin")]
        public async Task<IActionResult> OutForDelivery(int id)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var order = await _orders.MarkOutForDeliveryAsync(userId, id, IsPlatformAdmin());

                return Ok(order);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("{id:int}/mark-received")]
        public async Task<IActionResult> MarkReceived(int id)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var order = await _orders.MarkOrderReceivedAsync(userId, id);

                return Ok(order);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("{id:int}/submit-payment")]
        public async Task<IActionResult> SubmitPayment(int id)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var order = await _orders.SubmitPaymentAsync(userId, id);

                return Ok(order);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("{id:int}/stripe-checkout")]
        [RequestSizeLimit(16_384)]
        public async Task<IActionResult> StripeCheckout(int id, [FromBody] StripeCheckoutRequest? urls)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var result = await _orders.CreateStripeCheckoutAsync(userId, id, urls?.SuccessUrl, urls?.CancelUrl);

                return Ok(result);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Sync Stripe → Upstart after Checkout (primary path for local demos without webhooks).
        /// Re-fetches the Checkout Session, validates amount/currency/buyer, marks order Paid
        /// and confirms any linked mentor booking. Buyer or Admin may call this.
        /// </summary>
        [HttpPost("{id:int}/stripe-confirm")]
        [HttpPost("{id:int}/stripe-sync")]
        [RequestSizeLimit(4_096)]
        public async Task<IActionResult> StripeConfirm(int id)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var isAdmin = IsPlatformAdmin();

                var order = await _orders.ConfirmStripeCheckoutAsync(userId, id, isAdmin);
                return Ok(new
                {
                    success = true,
                    synced = true,
                    message = "Stripe payment synced. Order is Paid.",
                    order
                });
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, synced = false, message = ex.Message });
            }
        }

        [HttpGet("{id:int}/invoice")]
        public async Task<IActionResult> Invoice(int id)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var isAdmin = IsPlatformAdmin();

                // Always rebuild from InvoiceTemplate.html so names (not user IDs) are current.
                var invoiceUrl = await _orders.RegenerateInvoiceAsync(userId, id, isAdmin);

                var order = await _orders.GetOrderAsync(userId, id, isAdmin);

                if (order == null)
                {
                    return NotFound(new { message = "Order not found." });
                }

                var path = _orders.GetInvoicePhysicalPath(invoiceUrl);
                if (!System.IO.File.Exists(path))
                {
                    return NotFound(new { message = "Invoice file missing." });
                }

                return PhysicalFile(path, "application/pdf", $"{order.InvoiceNumber ?? order.OrderNumber}.pdf");
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (InvalidOperationException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Stripe-signed webhook. Body must remain raw for signature verification.
        /// Configure with: stripe listen --forward-to localhost:5185/api/orders/stripe/webhook
        /// </summary>
        [HttpPost("stripe/webhook")]
        [AllowAnonymous]
        [RequestSizeLimit(512_000)]
        public async Task<IActionResult> StripeWebhook()
        {
            try
            {
                // Do not [FromBody]-bind — Stripe signature requires the exact raw payload.
                Request.EnableBuffering();

                using var reader = new StreamReader(HttpContext.Request.Body, leaveOpen: true);

                var json = await reader.ReadToEndAsync();

                HttpContext.Request.Body.Position = 0;

                var signature = Request.Headers["Stripe-Signature"].ToString();

                await _orders.HandleStripeWebhookAsync(json, signature);

                return Ok(new { received = true });
            }
            catch (InvalidOperationException ex)
            {
                // 400 so Stripe retries are visible; never echo secrets.
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
