using DotNet.RAG.Application.VectorSearch;

namespace DotNet.RAG.Application.Documents.Ask;

public interface IRagPromptBuilder
{
    RagPrompt Build(
        string question,
        IReadOnlyList<VectorSearchResult> candidates,
        CancellationToken cancellationToken);
}

public sealed record RagPrompt(
    string SystemMessage,
    string UserMessage,
    IReadOnlyList<VectorSearchResult> IncludedSources);

public sealed class RagQueryValidationException(string field, string message)
    : ArgumentException(message, field)
{
    public string Field { get; } = field;
}

public sealed class RagProviderException(string message, Exception? innerException = null)
    : InvalidOperationException(message, innerException);
