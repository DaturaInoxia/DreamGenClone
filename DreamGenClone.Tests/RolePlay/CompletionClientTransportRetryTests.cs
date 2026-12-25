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
/// The local Basalt runtime intermittently closes a reused HTTP connection at request start
/// ("The response ended prematurely"); the server records no request. The client retries only that transport class,
/// never an HTTP response error or a cancellation.
/// </summary>
public sealed class CompletionClientTransportRetryTests
{
    [Fact]
    public async Task GenerateAsync_RetriesAResponseEndedOnceAndSucceeds()
    {
        var attempts = 0;
        var client = BuildClient((request, attempt) =>
        {
            attempts++;
            return attempt == 1
                ? Task.FromException<HttpResponseMessage>(TransportFailure())
                : Task.FromResult(Response());
        });

        var content = await client.GenerateAsync("system", "user", Resolve(), CancellationToken.None);

        Assert.Equal(2, attempts);
        Assert.Contains("prompt", content);
    }

    [Fact]
    public async Task GenerateWithReasoningAsync_RetriesAResponseEndedOnceAndSucceeds()
    {
        var attempts = 0;
        var client = BuildClient((request, attempt) =>
        {
            attempts++;
            return attempt == 1
                ? Task.FromException<HttpResponseMessage>(TransportFailure())
                : Task.FromResult(Response());
        });

        var (content, reasoning) = await client.GenerateWithReasoningAsync(
            "system",
            "user",
            Resolve(),
            CancellationToken.None);

        Assert.Equal(2, attempts);
        Assert.Contains("prompt", content);
        Assert.Null(reasoning);
    }

    [Fact]
    public async Task GenerateAsync_DoesNotRetryAnHttpErrorResponse()
    {
        var attempts = 0;
        var client = BuildClient((request, attempt) =>
        {
            attempts++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
        });

        var error = await Assert.ThrowsAsync<HttpRequestException>(
            () => client.GenerateAsync("system", "user", Resolve(), CancellationToken.None));

        Assert.Equal(1, attempts);
        Assert.Equal(HttpStatusCode.InternalServerError, error.StatusCode);
    }

    private static HttpRequestException TransportFailure()
        => new(
            "An error occurred while sending the request.",
            new IOException("The response ended prematurely. (ResponseEnded)"));

    private static CompletionClient BuildClient(Func<HttpRequestMessage, int, Task<HttpResponseMessage>> responder) => new(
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
                        message = new { role = "assistant", content = "{\"prompt\":\"x\"}" },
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
        public HttpClient CreateClient(string name) => new(handler);
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, int, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        private int _attempt;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var attempt = Interlocked.Increment(ref _attempt);
            return responder(request, attempt);
        }
    }
}
