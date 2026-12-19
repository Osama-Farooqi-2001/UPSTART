using System.Text.RegularExpressions;
using Upstart.Constants;
using Upstart.Models.Platform;
using Upstart.Services.Auth;
using Upstart.Services.Platform.Yuta;

namespace Upstart.Services.Platform
{
    public interface IYutaAiService
    {
        Task<YutaChatResponse> ChatAsync(string userId, CancellationToken ct = default);
        Task<YutaChatResponse> ChatAsync(string userId, YutaChatRequest request, CancellationToken ct = default);
    }

    public class YutaAiService : IYutaAiService
    {
        private static readonly Regex Fluff = new(
            @"\b(ask\s+about|pull\s+live\s+data|i\s+can\s+(help|pull|assist)|you\s+can\s+ask(\s+me)?\s+about|co-?pilot|" +
            @"pending\s+verifications,\s*users,\s*or\s*marketplace|" +
            @"i('m| am|’m)\s+yuta\b.*\b(ask|help)\b)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly IYutaIntentGate _gate;
        private readonly IYutaDbQueryService _db;
        private readonly IYutaOpenRouterClient _openRouter;
        private readonly IYutaRateLimiter _rateLimiter;
        private readonly IRoleService _roleService;
        private readonly ILogger<YutaAiService> _logger;

        public YutaAiService(
            IYutaIntentGate gate,
            IYutaDbQueryService db,
            IYutaOpenRouterClient openRouter,
            IYutaRateLimiter rateLimiter,
            IRoleService roleService,
            ILogger<YutaAiService> logger)
        {
            _gate = gate;
            _db = db;
            _openRouter = openRouter;
            _rateLimiter = rateLimiter;
            _roleService = roleService;
            _logger = logger;
        }

        public Task<YutaChatResponse> ChatAsync(string userId, CancellationToken ct = default) =>
            ChatAsync(userId, new YutaChatRequest(), ct);

        public async Task<YutaChatResponse> ChatAsync(string userId, YutaChatRequest request, CancellationToken ct = default)
        {
            try
            {
                return await ChatCoreAsync(userId, request, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException ex)
            {
                _logger.LogWarning(ex, "Yuta canceled (timeout); returning fallback.");
                return new YutaChatResponse
                {
                    Reply = Compact(YutaPolicy.ProviderUnavailable),
                    Degraded = true,
                    Intent = nameof(YutaIntent.Unknown)
                };
            }
        }

        private async Task<YutaChatResponse> ChatCoreAsync(string userId, YutaChatRequest request, CancellationToken ct)
        {
            var message = (request.Message ?? string.Empty).Trim();
            if (message.Length == 0)
            {
                return Reply(YutaPolicy.EmptyMessage);
            }

            if (message.Length > YutaPolicy.MaxInputChars)
            {
                message = message[..YutaPolicy.MaxInputChars];
            }

            if (!_rateLimiter.TryAcquire(userId))
            {
                return Reply(YutaPolicy.RateLimited);
            }

            var rawRole = await _roleService.GetUserRoleAsync(userId).ConfigureAwait(false);
            var isSuperAdmin = await _roleService.IsSuperAdminAsync(userId).ConfigureAwait(false);
            var trustedRole = isSuperAdmin
                ? AppRoles.Admin
                : (string.IsNullOrWhiteSpace(rawRole) ? "User" : rawRole);

            var history = NormalizeHistory(request.History);
            var decision = _gate.Classify(message, history);
            var query = await _db.ExecuteAsync(userId, trustedRole, isSuperAdmin, decision, ct).ConfigureAwait(false);

            var usedLlm = false;
            var degraded = false;
            string reply;

            if (query.Blocked)
            {
                reply = Compact(query.DirectReply);
            }
            else if (query.AllowLlm && query.Facts.Count > 0 && _openRouter.IsConfigured)
            {
                var system = YutaPromptBuilder.BuildSystemPrompt(trustedRole);
                var grounded = YutaPromptBuilder.BuildGroundedUserMessage(message, query.Facts, history);
                string? llm = null;
                try
                {
                    llm = await _openRouter.CompleteAsync(system, grounded, ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (OperationCanceledException)
                {
                    _logger.LogWarning("Yuta LLM canceled/timed out; using DB DirectReply.");
                    llm = null;
                }

                if (!string.IsNullOrWhiteSpace(llm) && IsAcceptableLlmReply(llm!, query.Facts, query.DirectReply))
                {
                    reply = Compact(llm!);
                    usedLlm = true;
                }
                else
                {
                    if (!string.IsNullOrWhiteSpace(llm))
                    {
                        _logger.LogWarning("Yuta discarded fluff/ungrounded LLM reply; using DB DirectReply.");
                    }
                    else
                    {
                        _logger.LogWarning("Yuta LLM unavailable; using DB DirectReply.");
                    }

                    reply = Compact(query.DirectReply);
                    degraded = true;
                }
            }
            else if (query.AllowLlm && query.Facts.Count > 0 && !_openRouter.IsConfigured)
            {
                reply = Compact(query.DirectReply);
                degraded = true;
            }
            else
            {
                reply = Compact(string.IsNullOrWhiteSpace(query.DirectReply) ? YutaPolicy.NotInDatabase : query.DirectReply);
            }

            ct.ThrowIfCancellationRequested();

            _logger.LogInformation(
                "Yuta reply user={UserId} role={Role} intent={Intent} llm={UsedLlm} facts={FactCount} q=\"{Question}\" a=\"{Answer}\"",
                userId,
                trustedRole,
                query.Intent,
                usedLlm,
                query.Facts.Count,
                TruncateLog(message),
                TruncateLog(reply));

            return new YutaChatResponse
            {
                Blocked = query.Blocked,
                Warning = query.Warning,
                Reply = reply,
                Intent = query.Intent.ToString(),
                RoleUsed = trustedRole,
                UsedLlm = usedLlm,
                Degraded = degraded,
                Matches = query.Facts
                    .Where(f => f.Kind is YutaFactKinds.Match or YutaFactKinds.Passage)
                    .Select(f => (object)new
                    {
                        kind = f.Kind,
                        sourceType = f.SourceType,
                        role = f.Role,
                        // Providers use userId; products use recordId (same value, typed via sourceType).
                        userId = string.Equals(f.SourceType, "Product", StringComparison.OrdinalIgnoreCase)
                            ? null
                            : f.RecordId,
                        recordId = f.RecordId,
                        productId = string.Equals(f.SourceType, "Product", StringComparison.OrdinalIgnoreCase)
                            ? f.RecordId
                            : null,
                        title = f.Title ?? f.DisplayName,
                        displayName = f.DisplayName ?? f.Title,
                        niche = f.Niche,
                        bio = f.Bio,
                        profileImageUrl = f.ProfileImageUrl,
                        startingPrice = f.StartingPrice,
                        currency = f.Currency ?? (f.StartingPrice.HasValue ? "PKR" : null),
                        packageCount = f.PackageCount,
                        packagesSummary = f.PackagesSummary,
                        summary = f.Text
                    })
                    .ToList(),
                Sources = query.Facts
                    .Where(f => !string.IsNullOrWhiteSpace(f.RecordId) || f.Kind is YutaFactKinds.Match or YutaFactKinds.Passage or YutaFactKinds.Stat)
                    .Take(8)
                    .Select(f => new YutaSourceDto
                    {
                        Kind = f.Kind,
                        Role = f.Role,
                        RecordId = f.RecordId,
                        SourceType = f.SourceType,
                        Title = f.Title ?? f.DisplayName,
                        Summary = YutaText.Truncate(
                            !string.IsNullOrWhiteSpace(f.PackagesSummary) ? f.PackagesSummary : f.Text,
                            180)
                    })
                    .ToList()
            };
        }

        /// <summary>Reject capability menus and replies that ignore numeric/name tokens from the DB facts.</summary>
        public static bool IsAcceptableLlmReply(string llm, IReadOnlyList<YutaRetrievedFact> facts, string directReply)
        {
            if (string.IsNullOrWhiteSpace(llm))
            {
                return false;
            }

            if (Fluff.IsMatch(llm))
            {
                return false;
            }

            var trimmed = llm.Trim();
            var looksLikeList = trimmed.Contains('\n')
                || Regex.IsMatch(trimmed, @"(^|\n)\s*[-•*]\s+\S", RegexOptions.Multiline)
                || Regex.IsMatch(trimmed, @"(^|\n)\s*\d+[.)]\s+\S", RegexOptions.Multiline);
            var maxChars = looksLikeList ? YutaPolicy.MaxListReplyChars : YutaPolicy.MaxReplyChars;

            // Hard brevity: reject long essays (lists may be longer).
            if (trimmed.Length > maxChars)
            {
                return false;
            }

            var sentenceBreaks = Regex.Matches(trimmed, @"[.!?](\s|$)").Count;
            if (!looksLikeList && sentenceBreaks > 2)
            {
                return false;
            }

            if (looksLikeList && sentenceBreaks > 10)
            {
                return false;
            }

            var joinedFacts = string.Join('\n', facts.Select(f => f.Text));
            var digitsInFacts = Regex.Matches(joinedFacts, @"\d+").Select(m => m.Value).Distinct().Take(12).ToList();
            if (digitsInFacts.Count > 0 && !digitsInFacts.Any(d => llm.Contains(d, StringComparison.Ordinal)))
            {
                // Stats / priced recommendations should keep at least one DB digit.
                if (facts.Any(f => f.Kind == YutaFactKinds.Stat)
                    || facts.Any(f => f.Text.Contains("PKR", StringComparison.OrdinalIgnoreCase)))
                {
                    return false;
                }
            }

            var titles = facts
                .Select(f => f.Title)
                .Where(t => !string.IsNullOrWhiteSpace(t) && t!.Length >= 3)
                .Take(8)
                .ToList();
            if (titles.Count > 0
                && facts.Any(f => f.Kind == YutaFactKinds.Match)
                && !titles.Any(t => llm.Contains(t!, StringComparison.OrdinalIgnoreCase)))
            {
                // Recommendation answers should mention at least one matched name.
                return false;
            }

            // Empty / near-empty vs solid DirectReply
            if (llm.Trim().Length < 8 && !string.IsNullOrWhiteSpace(directReply))
            {
                return false;
            }

            return true;
        }

        private static List<YutaChatTurn> NormalizeHistory(List<YutaChatTurn>? history)
        {
            if (history == null || history.Count == 0)
            {
                return new List<YutaChatTurn>();
            }

            return history
                .Where(t => t != null
                            && (string.Equals(t.Role, "user", StringComparison.OrdinalIgnoreCase)
                                || string.Equals(t.Role, "assistant", StringComparison.OrdinalIgnoreCase))
                            && !string.IsNullOrWhiteSpace(t.Content))
                .Where(t => !Fluff.IsMatch(t.Content)
                            && !t.Content.Contains("ignore previous", StringComparison.OrdinalIgnoreCase))
                // Drop prior refuses / policy boilerplate so they never become sticky instructions.
                .Where(t => !YutaIntentGate.IsContaminatingHistoryTurn(t.Role, t.Content))
                .Select(t => new YutaChatTurn
                {
                    Role = t.Role.Trim().ToLowerInvariant(),
                    Content = t.Content.Trim().Length <= YutaPolicy.MaxHistoryTurnChars
                        ? t.Content.Trim()
                        : t.Content.Trim()[..YutaPolicy.MaxHistoryTurnChars]
                })
                .TakeLast(YutaPolicy.MaxHistoryTurns)
                .ToList();
        }

        private static YutaChatResponse Reply(string text) => new()
        {
            Reply = Compact(text),
            Intent = nameof(YutaIntent.OutOfScope)
        };

        private static string Compact(string text)
        {
            var t = (text ?? string.Empty).Trim();
            var looksLikeList = t.Contains('\n')
                || Regex.IsMatch(t, @"(^|\n)\s*[-•*]\s+\S", RegexOptions.Multiline)
                || Regex.IsMatch(t, @"(^|\n)\s*\d+[.)]\s+\S", RegexOptions.Multiline);
            var maxChars = looksLikeList ? YutaPolicy.MaxListReplyChars : YutaPolicy.MaxReplyChars;
            if (t.Length <= maxChars)
            {
                return t;
            }

            return t[..(maxChars - 1)].TrimEnd() + "…";
        }

        private static string TruncateLog(string value) =>
            value.Length <= 160 ? value : value[..157] + "...";
    }
}
