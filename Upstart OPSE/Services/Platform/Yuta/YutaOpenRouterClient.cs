using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Upstart.Models.Platform;

namespace Upstart.Services.Platform.Yuta
{
    public interface IYutaOpenRouterClient
    {
        Task<string?> CompleteAsync(string systemPrompt, string userMessage, CancellationToken ct = default);
        bool IsConfigured { get; }
    }

    public class YutaOpenRouterClient : IYutaOpenRouterClient
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly OpenRouterSettings _settings;
        private readonly ILogger<YutaOpenRouterClient> _logger;

        public YutaOpenRouterClient(
            IHttpClientFactory httpClientFactory,
            IOptions<OpenRouterSettings> settings,
            ILogger<YutaOpenRouterClient> logger)
        {
            _httpClientFactory = httpClientFactory;
            _settings = settings.Value;
            _logger = logger;
        }

        public bool IsConfigured => !string.IsNullOrWhiteSpace(ResolveApiKey());

        public async Task<string?> CompleteAsync(string systemPrompt, string userMessage, CancellationToken ct = default)
        {
            var apiKey = ResolveApiKey();
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                return null;
            }

            // Dedicated timeout — do not rely only on HttpClient.Timeout (that surfaces as TaskCanceledException).
            var seconds = _settings.TimeoutSeconds > 0 ? Math.Clamp(_settings.TimeoutSeconds, 5, 120) : 60;
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(seconds));

            try
            {
                var client = _httpClientFactory.CreateClient("OpenRouter");
                var payload = new
                {
                    model = string.IsNullOrWhiteSpace(_settings.Model) ? "openai/gpt-4o-mini" : _settings.Model,
                    max_tokens = _settings.MaxTokens > 0 ? Math.Min(_settings.MaxTokens, 1000) : 400,
                    temperature = 0.15,
                    messages = new object[]
                    {
                        new { role = "system", content = systemPrompt },
                        new { role = "user", content = userMessage }
                    }
                };

                using var httpRequest = new HttpRequestMessage(
                    HttpMethod.Post,
                    $"{(_settings.BaseUrl ?? "https://openrouter.ai/api/v1").TrimEnd('/')}/chat/completions");

                httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
                httpRequest.Headers.TryAddWithoutValidation("HTTP-Referer",
                    string.IsNullOrWhiteSpace(_settings.SiteUrl) ? "http://localhost:5173" : _settings.SiteUrl);
                httpRequest.Headers.TryAddWithoutValidation("X-Title",
                    string.IsNullOrWhiteSpace(_settings.AppName) ? "Upstart Yuta" : _settings.AppName);
                httpRequest.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

                using var response = await client.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token)
                    .ConfigureAwait(false);
                var body = await response.Content.ReadAsStringAsync(timeoutCts.Token).ConfigureAwait(false);

                if ((int)response.StatusCode == 429)
                {
                    _logger.LogWarning("OpenRouter rate limited.");
                    return null;
                }

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("OpenRouter error status {Status}", (int)response.StatusCode);
                    return null;
                }

                using var doc = JsonDocument.Parse(body);
                var reply = doc.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString();

                if (string.IsNullOrWhiteSpace(reply))
                {
                    return null;
                }

                var trimmed = reply.Trim();
                var listCap = trimmed.Contains('\n')
                    ? YutaPolicy.MaxListReplyChars
                    : YutaPolicy.MaxReplyChars;
                return Truncate(trimmed, listCap);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // Client disconnected — let the pipeline abort cleanly.
                throw;
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("OpenRouter request timed out after {Seconds}s.", seconds);
                return null;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning(ex, "OpenRouter HTTP failure");
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OpenRouter call failed");
                return null;
            }
        }

        private string? ResolveApiKey()
        {
            var env = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY");
            if (!string.IsNullOrWhiteSpace(env))
            {
                return env.Trim();
            }
            return string.IsNullOrWhiteSpace(_settings.ApiKey) ? null : _settings.ApiKey.Trim();
        }

        private static string Truncate(string value, int max) =>
            value.Length <= max ? value : value[..max];
    }
}
