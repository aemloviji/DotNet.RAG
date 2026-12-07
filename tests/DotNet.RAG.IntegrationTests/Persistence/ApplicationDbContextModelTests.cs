using DotNet.RAG.Domain.Entities;
using DotNet.RAG.Infrastructure.Configuration;
using DotNet.RAG.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace DotNet.RAG.IntegrationTests.Persistence;

[TestFixture]
public sealed class ApplicationDbContextModelTests
{
    [Test]
    public void Model_MapsDocumentRelationshipAndConfiguredVectorDimension()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=rag;Username=rag;Password=local-only", postgres => postgres.UseVector())
            .Options;
        using var context = new ApplicationDbContext(
            options,
            Options.Create(new DatabaseOptions { EmbeddingDimensions = 384 }));

        var document = context.Model.FindEntityType(typeof(Document));
        var chunk = context.Model.FindEntityType(typeof(DocumentChunk));
        var embedding = chunk!.FindProperty(nameof(DocumentChunk.Embedding));

        Assert.Multiple(() =>
        {
            Assert.That(document, Is.Not.Null);
            Assert.That(chunk!.GetForeignKeys().Any(foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(Document)), Is.True);
            Assert.That(embedding!.GetColumnType(), Is.EqualTo("vector(384)"));
            Assert.That(chunk.GetIndexes().Any(index => index.IsUnique), Is.True);
        });
    }
}
