namespace DotNet.RAG.Application.Configuration;

public sealed class RagOptions
{
    public const string SectionName = "Rag";

    public int MaxQuestionCharacters { get; set; } = 4000;
    public int MaxContextTokens { get; set; } = 8000;
    public double? MinimumSimilarityScore { get; set; }
}
