using DotNet.RAG.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DotNet.RAG.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261207010000_AddDocumentStoragePath")]
public sealed class AddDocumentStoragePath : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE documents ADD COLUMN IF NOT EXISTS "StoragePath" character varying(1024);
            UPDATE documents SET "StoragePath" = 'legacy/' || "Id"::text WHERE "StoragePath" IS NULL;
            ALTER TABLE documents ALTER COLUMN "StoragePath" SET NOT NULL;
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_documents_StoragePath" ON documents ("StoragePath");
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_documents_StoragePath", table: "documents");
        migrationBuilder.DropColumn(name: "StoragePath", table: "documents");
    }
}
