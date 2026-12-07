# DotNet.RAG

A production-oriented .NET 10 Clean Architecture foundation for a RAG document intelligence API. It currently supports uploading PDF, DOCX, and TXT documents to Azure Blob Storage while persisting metadata in PostgreSQL. Text extraction, chunking, embeddings, and retrieval are not implemented.

## Document upload

Supported formats:

- PDF (`.pdf`, `application/pdf`)
- Word (`.docx`, `application/vnd.openxmlformats-officedocument.wordprocessingml.document`)
- Text (`.txt`, `text/plain`)

A document must not exceed 20 MB. The API validates both the file extension and the supplied MIME type, generates a collision-resistant blob name, preserves the original filename in PostgreSQL metadata, and removes the uploaded blob if database persistence fails.

```bash
curl -X POST http://localhost:5000/api/documents \
  -F "file=@./guide.pdf;type=application/pdf"
```

The endpoint returns `201 Created` with the document ID and metadata. Swagger is available at `/swagger` in Development.

## Architecture

```text
src/
├── DotNet.RAG.API/             Minimal API endpoints and composition root
├── DotNet.RAG.Application/     CQRS commands, validation, DTOs, repository/storage abstractions
├── DotNet.RAG.Domain/          Document domain entities and statuses
└── DotNet.RAG.Infrastructure/  EF Core, PostgreSQL/pgvector, and Azure Blob Storage
```

## Technology

- .NET 10 / ASP.NET Core
- Entity Framework Core / Npgsql / pgvector
- MediatR / FluentValidation
- Azure.Storage.Blobs
- NUnit
- Docker Compose / Azurite / PostgreSQL

## Prerequisites

- .NET 10 SDK
- Docker and Docker Compose
- Optional `dotnet-ef` tool

## Local setup

1. Copy `.env.example` to `.env` and replace placeholder secrets.
2. Start PostgreSQL and Azurite:

   ```bash
   docker compose up -d postgres azurite
   ```

3. Azurite exposes Blob service port `10000`. Configure the API with:

   ```bash
   export ConnectionStrings__Database='Host=localhost;Port=5432;Database=dotnet_rag;Username=rag_user;Password=YOUR_LOCAL_PASSWORD'
   export DocumentStorage__Provider='AzureBlob'
   export DocumentStorage__ConnectionString='UseDevelopmentStorage=true'
   export DocumentStorage__ContainerName='documents'
   dotnet run --project src/DotNet.RAG.API
   ```

   If the API runs in Docker and connects to Azurite by container name, use the Azurite emulator connection string with endpoint URLs for the `azurite` host instead.

4. Apply migrations:

   ```bash
   dotnet ef database update --project src/DotNet.RAG.Infrastructure --startup-project src/DotNet.RAG.API
   ```

## Azure Blob Storage configuration

Strongly typed options are under `DocumentStorage`:

- `Provider=AzureBlob`
- `ConnectionString`: Azure Storage connection string or `UseDevelopmentStorage=true`
- `ContainerName=documents`

Environment variables:

```dotenv
DocumentStorage__Provider=AzureBlob
DocumentStorage__ConnectionString=UseDevelopmentStorage=true
DocumentStorage__ContainerName=documents
```

Never commit real credentials. Azure Storage connection strings are optional to commit? No; keep them in environment variables or secret managers.

## Database migrations

The upload migration adds `StoragePath` to `documents` and a unique index. For existing databases, apply:

```bash
dotnet ef database update --project src/DotNet.RAG.Infrastructure --startup-project src/DotNet.RAG.API
```

The vector configuration remains separate and defaults to 1536 dimensions.

## Health checks

- `/health`: liveness
- `/health/ready`: PostgreSQL readiness

## Build and tests

```bash
dotnet restore
dotnet build DotNet.RAG.sln
dotnet test DotNet.RAG.sln
```

## Out of scope

Text extraction, PDF/DOCX parsing, chunking, embedding generation, OpenAI calls, vector search, and AI agents are not implemented.
