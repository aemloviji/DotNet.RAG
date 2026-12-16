namespace DotNet.RAG.Application.Chat;

public sealed record ChatCompletionResponse(string Text, ChatUsage? Usage);

public sealed record ChatUsage(int? InputTokens, int? OutputTokens, int? TotalTokens);

public sealed class ChatCompletionException(string message, Exception? innerException = null)
    : InvalidOperationException(message, innerException);
