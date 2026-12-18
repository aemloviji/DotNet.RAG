namespace DotNet.RAG.Application.Configuration;

public sealed class OpenAiChatOptions
{
    public const string SectionName = "OpenAI:Chat";

    public string Model { get; set; } = "gpt-4.1";
    public string TokenizerModel { get; set; } = "gpt-4o";
    public int MaxOutputTokens { get; set; } = 2000;
}
