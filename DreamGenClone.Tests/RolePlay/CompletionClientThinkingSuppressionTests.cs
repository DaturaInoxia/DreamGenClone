using System.Net;
using System.Text;
using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Infrastructure.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// LM Studio (llama.cpp) ignores chat_template_kwargs.thinking and enable_thinking for the Qwen3.5/3.8
/// templates and keeps thinking on; reasoning_effort="none" is the only shape it honours. Measured
/// 2026-11-05 on Qwen3.5-9B during the image-compiler swap: every other shape spent the entire
/// max_tokens budget on the trace and returned empty content.
/// </summary>
public sealed class CompletionClientThinkingSuppressionTests
{
    [Theory]
    [InlineData(true, ThinkingMode.Disabled, true, "none")]
    [InlineData(true, ThinkingMode.Low, true, "low")]
    [InlineData(true, ThinkingMode.Enabled, true, null)]
    [InlineData(false, ThinkingMode.Disabled, true, null)]
    [InlineData(true, ThinkingMode.Disabled, false, null)]
    public async Task GenerateWithReasoningAsync_SendsReasoningEffortForSelfHostedModes(
        bool supportsThinkingControl,
        ThinkingMode thinkingMode,
        bool isSelfHostedRuntime,
        string? expectedReasoningEffort)
    {
        string? capturedBody = null;
        var client = BuildClient(async request =>
        {
            capturedBody = await request.Content!.ReadAsStringAsync();
            return Response();
        });
        var resolved = Resolve() with
        {
            SupportsThinkingControl = supportsThinkingControl,
            ThinkingMode = thinkingMode,
            IsSelfHostedRuntime = isSelfHostedRuntime
        };

        await client.GenerateWithReasoningAsync("system", "user", resolved, CancellationToken.None);

        var body = JsonSerializer.Deserialize<JsonElement>(capturedBody!);
        if (expectedReasoningEffort is null)
        {
            Assert.False(body.TryGetProperty("reasoning_effort", out _));
        }
        else
        {
            Assert.Equal(expectedReasoningEffort, body.GetProperty("reasoning_effort").GetString());
        }

        if (thinkingMode == ThinkingMode.Low)
            Assert.False(body.TryGetProperty("chat_template_kwargs", out _));
    }

    [Fact]
    public async Task GenerateWithReasoningAsync_LowEffortOnHostedModel_Throws()
    {
        var client = BuildClient(_ => Task.FromResult(Response()));
        var resolved = Resolve() with
        {
            SupportsThinkingControl = true,
            ThinkingMode = ThinkingMode.Low,
            IsSelfHostedRuntime = false
        };

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => client.GenerateWithReasoningAsync("system", "user", resolved, CancellationToken.None));

        Assert.Contains("Low reasoning effort", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GenerateAsync_WithStopSequences_SendsTheStopArray()
    {
        string? capturedBody = null;
        var client = BuildClient(async request =>
        {
            capturedBody = await request.Content!.ReadAsStringAsync();
            return Response();
        });

        await client.GenerateAsync("system", "user", Resolve(), ["</private>"], CancellationToken.None);

        var body = JsonSerializer.Deserialize<JsonElement>(capturedBody!);
        Assert.Equal("</private>", Assert.Single(body.GetProperty("stop").EnumerateArray()).GetString());
    }

    private static CompletionClient BuildClient(Func<HttpRequestMessage, Task<HttpResponseMessage>> responder) => new(
        new FakeHttpClientFactory(new StubHttpMessageHandler(responder)),
        new FakeEncryption(),
        NullLogger<CompletionClient>.Instance);

    private static ResolvedModel Resolve() => new(
        "http://192.168.0.192:1234",
        "/v1/chat/completions",
        300,
        null,
        "qwen3.5-9b-abliterated-local",
        0.3,
        0.9,
        2048,
        "Local LM Studio (WOODGame 4060 Ti)",
        false);

    private static HttpResponseMessage Response() => new(HttpStatusCode.OK)
    {
        Content = new StringContent(
            JsonSerializer.Serialize(new
            {
                choices = new[]
                {
                    new
                    {
                        message = new { role = "assistant", content = "{\"prompt\":\"x\",\"excerpt\":\"y\"}" },
                        finish_reason = "stop"
                    }
                }
            }),
            Encoding.UTF8,
            "application/json")
    };

    private sealed class FakeEncryption : IApiKeyEncryptionService
    {
        public string Encrypt(string plainTextApiKey) => plainTextApiKey;
        public string Decrypt(string encryptedApiKey) => encryptedApiKey;
    }

    private sealed class FakeHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        private readonly HttpClient _client = new(handler);
        public HttpClient CreateClient(string name) => _client;
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = responder(request).GetAwaiter().GetResult();
            response.RequestMessage = request;
            return Task.FromResult(response);
        }
    }
}
