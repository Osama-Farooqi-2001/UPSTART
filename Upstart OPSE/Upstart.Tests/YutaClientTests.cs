using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Upstart.Models.Platform;
using Upstart.Services.Platform;
using Upstart.Services.Platform.Yuta;
using Xunit;

namespace Upstart.Tests
{
    public class YutaClientTests
    {
        private sealed class CapturingHandler : HttpMessageHandler
        {
            private readonly string _responseJson;
            public string? LastRequestBody { get; private set; }

            public CapturingHandler(string responseJson) => _responseJson = responseJson;

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
            {
                LastRequestBody = request.Content == null ? null : await request.Content.ReadAsStringAsync(ct);
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(_responseJson, Encoding.UTF8, "application/json")
                };
            }
        }

        private sealed class StubHttpClientFactory : IHttpClientFactory
        {
            private readonly HttpMessageHandler _handler;
            public StubHttpClientFactory(HttpMessageHandler handler) => _handler = handler;
            public HttpClient CreateClient(string name) => new(_handler, disposeHandler: false);
        }

        [Fact]
        public async Task Chat_Uses_Configured_Max_Tokens()
        {
            var handler = new CapturingHandler(JsonSerializer.Serialize(new
            {
                choices = new[] { new { message = new { content = "ok" } } }
            }));
            var client = new YutaOpenRouterClient(
                new StubHttpClientFactory(handler),
                Options.Create(new OpenRouterSettings { ApiKey = "test-key", MaxTokens = 400 }),
                NullLogger<YutaOpenRouterClient>.Instance);

            await client.CompleteAsync("system", "user");

            using var body = JsonDocument.Parse(handler.LastRequestBody!);
            Assert.Equal(400, body.RootElement.GetProperty("max_tokens").GetInt32());
        }

        [Theory]
        [InlineData("Call me on 0300-1234567", "0300-1234567")]
        [InlineData("mail sara@example.com today", "sara@example.com")]
        public void Sanitize_Strips_Pii(string input, string forbidden)
        {
            Assert.DoesNotContain(forbidden, YutaText.Sanitize(input, 500), StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Fluff_Detector_Rejects_Screenshot_Menu()
        {
            var facts = new List<YutaRetrievedFact>
            {
                new() { Kind = YutaFactKinds.Stat, Text = "pending payment/verification 1" }
            };
            Assert.False(YutaAiService.IsAcceptableLlmReply(
                "Ask about pending verifications, users, or marketplace — I can pull live data.",
                facts,
                "pending payment/verification 1"));
        }
    }
}
