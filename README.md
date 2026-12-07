# DotNet.RAG

A production-oriented .NET 10 Clean Architecture foundation for a RAG document intelligence API. This repository establishes the API, domain, application, and PostgreSQL infrastructure layers; document ingestion, parsing, chunking, embedding generation, and retrieval are intentionally not implemented.

## Architecture

```text
src/
├── DotNet.RAG.API/             ASP.NET Core endpoints, composition root, health checks, Swagger
├── DotNet.RAG.Application/     MediatR/validation registration and application contracts
├── DotNet.RAG.Domain/          Infrastructure-independent document entities and status enum
└── DotNet.RAG.Infrastructure/  EF Core, PostgreSQL/pgvector, persistence configuration and repositories

tests/
├── DotNet.RAG.UnitTests/       NUnit domain and application registration tests
└── DotNet.RAG.IntegrationTests/ NUnit EF model/configuration tests (no running DB required)
```

Dependencies flow inward: API composes Application and Infrastructure; Infrastructure implements Application persistence contracts and references Domain; Domain has no external package dependencies.

## Technology

- .NET 10 / ASP.NET Core Minimal API
- Entity Framework Core with PostgreSQL (Npgsql) and pgvector
- MediatR and FluentValidation integration points
- Swagger/OpenAPI
- NUnit
- Docker Compose

## Prerequisites

- .NET 10 SDK
- Docker and Docker Compose
- Optional: `dotnet-ef` tool for creating future migrations (`dotnet tool install --global dotnet-ef --version 10.0.0`)

## Local setup

1. Copy `.env.example` to `.env` and replace its placeholder password with a local-only value.
2. Start PostgreSQL with `docker compose up -d postgres`.
3. Set the API connection string in the shell or your local secret store. For example:

   ```bash
   export ConnectionStrings__Database='Host=localhost;Port=5432;Database=dotnet_rag;Username=rag_user;Password=YOUR_LOCAL_PASSWORD'
   dotnet run --project src/DotNet.RAG.API
   ```

   PowerShell uses `$env:ConnectionStrings__Database = 'Host=localhost;Port=5432;Database=dotnet_rag;Username=rag_user;Password=YOUR_LOCAL_PASSWORD'`.
4. Open `/swagger` in Development. `/health` is liveness; `/health/ready` checks PostgreSQL connectivity.

The API requires `ConnectionStrings__Database`; credentials are deliberately not committed. OpenAI and document storage options are placeholders only and are not consumed by integrations yet.

## Docker Compose

Compose runs `pgvector/pgvector:pg17` and persists data in a named volume. Compose requires values from `.env` (the committed `.env.example` is only a template):

```bash
cp .env.example .env
# edit .env to set a local password
docker compose up -d postgres
docker compose logs -f postgres
```

## Database migrations

An initial migration is included and creates the `vector` extension, `documents`, and `document_chunks` tables with the document relationship, cascade delete, timestamp/file metadata constraints, and unique per-document chunk index. The migration's vector column dimension is 1536 by default.

```bash
dotnet tool install --global dotnet-ef --version 10.0.0
dotnet ef database update --project src/DotNet.RAG.Infrastructure --startup-project src/DotNet.RAG.API
```

Set `ConnectionStrings__Database` before applying migrations. `Database:EmbeddingDimensions` (environment form `Database__EmbeddingDimensions`) configures EF's vector column mapping; it defaults to 1536. If you change it after the initial migration, generate and apply a follow-up migration so the database column matches the configured dimension.

## Build and tests

```bash
dotnet restore
dotnet build DotNet.RAG.sln
dotnet test DotNet.RAG.sln
```

The integration test validates EF's model mapping without needing a live database. For real database integration tests, provide a disposable PostgreSQL instance and add explicit migration/connectivity tests.

## Configuration

- `ConnectionStrings:Database` / `ConnectionStrings__Database`: PostgreSQL connection (required).
- `Database:EmbeddingDimensions`: pgvector column dimension (default 1536; pgvector dense vectors support up to 2000 dimensions).
- `OpenAI`: reserved model configuration; no client or API calls are implemented.
- `DocumentStorage`: reserved provider/path configuration; no storage integration is implemented.

Keep credentials and API keys in environment variables, user secrets, or a secret manager. Never commit `.env` or local settings containing secrets.

## Out of scope

Document upload, PDF/DOCX parsing, chunking, embedding generation, OpenAI calls, vector similarity search, and agent functionality are deliberately deferred.
