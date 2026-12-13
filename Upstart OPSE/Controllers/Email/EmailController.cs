using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Upstart.Constants;
using Upstart.Models.Email;
using Upstart.Services.Email;

namespace Upstart.Controllers.Email
{
    [ApiController]
    [Route("api/email")]
    [Authorize(Policy = "PlatformEmail")]
    public class EmailController : ControllerBase
    {
        private readonly IEmailService _emailService;
        private readonly ILogger<EmailController> _logger;

        public EmailController(IEmailService emailService, ILogger<EmailController> logger)
        {
            _emailService = emailService;
            _logger = logger;
        }

        [HttpPost("platform-notification")]
        public async Task<IActionResult> SendPlatformNotification([FromBody] PlatformNotificationRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            await SafeSend(() => _emailService.SendPlatformNotificationEmailAsync(request.ToEmail, request.Title, request.Message));

            return Ok(new { message = "Platform notification email sent." });
        }

        [HttpPost("profile-verified")]
        public async Task<IActionResult> SendProfileVerified([FromBody] ProfileStatusEmailRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            await SafeSend(() => _emailService.SendProfileVerifiedEmailAsync(request.ToEmail, request.UserName));

            return Ok(new { message = "Profile verified email sent." });
        }

        [HttpPost("profile-reverted")]
        public async Task<IActionResult> SendProfileReverted([FromBody] ProfileStatusEmailRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            await SafeSend(() => _emailService.SendProfileRevertedEmailAsync(request.ToEmail, request.UserName, request.Reason));

            return Ok(new { message = "Profile reverted email sent." });
        }

        [HttpPost("item-approval")]
        public async Task<IActionResult> SendItemApproval([FromBody] ItemApprovalEmailRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            await SafeSend(() => _emailService.SendItemApprovalEmailAsync(
                    request.ToEmail,
                    request.UserName,
                    request.ItemName,
                    request.IsApproved,
                    request.Reason));

            return Ok(new { message = "Item approval email sent." });
        }

        [HttpPost("payment-status")]
        public async Task<IActionResult> SendPaymentStatus([FromBody] PaymentStatusEmailRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            await SafeSend(() => _emailService.SendPaymentStatusEmailAsync(
                    request.ToEmail,
                    request.UserName,
                    request.Reference,
                    request.Amount,
                    request.IsApproved,
                    request.Reason));

            return Ok(new { message = "Payment status email sent." });
        }

        private async Task SafeSend(Func<Task> sendAction)
        {
            try
            {
                await sendAction();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email from EmailController");
                throw;
            }
        }
    }
}
