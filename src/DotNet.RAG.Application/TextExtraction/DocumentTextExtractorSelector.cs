using DotNet.RAG.Application.TextExtraction;

namespace DotNet.RAG.Application.TextExtraction;

public sealed class DocumentTextExtractorSelector(IEnumerable<IDocumentTextExtractor> extractors)
    : IDocumentTextExtractorSelector
{
    public IDocumentTextExtractor? Select(string contentType, string fileName) =>
        extractors.FirstOrDefault(extractor => extractor.Supports(contentType, fileName));
}
