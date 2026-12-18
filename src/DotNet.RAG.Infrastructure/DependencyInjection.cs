using DotNet.RAG.Application.Repositories;
using DotNet.RAG.Application.Storage;
using DotNet.RAG.Application.Chunking;
using DotNet.RAG.Application.Chat;
using DotNet.RAG.Application.Configuration;
using DotNet.RAG.Application.Documents.Ask;
using DotNet.RAG.Application.Embeddings;
using DotNet.RAG.Application.TextExtraction;
using DotNet.RAG.Application.VectorSearch;
using DotNet.RAG.Infrastructure.Chunking;
using DotNet.RAG.Infrastructure.Chat;
using DotNet.RAG.Infrastructure.Configuration;
using DotNet.RAG.Infrastructure.Embeddings;
using DotNet.RAG.Infrastructure.Persistence;
using DotNet.RAG.Infrastructure.Repositories;
using DotNet.RAG.Infrastructure.Storage;
using DotNet.RAG.Infrastructure.TextExtraction;
using DotNet.RAG.Infrastructure.VectorSearch;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.ML.Tokenizers;
using Npgsql;
using OpenAI.Chat;
using OpenAI.Embeddings;

namespace DotNet.RAG.Infrastructure;

public static partial class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .Validate(options => options.EmbeddingDimensions is > 0 and <= 2000)
            .ValidateOnStart();

        services.AddOptions<VectorSearchOptions>()
            .Bind(configuration.GetSection(VectorSearchOptions.SectionName))
            .Validate(options => options.DefaultTopK > 0, "VectorSearch:DefaultTopK must be positive.")
            .Validate(options => options.MaxTopK > 0, "VectorSearch:MaxTopK must be positive.")
            .Validate(options => options.DefaultTopK <= options.MaxTopK,
                "VectorSearch:DefaultTopK cannot exceed VectorSearch:MaxTopK.")
            .ValidateOnStart();

        services.AddOptions<RagOptions>()
            .Bind(configuration.GetSection(RagOptions.SectionName))
            .Validate(options => options.MaxQuestionCharacters > 0,
                "Rag:MaxQuestionCharacters must be positive.")
            .Validate(options => options.MaxContextTokens > 0,
                "Rag:MaxContextTokens must be positive.")
            .Validate(options => options.MinimumSimilarityScore is null or >= -1 and <= 1,
                "Rag:MinimumSimilarityScore must be between -1 and 1.")
            .ValidateOnStart();

        services.AddOptions<OpenAiChatOptions>()
            .Bind(configuration.GetSection(OpenAiChatOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.Model),
                "OpenAI:Chat:Model is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.TokenizerModel),
                "OpenAI:Chat:TokenizerModel is required.")
            .Validate(options => IsSupportedTokenizerModel(options.TokenizerModel),
                "OpenAI:Chat:TokenizerModel is not supported by the configured tokenizer package.")
            .Validate(options => options.MaxOutputTokens > 0,
                "OpenAI:Chat:MaxOutputTokens must be positive.")
            .ValidateOnStart();

        services.AddOptions<OpenAiEmbeddingOptions>()
            .Bind(configuration.GetSection(OpenAiEmbeddingOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.ApiKey), "OpenAI:ApiKey is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.Embeddings.Model), "OpenAI:Embeddings:Model is required.")
            .Validate(options => options.Embeddings.Dimensions is > 0 and <= 2000,
                "OpenAI embedding dimensions must be between 1 and 2000 for the configured pgvector column.")
            .Validate(options => options.Embeddings.BatchSize is > 0 and <= 2048,
                "OpenAI embedding batch size must be between 1 and 2048.")
            .Validate(options =>
                options.Embeddings.Dimensions == configuration.GetSection(DatabaseOptions.SectionName)
                    .GetValue(nameof(DatabaseOptions.EmbeddingDimensions), new DatabaseOptions().EmbeddingDimensions),
                "OpenAI embedding dimensions must match Database:EmbeddingDimensions.")
            .ValidateOnStart();

        services.AddOptions<DocumentStorageOptions>()
            .Bind(configuration.GetSection(DocumentStorageOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.ConnectionString))
            .Validate(options => !string.IsNullOrWhiteSpace(options.ContainerName))
            .ValidateOnStart();

        var databaseConnectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException("Connection string 'Database' is required.");

        var dataSourceBuilder = new NpgsqlDataSourceBuilder(databaseConnectionString);
        dataSourceBuilder.UseVector();
        var dataSource = dataSourceBuilder.Build();
        services.AddSingleton(dataSource);

        services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
        {
            _ = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value.EmbeddingDimensions;
            options.UseNpgsql(dataSource, postgres => postgres.UseVector());
        });
        services.AddSingleton(serviceProvider =>
        {
            var embeddingOptions = serviceProvider.GetRequiredService<IOptions<OpenAiEmbeddingOptions>>().Value;
            return new EmbeddingClient(embeddingOptions.Embeddings.Model, embeddingOptions.ApiKey!);
        });
        services.AddSingleton(serviceProvider =>
        {
            var embeddingOptions = serviceProvider.GetRequiredService<IOptions<OpenAiEmbeddingOptions>>().Value;
            var chatOptions = serviceProvider.GetRequiredService<IOptions<OpenAiChatOptions>>().Value;
            return new ChatClient(chatOptions.Model, embeddingOptions.ApiKey!);
        });
        services.AddSingleton<IEmbeddingGenerator, OpenAIEmbeddingGenerator>();
        services.AddSingleton<IChatCompletionService, OpenAIChatCompletionService>();
        services.AddSingleton<IRagPromptBuilder, OpenAIRagPromptBuilder>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IDocumentChunkRepository, DocumentChunkRepository>();
        services.AddScoped<IDocumentEmbeddingRepository, DocumentChunkRepository>();
        services.AddScoped<IVectorSearchService, PgVectorSearchService>();
        services.AddSingleton<IDocumentStorageService, AzureBlobDocumentStorageService>();
        services.AddScoped<IDocumentTextReader, DocumentTextReader>();
        services.AddSingleton<ITokenizer, OpenAiTextTokenizer>();
        services.AddSingleton<ITextChunker, SlidingWindowTextChunker>();
        services.AddTextExtractionInfrastructure();
        return services;
    }

    private static bool IsSupportedTokenizerModel(string model)
    {
        try
        {
            _ = TiktokenTokenizer.CreateForModel(model);
            return true;
        }
        catch (NotSupportedException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
}
