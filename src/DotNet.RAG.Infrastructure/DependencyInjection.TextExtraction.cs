using DotNet.RAG.Application.Repositories;
using DotNet.RAG.Application.Storage;
using DotNet.RAG.Application.TextExtraction;
using DotNet.RAG.Infrastructure.Configuration;
using DotNet.RAG.Infrastructure.Persistence;
using DotNet.RAG.Infrastructure.Repositories;
using DotNet.RAG.Infrastructure.Storage;
using DotNet.RAG.Infrastructure.TextExtraction;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DotNet.RAG.Infrastructure;

public static partial class DependencyInjection
{
    private static void AddTextExtractionInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IDocumentTextExtractor, PdfTextExtractor>();
        services.AddScoped<IDocumentTextExtractor, DocxTextExtractor>();
        services.AddScoped<IDocumentTextExtractor, PlainTextExtractor>();
        services.AddScoped<IDocumentTextExtractorSelector, DocumentTextExtractorSelector>();
    }
}
