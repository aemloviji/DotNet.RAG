using DotNet.RAG.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DotNet.RAG.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261207000000_InitialCreate")]
public sealed class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS vector;");
        migrationBuilder.Sql("""
            CREATE TABLE documents (
                "Id" uuid PRIMARY KEY,
                "FileName" character varying(512) NOT NULL,
                "ContentType" character varying(255) NOT NULL,
                "FileSize" bigint NOT NULL,
                "Status" character varying(32) NOT NULL,
                "CreatedAt" timestamp with time zone NOT NULL,
                "UpdatedAt" timestamp with time zone NOT NULL
            );
            CREATE INDEX "IX_documents_CreatedAt" ON documents ("CreatedAt");
            CREATE TABLE document_chunks (
                "Id" uuid PRIMARY KEY,
                "DocumentId" uuid NOT NULL REFERENCES documents("Id") ON DELETE CASCADE,
                "Content" text NOT NULL,
                "ChunkIndex" integer NOT NULL,
                "Embedding" vector(1536) NULL,
                "CreatedAt" timestamp with time zone NOT NULL
            );
            CREATE UNIQUE INDEX "IX_document_chunks_DocumentId_ChunkIndex"
                ON document_chunks ("DocumentId", "ChunkIndex");
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP TABLE IF EXISTS document_chunks; DROP TABLE IF EXISTS documents;");
    }
}
