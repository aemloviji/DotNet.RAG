namespace DotNet.RAG.API.Configuration;

/// <summary>Configuration reserved for a future OpenAI integration.</summary>
public sealed class OpenAiOptions
{
    public const string SectionName = "OpenAI";

    public string? ApiKey { get; set; }
    public string? Model { get; set; }
    public string? EmbeddingModel { get; set; }
}
