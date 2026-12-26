using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Upstart.Models.Platform;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/messages")]
    [Authorize]
    public class MessagesController : ControllerBase
    {
        private readonly IMessagingService _messaging;

        public MessagesController(IMessagingService messaging) => _messaging = messaging;

        [HttpGet("unread-count")]
        public async Task<IActionResult> UnreadCount()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var count = await _messaging.GetUnreadCountAsync(userId);
            return Ok(new { count, unreadCount = count });
        }

        [HttpGet("conversations")]
        public async Task<IActionResult> List()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var items = await _messaging.GetConversationsAsync(userId);

            return Ok(new { count = items.Count, items });
        }

        [HttpGet("conversations/{id:int}")]
        public async Task<IActionResult> Get(int id)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                return Ok(await _messaging.GetConversationAsync(userId, id));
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

        [HttpPost("conversations")]
        public async Task<IActionResult> Start([FromBody] StartConversationRequest request)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                return Ok(await _messaging.StartConversationAsync(userId, request));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("conversations/{id:int}/messages")]
        public async Task<IActionResult> Send(int id, [FromBody] SendMessageRequest request)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                return Ok(await _messaging.SendMessageAsync(userId, id, request));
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

        [HttpPost("conversations/{id:int}/read")]
        public async Task<IActionResult> MarkRead(int id)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                await _messaging.MarkReadAsync(userId, id);

                return Ok(new { success = true });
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
    }
}
