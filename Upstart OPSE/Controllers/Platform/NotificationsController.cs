using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Upstart.Constants;
using Upstart.Models.Platform;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/notifications")]
    [Authorize]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationService _notificationService;

        public NotificationsController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        [HttpGet]
        public async Task<IActionResult> GetMyNotifications([FromQuery] bool unreadOnly = false)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var items = await _notificationService.GetUserNotificationsAsync(userId, unreadOnly);

            var unreadCount = await _notificationService.GetUnreadCountAsync(userId);

            return Ok(new { unreadCount, items });
        }

        [HttpGet("unread-count")]
        public async Task<IActionResult> GetUnreadCount()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var count = await _notificationService.GetUnreadCountAsync(userId);

            return Ok(new { unreadCount = count });
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetNotification(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var detail = await _notificationService.GetNotificationDetailAsync(userId, id);

            if (detail == null)
            {
                return NotFound(new { message = "Notification not found." });
            }

            return Ok(detail);
        }

        [HttpPost("{id:int}/read")]
        public async Task<IActionResult> MarkRead(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            await _notificationService.MarkAsReadAsync(userId, id);

            return Ok(new { success = true });
        }

        [HttpPost("broadcast")]
        [HttpPost("send")]
        [Authorize(Policy = "Dashboard:admin")]
        public async Task<IActionResult> Broadcast([FromBody] CreateNotificationRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Message))
            {
                return BadRequest(new { message = "Title and message are required." });
            }

            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var notification = await _notificationService.CreateAdminNotificationAsync(adminId, request);

            return Ok(new { success = true, notificationId = notification.Id, actionUrl = request.ActionUrl });
        }

        [HttpPatch("{id:int}/read")]
        public async Task<IActionResult> PatchMarkRead(int id) => await MarkRead(id);

        /// <summary>Frontend alias — sends welcome / complete-profile in-app notice.</summary>
        [HttpPost("welcome-profile")]
        public async Task<IActionResult> WelcomeProfile([FromBody] WelcomeProfileRequest request)
        {
            var userId = request.UserId;
            if (string.IsNullOrWhiteSpace(userId))
            {
                userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            }

            if (string.IsNullOrWhiteSpace(userId))
            {
                return BadRequest(new { message = "UserId is required." });
            }

            await _notificationService.SendProfileCompletionNotificationAsync(userId);

            return Ok(new { success = true, message = "Welcome notification sent." });
        }
    }

    public class WelcomeProfileRequest
    {
        public string? UserId { get; set; }
    }
}
