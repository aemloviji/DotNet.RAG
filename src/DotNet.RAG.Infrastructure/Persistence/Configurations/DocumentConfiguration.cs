using DotNet.RAG.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DotNet.RAG.Infrastructure.Persistence.Configurations;

public sealed class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.ToTable("documents");
        builder.HasKey(document => document.Id);
        builder.Property(document => document.Id).ValueGeneratedNever();
        builder.Property(document => document.FileName).HasMaxLength(512).IsRequired();
        builder.Property(document => document.ContentType).HasMaxLength(255).IsRequired();
        builder.Property(document => document.FileSize).IsRequired();
        builder.Property(document => document.StoragePath).HasMaxLength(1024).IsRequired();
        builder.Property(document => document.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(document => document.CreatedAt).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(document => document.UpdatedAt).HasColumnType("timestamp with time zone").IsRequired();
        builder.HasIndex(document => document.StoragePath).IsUnique();
        builder.HasIndex(document => document.CreatedAt);
        builder.HasMany(document => document.Chunks)
            .WithOne(chunk => chunk.Document)
            .HasForeignKey(chunk => chunk.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
