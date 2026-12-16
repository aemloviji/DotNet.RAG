using DotNet.RAG.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DotNet.RAG.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261216000000_AddDocumentChunkTokenOffsets")]
public sealed class AddDocumentChunkTokenOffsets : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "TokenCount",
            table: "document_chunks",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "StartOffset",
            table: "document_chunks",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "EndOffset",
            table: "document_chunks",
            type: "integer",
            nullable: false,
            defaultValue: 0);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "TokenCount", table: "document_chunks");
        migrationBuilder.DropColumn(name: "StartOffset", table: "document_chunks");
        migrationBuilder.DropColumn(name: "EndOffset", table: "document_chunks");
    }
}
