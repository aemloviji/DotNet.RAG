using DotNet.RAG.Application.Repositories;
using DotNet.RAG.Application.Storage;
using DotNet.RAG.Infrastructure.Configuration;
using DotNet.RAG.Infrastructure.Persistence;
using DotNet.RAG.Infrastructure.Repositories;
using DotNet.RAG.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DotNet.RAG.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .Validate(options => options.EmbeddingDimensions is > 0 and <= 2000,
                "Database:EmbeddingDimensions must be between 1 and 2000.")
            .ValidateOnStart();

        services.AddOptions<DocumentStorageOptions>()
            .Bind(configuration.GetSection(DocumentStorageOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.ConnectionString),
                "DocumentStorage:ConnectionString is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.ContainerName),
                "DocumentStorage:ContainerName is required.")
            .ValidateOnStart();

        var databaseConnectionString = configuration.GetConnectionString("Database");
        if (string.IsNullOrWhiteSpace(databaseConnectionString))
            throw new InvalidOperationException("Connection string 'Database' is required. Set ConnectionStrings__Database.");

        services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
        {
            _ = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value.EmbeddingDimensions;
            options.UseNpgsql(databaseConnectionString, postgres => postgres.UseVector());
        });
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddSingleton<IDocumentStorageService, AzureBlobDocumentStorageService>();
        return services;
    }
}
