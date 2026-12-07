namespace DotNet.RAG.API.Configuration;

/// <summary>Configuration reserved for future document storage integrations.</summary>
public sealed class DocumentStorageOptions
{
    public const string SectionName = "DocumentStorage";

    public string Provider { get; set; } = "Local";
    public string RootPath { get; set; } = "./data/documents";
}
