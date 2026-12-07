namespace DotNet.RAG.Infrastructure.Configuration;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>Dimension configured for vectors persisted in the chunks table.</summary>
    public int EmbeddingDimensions { get; set; } = 1536;
}
