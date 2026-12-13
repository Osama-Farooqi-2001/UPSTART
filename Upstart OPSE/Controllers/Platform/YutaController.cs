using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Upstart.Models.Platform;
using Upstart.Services.Platform;
using Upstart.Services.Platform.Yuta;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/ai")]
    [Authorize]
    public class YutaController : ControllerBase
    {
        private readonly IYutaAiService _yuta;
        private readonly ILogger<YutaController> _logger;

        public YutaController(IYutaAiService yuta, ILogger<YutaController> logger)
        {
            _yuta = yuta;
            _logger = logger;
        }

        /// <summary>
        /// Role is taken from JWT / server RoleService only. Body.roleContext is ignored.
        /// </summary>
        [HttpPost("yuta")]
        public async Task<IActionResult> Chat([FromBody] YutaChatRequest request, CancellationToken ct)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Message))
            {
                return BadRequest(new { message = "Message is required." });
            }

            if (request.Message.Length > YutaPolicy.MaxInputChars)
            {
                return BadRequest(new { message = "Message is too long." });
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            _logger.LogInformation( "Yuta request user={UserId} chars={Len} historyTurns={Turns}", userId,request.Message.Trim().Length,request.History?.Count ?? 0);

            try
            {
                var response = await _yuta.ChatAsync(userId, request, ct);

                _logger.LogInformation(
                    "Yuta response user={UserId} intent={Intent} role={Role} blocked={Blocked} llm={UsedLlm} degraded={Degraded} replyChars={Len}",
                    userId,
                    response.Intent,
                    response.RoleUsed,
                    response.Blocked,
                    response.UsedLlm,
                    response.Degraded,
                    response.Reply?.Length ?? 0);

                return Ok(response);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // Browser/proxy aborted the request — no body to write.
                return new EmptyResult();
            }
            catch (OperationCanceledException ex)
            {
                _logger.LogWarning(ex, "Yuta canceled for user={UserId}; returning fallback.", userId);
                return Ok(new YutaChatResponse
                {
                    Reply = YutaPolicy.ProviderUnavailable,
                    Degraded = true,
                    Intent = nameof(YutaIntent.Unknown)
                });
            }
        }

        /// <summary>Legacy endpoint — vector reindex is no longer used (live SQL only).</summary>
        [HttpPost("yuta/reindex")]
        public IActionResult Reindex() =>
            Ok(new YutaReindexResponse
            {
                ChunksTotal = 0,
                EmbeddingsEnabled = false
            });
    }
}
