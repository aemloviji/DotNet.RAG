using DotNet.RAG.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Pgvector;

namespace DotNet.RAG.Infrastructure.Persistence.Configurations;

public sealed class DocumentChunkConfiguration(int embeddingDimensions) : IEntityTypeConfiguration<DocumentChunk>
{
    public void Configure(EntityTypeBuilder<DocumentChunk> builder)
    {
        builder.ToTable("document_chunks");
        builder.HasKey(chunk => chunk.Id);
        builder.Property(chunk => chunk.Id).ValueGeneratedNever();
        builder.Property(chunk => chunk.DocumentId).IsRequired();
        builder.Property(chunk => chunk.Content).IsRequired();
        builder.Property(chunk => chunk.ChunkIndex).IsRequired();
        builder.Property(chunk => chunk.TokenCount).IsRequired();
        builder.Property(chunk => chunk.StartOffset).IsRequired();
        builder.Property(chunk => chunk.EndOffset).IsRequired();
        builder.Property(chunk => chunk.CreatedAt).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(chunk => chunk.Embedding)
            .HasConversion(new ValueConverter<float[]?, Vector?>(
                values => values == null ? null : new Vector(values),
                vector => vector == null ? null : vector.ToArray()))
            .HasColumnType($"vector({embeddingDimensions})");
        builder.HasIndex(chunk => new { chunk.DocumentId, chunk.ChunkIndex }).IsUnique();
    }
}
