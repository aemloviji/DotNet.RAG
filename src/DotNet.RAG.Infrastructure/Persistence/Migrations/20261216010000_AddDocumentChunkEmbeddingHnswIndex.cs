using DotNet.RAG.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DotNet.RAG.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261216010000_AddDocumentChunkEmbeddingHnswIndex")]
public sealed class AddDocumentChunkEmbeddingHnswIndex : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE INDEX "IX_document_chunks_Embedding_hnsw_cosine"
            ON document_chunks USING hnsw ("Embedding" vector_cosine_ops)
            WITH (m = 16, ef_construction = 64)
            WHERE "Embedding" IS NOT NULL;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""DROP INDEX IF EXISTS "IX_document_chunks_Embedding_hnsw_cosine";""");
    }
}
