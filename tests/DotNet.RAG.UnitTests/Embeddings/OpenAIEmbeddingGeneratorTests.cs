using DotNet.RAG.Application.Configuration;
using DotNet.RAG.Infrastructure;
using DotNet.RAG.Infrastructure.Embeddings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using OpenAI.Embeddings;

namespace DotNet.RAG.UnitTests.Embeddings;

[TestFixture]
public sealed class OpenAIEmbeddingGeneratorTests
{
    [Test]
    public void InfrastructureUsesConfiguredModelAndDimensions()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Database"] = "Host=localhost;Database=rag;Username=rag;Password=test",
                ["Database:EmbeddingDimensions"] = "384",
                ["DocumentStorage:ConnectionString"] = "UseDevelopmentStorage=true",
                ["DocumentStorage:ContainerName"] = "documents",
                ["OpenAI:ApiKey"] = "unit-test-key",
                ["OpenAI:Embeddings:Model"] = "text-embedding-3-small",
                ["OpenAI:Embeddings:Dimensions"] = "384",
                ["OpenAI:Embeddings:BatchSize"] = "7"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddInfrastructure(configuration);
        using var provider = services.BuildServiceProvider();

        var client = provider.GetRequiredService<EmbeddingClient>();
        var options = provider.GetRequiredService<IOptions<OpenAiEmbeddingOptions>>().Value;

        Assert.Multiple(() =>
        {
            Assert.That(client, Is.TypeOf<EmbeddingClient>());
            Assert.That(options.Embeddings.Model, Is.EqualTo("text-embedding-3-small"));
            Assert.That(options.Embeddings.Dimensions, Is.EqualTo(384));
            Assert.That(options.Embeddings.BatchSize, Is.EqualTo(7));
        });
    }

    [Test]
    public async Task EmptyBatchDoesNotCallOpenAiAndBlankInputsAreRejected()
    {
        var options = Options.Create(new OpenAiEmbeddingOptions
        {
            ApiKey = "unit-test-key",
            Embeddings = new OpenAiEmbeddingOptions.EmbeddingsOptions { Dimensions = 3 }
        });
        var generator = new OpenAIEmbeddingGenerator(
            new EmbeddingClient("text-embedding-3-small", options.Value.ApiKey),
            options);

        Assert.That(await generator.GenerateBatchAsync([]), Is.Empty);
        Assert.ThrowsAsync<ArgumentException>(() => generator.GenerateBatchAsync([" "]));
    }
}
