using DotNet.RAG.Application.TextExtraction;

namespace DotNet.RAG.Application.TextExtraction;

public interface IDocumentTextExtractorSelector
{
    IDocumentTextExtractor? Select(string contentType, string fileName);
}
