namespace DotNet.RAG.Application.Configuration;

public sealed class VectorSearchOptions
{
    public const string SectionName = "VectorSearch";

    public int DefaultTopK { get; set; } = 5;
    public int MaxTopK { get; set; } = 20;
}
