using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Upstart.Models.Platform;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/connections")]
    [Authorize]
    public class ConnectionsController : ControllerBase
    {
        private readonly IConnectionService _connectionService;

        public ConnectionsController(IConnectionService connectionService)
        {
            _connectionService = connectionService;
        }

        [HttpPost]
        [HttpPost("request")]
        [HttpPost("requests")]
        public async Task<IActionResult> SendRequest([FromBody] CreateConnectionRequest request)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var connection = await _connectionService.SendRequestAsync(userId, request ?? new CreateConnectionRequest());

                return Ok(new { success = true, connection, request = connection });
            }
            catch (InvalidOperationException ex)
            {
                var conflict = ex.Message.Contains("already", StringComparison.OrdinalIgnoreCase);

                return conflict ? Conflict(new { success = false, message = ex.Message }) : BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpGet("incoming")]
        [HttpGet("requests/incoming")]
        public async Task<IActionResult> GetIncoming()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var items = await _connectionService.GetIncomingPendingAsync(userId);

            return Ok(new { count = items.Count, items, requests = items });
        }

        [HttpGet("outgoing")]
        [HttpGet("requests/outgoing")]
        public async Task<IActionResult> GetOutgoing()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var items = await _connectionService.GetOutgoingPendingAsync(userId);

            return Ok(new { count = items.Count, items, requests = items });
        }

        [HttpGet]
        [HttpGet("me")]
        [HttpGet("connected")]
        [HttpGet("accepted")]
        public async Task<IActionResult> GetMyConnections()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var items = await _connectionService.GetMyConnectionsAsync(userId);

            return Ok(new { count = items.Count, items, connections = items });
        }

        [HttpGet("status/{otherUserId}")]
        public async Task<IActionResult> GetStatus(string otherUserId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var status = await _connectionService.GetRelationshipStatusAsync(userId, otherUserId);

            return Ok(status);
        }

        [HttpPost("status/batch")]
        public async Task<IActionResult> GetStatusBatch([FromBody] ConnectionStatusBatchRequest request)
        {
            const int maxUsers = 500;
            if (request.UserIds.Count > maxUsers)
            {
                return BadRequest(new { success = false, message = $"Request at most {maxUsers} users at a time." });
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var items = await _connectionService.GetRelationshipStatusesAsync(userId, request.UserIds);

            return Ok(new { count = items.Count, items, statuses = items });
        }

        [HttpPost("{connectionId:int}/revoke")]
        public async Task<IActionResult> Revoke(int connectionId)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var connection = await _connectionService.RevokeAsync(userId, connectionId);

                return Ok(new { success = true, connection, request = connection });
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

        [HttpPost("{connectionId:int}/accept")]
        [HttpPost("requests/{connectionId:int}/accept")]
        [HttpPut("requests/{connectionId:int}/accept")]
        public async Task<IActionResult> Accept(int connectionId)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var connection = await _connectionService.AcceptAsync(userId, connectionId);

                return Ok(new { success = true, connection, request = connection });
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

        [HttpPost("{connectionId:int}/decline")]
        [HttpPost("requests/{connectionId:int}/decline")]
        [HttpPut("requests/{connectionId:int}/decline")]
        public async Task<IActionResult> Decline(int connectionId)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var connection = await _connectionService.DeclineAsync(userId, connectionId);

                return Ok(new { success = true, connection, request = connection });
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

        [HttpPost("{connectionId:int}/cancel")]
        [HttpPost("requests/{connectionId:int}/cancel")]
        [HttpDelete("requests/{connectionId:int}")]
        public async Task<IActionResult> Cancel(int connectionId)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                var connection = await _connectionService.CancelAsync(userId, connectionId);

                return Ok(new { success = true, connection, request = connection });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                // Missing id / already handled elsewhere should be 404, not a generic 400.
                if (ex.Message.Contains("not found", StringComparison.OrdinalIgnoreCase))
                {
                    return NotFound(new { success = false, message = ex.Message });
                }

                return BadRequest(new { success = false, message = ex.Message });
            }
        }
    }
}
