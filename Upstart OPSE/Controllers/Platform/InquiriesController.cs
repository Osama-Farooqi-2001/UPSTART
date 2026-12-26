using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Upstart.Constants;
using Upstart.Models.Platform;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/inquiries")]
    public class InquiriesController : ControllerBase
    {
        private readonly IInquiryService _inquiryService;

        public InquiriesController(IInquiryService inquiryService)
        {
            _inquiryService = inquiryService;
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Create([FromBody] CreateInquiryRequest request)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                var item = await _inquiryService.CreateAsync(userId, request ?? new CreateInquiryRequest());

                return Ok(new { success = true, inquiry = item, item });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("quote")]
        [Authorize(Roles = "Entrepreneur")]
        public async Task<IActionResult> CreateQuote([FromBody] CreateQuoteInquiryRequest request)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var item = await _inquiryService.CreateQuoteAsync(userId, request ?? new CreateQuoteInquiryRequest());

                return Ok(new { success = true, inquiry = item, item });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpGet("mine")]
        [Authorize]
        public async Task<IActionResult> Mine()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var items = await _inquiryService.GetMineAsync(userId);

            return Ok(new { count = items.Count, items });
        }

        [HttpGet("inbox")]
        [Authorize]
        public async Task<IActionResult> Inbox()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var items = await _inquiryService.GetInboxAsync(userId, IsAdmin());

            return Ok(new { count = items.Count, items });
        }

        [HttpGet("threads")]
        [Authorize]
        public async Task<IActionResult> Threads()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var items = await _inquiryService.GetThreadsAsync(userId, IsAdmin());

            return Ok(new { count = items.Count, items });
        }

        [HttpGet("unread-count")]
        [Authorize]
        public async Task<IActionResult> UnreadCount()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var count = await _inquiryService.GetUnreadCountAsync(userId, IsAdmin());
            return Ok(new { count, unreadCount = count });
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public async Task<IActionResult> Detail(int id)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var item = await _inquiryService.GetDetailAsync(userId, id, IsAdmin());

                return Ok(new { success = true, inquiry = item, item });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("{id:int}/read")]
        [Authorize]
        public async Task<IActionResult> MarkRead(int id)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
                await _inquiryService.MarkReadAsync(userId, id, IsAdmin());
                return Ok(new { success = true });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("{id:int}/reply")]
        [Authorize]
        public async Task<IActionResult> Reply(int id, [FromBody] ReplyInquiryRequest request)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var item = await _inquiryService.ReplyAsync(userId, id, request ?? new ReplyInquiryRequest(), IsAdmin());

                return Ok(new { success = true, inquiry = item, item });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        private bool IsAdmin() => User.IsInRole(AppRoles.Admin) || string.Equals(User.FindFirstValue("is_super_admin"), "true", StringComparison.OrdinalIgnoreCase);
    }
}
