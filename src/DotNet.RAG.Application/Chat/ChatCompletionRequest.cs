namespace DotNet.RAG.Application.Chat;

public sealed record ChatCompletionRequest(string SystemMessage, string UserMessage);
