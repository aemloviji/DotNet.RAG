# DotNet.RAG

A production-oriented .NET 10 Clean Architecture foundation for a RAG document intelligence API. It supports document upload and text extraction for PDF, DOCX, and TXT files.

## Document upload

Supported upload formats: PDF (`.pdf`), Microsoft Word (`.docx`), and plain text (`.txt`). The maximum file size is 20 MB. Files are stored in Azure Blob Storage and metadata is persisted in PostgreSQL.

```bash
curl -X POST http://localhost:5000/api/documents \
  -F "file=@./guide.pdf;type=application/pdf"
```

## Text extraction

After uploading a document, invoke extraction with:

```bash
curl -X POST http://localhost:5000/api/documents/{documentId}/extract
```

Example response:

```json
{
  "documentId": "6f2e7bc7-2d68-4eb5-a9fe-1a9b0b6a8c54",
  "fileName": "guide.pdf",
  "contentType": "application/pdf",
  "status": "Processed",
  "text": "Extracted document text"
}
```

The extraction use case downloads the original blob, selects an `IDocumentTextExtractor` by content type or validated extension, extracts text, and updates status from `Uploaded` to `Processing` and then `Processed`. Handled failures return status `Failed`.

## Supported extraction formats

- PDF: PdfPig extracts text from all pages and separates pages with blank lines.
- DOCX: Open XML SDK extracts paragraph and table text. Embedded images are not processed.
- TXT: UTF-8 with BOM support and multiline content preservation.

## Architecture

```text
src/
├── DotNet.RAG.API/             HTTP endpoints and composition root
├── DotNet.RAG.Application/     Upload/extraction CQRS, contracts, validation
├── DotNet.RAG.Domain/          Document entity, status transitions, relationships
└── DotNet.RAG.Infrastructure/  EF Core, Azure Blob Storage, PDF/DOCX/TXT extractors
```

## Technology

- .NET 10 / ASP.NET Core
- Entity Framework Core / Npgsql / pgvector
- MediatR / FluentValidation
- Azure.Storage.Blobs
- PdfPig
- DocumentFormat.OpenXml
- NUnit
- Docker Compose / Azurite / PostgreSQL

## Local setup

1. Copy `.env.example` to `.env`.
2. Start PostgreSQL and Azurite:

   ```bash
   docker compose up -d postgres azurite
   ```

3. Set database and storage configuration, then run:

   ```bash
dotnet run --project src/DotNet.RAG.API
   ```

4. Apply migrations:

   ```bash
   dotnet ef database update --project src/DotNet.RAG.Infrastructure --startup-project src/DotNet.RAG.API
   ```

Configuration examples remain under `.env.example` and use `ConnectionStrings__Database` plus `DocumentStorage__*` environment variables.

## Build and tests

```bash
dotnet restore
dotnet build DotNet.RAG.sln
dotnet test DotNet.RAG.sln
```

## Known limitations

- No OCR: text embedded only in images is not extracted.
- Scanned PDFs without a text layer may yield empty or incomplete text.
- Extracted text is returned by the use case and is not persisted in the Document entity.
- Text chunking, embeddings, vector search, OpenAI, and agents are not implemented.
