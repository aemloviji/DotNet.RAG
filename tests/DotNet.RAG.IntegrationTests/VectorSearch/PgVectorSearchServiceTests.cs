using DotNet.RAG.Application.Configuration;
using DotNet.RAG.Infrastructure.Configuration;
using DotNet.RAG.Infrastructure.Persistence;
using DotNet.RAG.Infrastructure.VectorSearch;
using DotNet.RAG.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using NUnit.Framework;
using Pgvector;

namespace DotNet.RAG.IntegrationTests.VectorSearch;

[TestFixture]
public sealed class PgVectorSearchServiceTests
{
    [Test]
    public async Task SearchAsync_OrdersByCosineDistanceFiltersAndLimitsResults()
    {
        var baseConnectionString = Environment.GetEnvironmentVariable("DOTNET_RAG_TEST_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(baseConnectionString))
            Assert.Ignore("Set DOTNET_RAG_TEST_CONNECTION_STRING to run PostgreSQL/pgvector integration tests.");

        var schema = $"vector_search_test_{Guid.NewGuid():N}";
        await using var adminConnection = new NpgsqlConnection(baseConnectionString);
        await adminConnection.OpenAsync();
        await using (var createSchema = new NpgsqlCommand(
            $"CREATE EXTENSION IF NOT EXISTS vector; CREATE SCHEMA \"{schema}\"",
            adminConnection))
            await createSchema.ExecuteNonQueryAsync();

        try
        {
            var connectionStringBuilder = new NpgsqlConnectionStringBuilder(baseConnectionString)
            {
                SearchPath = $"{schema},public"
            };
            var dbOptions = new DatabaseOptions { EmbeddingDimensions = 1536 };
            var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionStringBuilder.ConnectionString);
            dataSourceBuilder.UseVector();
            await using var dataSource = dataSourceBuilder.Build();
            var efOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql(dataSource, postgres => postgres.UseVector())
                .Options;

            await using var context = new ApplicationDbContext(efOptions, Options.Create(dbOptions));
            await context.Database.MigrateAsync();

            var firstDocument = new Document("first.txt", "text/plain", 10, "first");
            firstDocument.AddChunk("same direction", 0, 2, 0, 14, CreateEmbedding(1, 0));
            firstDocument.AddChunk("orthogonal", 1, 2, 15, 25, CreateEmbedding(0, 1));
            firstDocument.AddChunk("missing vector", 2, 2, 26, 39);
            var secondDocument = new Document("second.txt", "text/plain", 10, "second");
            secondDocument.AddChunk("opposite direction", 0, 2, 0, 18, CreateEmbedding(-1, 0));
            context.Documents.AddRange(firstDocument, secondDocument);
            await context.SaveChangesAsync();

            var service = new PgVectorSearchService(
                context,
                Options.Create(dbOptions),
                Options.Create(new VectorSearchOptions { DefaultTopK = 5, MaxTopK = 20 }));

            var results = await service.SearchAsync(CreateEmbedding(1, 0), 2, null, CancellationToken.None);
            var filtered = await service.SearchAsync(CreateEmbedding(1, 0), 5, secondDocument.Id, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(results, Has.Count.EqualTo(2));
                Assert.That(results[0].Content, Is.EqualTo("same direction"));
                Assert.That(results[0].Distance, Is.EqualTo(0).Within(0.00001));
                Assert.That(results[0].SimilarityScore, Is.EqualTo(1).Within(0.00001));
                Assert.That(results[1].Content, Is.EqualTo("orthogonal"));
                Assert.That(results[1].Distance, Is.EqualTo(1).Within(0.00001));
                Assert.That(filtered, Has.Count.EqualTo(1));
                Assert.That(filtered[0].DocumentId, Is.EqualTo(secondDocument.Id));
                Assert.That(filtered[0].Content, Is.EqualTo("opposite direction"));
            });

            await AssertHnswIndexAndQueryPlanAsync(adminConnection, schema);
        }
        finally
        {
            await using var dropSchema = new NpgsqlCommand($"DROP SCHEMA IF EXISTS \"{schema}\" CASCADE", adminConnection);
            await dropSchema.ExecuteNonQueryAsync();
        }
    }

    [Test]
    public void SearchAsync_RejectsInvalidEmbeddingDimensions()
    {
        var efOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=unused;Username=unused;Password=unused", postgres => postgres.UseVector())
            .Options;
        using var context = new ApplicationDbContext(
            efOptions,
            Options.Create(new DatabaseOptions { EmbeddingDimensions = 1536 }));
        var service = new PgVectorSearchService(
            context,
            Options.Create(new DatabaseOptions { EmbeddingDimensions = 1536 }),
            Options.Create(new VectorSearchOptions()));

        Assert.ThrowsAsync<ArgumentException>(() =>
            service.SearchAsync([1f, 0f], 5, null, CancellationToken.None));
    }

    private static float[] CreateEmbedding(float first, float second)
    {
        var vector = new float[1536];
        vector[0] = first;
        vector[1] = second;
        return vector;
    }

    private static async Task AssertHnswIndexAndQueryPlanAsync(NpgsqlConnection connection, string schema)
    {
        await using (var command = new NpgsqlCommand("""
            SELECT indexdef
            FROM pg_indexes
            WHERE schemaname = @schema
              AND indexname = 'IX_document_chunks_Embedding_hnsw_cosine'
            """, connection))
        {
            command.Parameters.AddWithValue("schema", schema);
            var indexDefinition = (string?)await command.ExecuteScalarAsync();
            Assert.That(indexDefinition, Does.Contain("USING hnsw"));
            Assert.That(indexDefinition, Does.Contain("vector_cosine_ops"));
        }

        await using (var setSearchPath = new NpgsqlCommand(
            $"SET search_path TO \"{schema}\", public; SET enable_seqscan = off",
            connection))
            await setSearchPath.ExecuteNonQueryAsync();

        await using var planCommand = new NpgsqlCommand("""
            EXPLAIN (COSTS OFF)
            SELECT "Id"
            FROM document_chunks
            WHERE "Embedding" IS NOT NULL
            ORDER BY "Embedding" <=> @embedding::vector
            LIMIT 2
            """, connection);
        planCommand.Parameters.AddWithValue("embedding", new Vector(CreateEmbedding(1, 0)).ToString());
        await using var reader = await planCommand.ExecuteReaderAsync();
        var planLines = new List<string>();
        while (await reader.ReadAsync())
            planLines.Add(reader.GetString(0));
        Assert.That(string.Join('\n', planLines), Does.Contain("IX_document_chunks_Embedding_hnsw_cosine"));
    }
}
