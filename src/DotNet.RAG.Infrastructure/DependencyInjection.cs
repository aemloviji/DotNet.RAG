using DotNet.RAG.Application.Repositories;
using DotNet.RAG.Application.Storage;
using DotNet.RAG.Application.Chunking;
using DotNet.RAG.Application.TextExtraction;
using DotNet.RAG.Infrastructure.Chunking;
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
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .Validate(options => options.EmbeddingDimensions is > 0 and <= 2000)
            .ValidateOnStart();

        services.AddOptions<DocumentStorageOptions>()
            .Bind(configuration.GetSection(DocumentStorageOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.ConnectionString))
            .Validate(options => !string.IsNullOrWhiteSpace(options.ContainerName))
            .ValidateOnStart();

        var databaseConnectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException("Connection string 'Database' is required.");

        services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
        {
            _ = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value.EmbeddingDimensions;
            options.UseNpgsql(databaseConnectionString, postgres => postgres.UseVector());
        });
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IDocumentChunkRepository, DocumentChunkRepository>();
        services.AddSingleton<IDocumentStorageService, AzureBlobDocumentStorageService>();
        services.AddScoped<IDocumentTextReader, DocumentTextReader>();
        services.AddSingleton<ITokenizer, OpenAiTextTokenizer>();
        services.AddSingleton<ITextChunker, SlidingWindowTextChunker>();
        services.AddTextExtractionInfrastructure();
        return services;
    }
}
