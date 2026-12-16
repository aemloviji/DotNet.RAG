namespace DotNet.RAG.Application.Configuration;

public sealed class OpenAiEmbeddingOptions
{
    public const string SectionName = "OpenAI";

    public string? ApiKey { get; set; }
    public EmbeddingsOptions Embeddings { get; set; } = new();

    public sealed class EmbeddingsOptions
    {
        public string Model { get; set; } = "text-embedding-3-small";
        public int Dimensions { get; set; } = 1536;
        public int BatchSize { get; set; } = 50;
    }
}
