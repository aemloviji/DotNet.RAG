using DotNet.RAG.Application.Chat;
using DotNet.RAG.Application.Configuration;
using Microsoft.Extensions.Options;
using OpenAI.Chat;

namespace DotNet.RAG.Infrastructure.Chat;

public sealed class OpenAIChatCompletionService(
    ChatClient client,
    IOptions<OpenAiChatOptions> options) : IChatCompletionService
{
    public async Task<ChatCompletionResponse> CompleteAsync(
        ChatCompletionRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.SystemMessage))
            throw new ArgumentException("System message is required.", nameof(request));
        if (string.IsNullOrWhiteSpace(request.UserMessage))
            throw new ArgumentException("User message is required.", nameof(request));

        try
        {
            var result = await client.CompleteChatAsync(
                [
                    new SystemChatMessage(request.SystemMessage),
                    new UserChatMessage(request.UserMessage)
                ],
                new ChatCompletionOptions
                {
                    MaxOutputTokenCount = options.Value.MaxOutputTokens
                },
                cancellationToken);

            var completion = result.Value;
            var text = string.Concat(completion.Content
                .Where(content => content.Kind == ChatMessageContentPartKind.Text)
                .Select(content => content.Text));
            var usage = completion.Usage is null
                ? null
                : new ChatUsage(
                    completion.Usage.InputTokenCount,
                    completion.Usage.OutputTokenCount,
                    completion.Usage.TotalTokenCount);
            return new ChatCompletionResponse(text, usage);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new ChatCompletionException("The OpenAI chat completion request failed.", exception);
        }
    }
}
