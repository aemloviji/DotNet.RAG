using System.Net;
using System.Text;
using DotNet.RAG.Application.Chat;
using DotNet.RAG.Application.Configuration;
using DotNet.RAG.Infrastructure.Chat;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;
using System.ClientModel.Primitives;

namespace DotNet.RAG.UnitTests.Chat;

[TestFixture]
public sealed class OpenAIChatCompletionServiceTests
{
    [Test]
    public async Task CompleteAsync_SendsSystemAndUserMessagesAndReturnsTextAndUsage()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""
                {
                  "id": "chatcmpl-test",
                  "object": "chat.completion",
                  "created": 1730000000,
                  "model": "gpt-test",
                  "choices": [{
                    "index": 0,
                    "message": { "role": "assistant", "content": "Answer [S1]" },
                    "finish_reason": "stop"
                  }],
                  "usage": {
                    "prompt_tokens": 25,
                    "completion_tokens": 4,
                    "total_tokens": 29
                  }
                }
                """, Encoding.UTF8, "application/json")
        });
        using var httpClient = new HttpClient(handler);
        var service = CreateService(httpClient);

        var response = await service.CompleteAsync(
            new ChatCompletionRequest("Use context.", "Question with context."),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(response.Text, Is.EqualTo("Answer [S1]"));
            Assert.That(response.Usage, Is.EqualTo(new ChatUsage(25, 4, 29)));
            Assert.That(handler.RequestBody, Does.Contain("\"role\":\"system\""));
            Assert.That(handler.RequestBody, Does.Contain("\"role\":\"user\""));
            Assert.That(handler.RequestBody, Does.Contain("Question with context."));
            Assert.That(handler.RequestBody, Does.Contain("\"max_completion_tokens\":100"));
        });
    }

    [Test]
    public void CompleteAsync_TranslatesProviderFailure()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = new StringContent("""{"error":{"message":"provider unavailable","type":"server_error"}}""")
        });
        using var httpClient = new HttpClient(handler);
        var service = CreateService(httpClient);

        Assert.ThrowsAsync<ChatCompletionException>(() =>
            service.CompleteAsync(new ChatCompletionRequest("system", "user"), CancellationToken.None));
    }

    private static OpenAIChatCompletionService CreateService(HttpClient httpClient)
    {
        var client = new ChatClient(
            "gpt-test",
            new ApiKeyCredential("test-key"),
            new OpenAIClientOptions
            {
                Transport = new HttpClientPipelineTransport(httpClient)
            });
        return new OpenAIChatCompletionService(
            client,
            Options.Create(new OpenAiChatOptions
            {
                Model = "gpt-test",
                TokenizerModel = "gpt-4o",
                MaxOutputTokens = 100
            }));
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        public string RequestBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestBody = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken);
            return responseFactory(request);
        }
    }
}
