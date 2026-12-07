using DotNet.RAG.Application.Repositories;
using DotNet.RAG.Infrastructure.Configuration;
using DotNet.RAG.Infrastructure.Persistence;
using DotNet.RAG.Infrastructure.Repositories;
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

        var connectionString = configuration.GetConnectionString("Database");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Connection string 'Database' is required. Set ConnectionStrings__Database.");

        services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
        {
            var dimensions = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value.EmbeddingDimensions;
            options.UseNpgsql(connectionString, postgres => postgres.UseVector());
            options.UseQueryTrackingBehavior(QueryTrackingBehavior.TrackAll);
        });
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        return services;
    }
}
