namespace DotNet.RAG.Application.Chunking;

public sealed class TextChunkingOptions
{
    public const string SectionName = "Chunking";

    public int MaxTokensPerChunk { get; set; } = 1000;
    public int OverlapTokens { get; set; } = 150;
    public int MinTokensPerChunk { get; set; } = 100;

    public bool IsValid =>
        MaxTokensPerChunk > 0 &&
        OverlapTokens >= 0 &&
        OverlapTokens < MaxTokensPerChunk &&
        MinTokensPerChunk >= 0 &&
        MinTokensPerChunk <= MaxTokensPerChunk;
}
