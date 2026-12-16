# AGENTS.md

## Project Overview

DotNet.RAG is a document intelligence application built using ASP.NET Core and Retrieval-Augmented Generation (RAG).

The application allows users to upload documents, extract text, generate chunks and embeddings, and query documents using semantic search.

## Technology Stack

- .NET 10
- ASP.NET Core Web API
- Clean Architecture
- Entity Framework Core
- PostgreSQL
- pgvector
- Azure Blob Storage
- OpenAI API
- NUnit

## Architecture Rules

Follow Clean Architecture.

Project responsibilities:

- Domain: Business entities and domain rules.
- Application: Use cases, CQRS, interfaces and DTOs.
- Infrastructure: External integrations, database, storage and AI implementations.
- API: HTTP endpoints and application composition root.

Dependency direction must remain inward.

Application must not depend on Infrastructure.

Domain must not depend on external infrastructure libraries.

## Development Guidelines

- Follow existing project conventions.
- Prefer simple and maintainable solutions.
- Use asynchronous APIs and CancellationToken.
- Enable nullable reference types.
- Use dependency injection.
- Keep configuration strongly typed.
- Never hardcode secrets.
- Avoid unnecessary abstractions.
- Avoid introducing new dependencies without justification.
- Write NUnit tests for new functionality.
- Do not duplicate existing functionality.
- Preserve backward compatibility unless explicitly instructed otherwise.

## Database Guidelines

- Use EF Core migrations for schema changes.
- Use PostgreSQL and pgvector for vector storage.
- Keep embedding dimensions consistent with the configured embedding model.
- Use appropriate indexes and database constraints.
- Avoid unnecessary database round trips.

## AI Integration Guidelines

- Use the official OpenAI .NET SDK.
- Keep model configuration externalized.
- Keep embedding generation separate from document processing.
- Make embedding generation idempotent.
- Do not expose OpenAI SDK types in Application or Domain.

## Before Completing Any Task

1. Inspect the existing implementation.
2. Understand current architecture and dependencies.
3. Implement only the requested scope.
4. Add or update tests.
5. Build the complete solution.
6. Run all relevant tests.
7. Update README when functionality changes.
8. Report architectural decisions and outstanding issues.

Do not implement future roadmap tasks unless explicitly requested.
