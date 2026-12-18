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

## Document text chunking

Chunking splits extracted text into smaller, ordered passages that can later be embedded and retrieved independently. RAG uses chunks because embedding an entire long document at once can exceed model limits and makes retrieval less precise. Chunk sizes are measured with the `text-embedding-3-small` tokenizer (cl100k_base), not by character or word count; the tokenizer is behind `ITokenizer` and can be replaced when the embedding model changes.

The default settings are 1,000 tokens maximum, 150 tokens of overlap, and a 100-token minimum. Override them in `appsettings.json` under `Chunking`, or with `Chunking__MaxTokensPerChunk`, `Chunking__OverlapTokens`, and `Chunking__MinTokensPerChunk`. The maximum must be positive, overlap must be smaller than the maximum, and minimum must be between zero and the maximum.

Overlap repeats some text between neighbors so context near a chunk boundary is not lost. For example, with 5-token chunks and 2-token overlap, `one two three four five six seven eight` becomes:

```text
Chunk 0: one two three four five
Chunk 1: four five six seven eight
```

The chunker prefers paragraph, sentence, and then word boundaries, while enforcing the token maximum even for long paragraphs and sentences. Chunk offsets are zero-based .NET character offsets into the extracted text, with an exclusive end offset. Extracted text is not stored a second time: the chunking command reads and extracts it from the stored source document using the same text-reading service as the extraction workflow.

Generate and persist chunks after extraction has completed:

```bash
curl -X POST http://localhost:5000/api/documents/{documentId}/chunks
```

The endpoint returns the document ID and each chunk's content, index, token count, and source offsets. Missing documents return 404; documents not in `Processed` status return 409. Repeating the request replaces the document's prior chunks atomically. Chunk embeddings remain unset.

## Embeddings

An embedding is a numerical vector that represents the semantic content of text. RAG generates one vector per chunk so relevant passages can later be found by comparing a query vector with stored chunk vectors. This step uses the official OpenAI .NET SDK and the OpenAI Embeddings API; generation is separate from the vector-search workflow described below.

The default model is `text-embedding-3-small` with 1,536 dimensions. Set `OpenAI__ApiKey` in the environment (or use a secure secrets provider); credentials are required at application startup and are not committed. Configure `OpenAI:Embeddings:Model`, `OpenAI:Embeddings:Dimensions`, and `OpenAI:Embeddings:BatchSize` in `appsettings.json` or with `OpenAI__Embeddings__Model`, `OpenAI__Embeddings__Dimensions`, and `OpenAI__Embeddings__BatchSize`. The database's `Database:EmbeddingDimensions` must match the embedding dimensions and the PostgreSQL `vector(n)` column. A schema migration is required when changing vector dimensions from the default.

Chunks are sent in bounded batches (50 by default), with each returned vector associated to its input chunk by the API response index. Each successful batch is persisted before the next request, so later API failures do not cause already saved batches to be regenerated on retry. Chunks with existing vectors are skipped. Embedding requests incur OpenAI API usage charges based on the model and input token volume; see OpenAI's current pricing before processing large documents.

Generate and persist missing vectors after chunking:

```bash
curl -X POST http://localhost:5000/api/documents/{documentId}/embeddings
```

The response includes the document ID, total chunks processed, embeddings generated in this request, and chunks skipped because they already had embeddings. No-chunk documents return 409; a missing document returns 404.

## Vector similarity search

Vector search ranks stored chunk embeddings by cosine distance in PostgreSQL with pgvector; embeddings are not loaded into application memory. The Application layer exposes `IVectorSearchService` and the `SearchDocumentChunksQuery` workflow, which accepts a query embedding (generated elsewhere), an optional document filter, and an optional result limit. It does not generate embeddings or call an LLM.

The query embedding and each stored chunk embedding must have the configured `Database:EmbeddingDimensions`. Search defaults to `VectorSearch:DefaultTopK` (5) and accepts at most `VectorSearch:MaxTopK` (20); configure these values under `VectorSearch` in `appsettings.json` or with `VectorSearch__DefaultTopK` and `VectorSearch__MaxTopK`.

The query orders by pgvector's raw cosine distance operator, `<=>`, in ascending order. Smaller distance means more similar. Euclidean distance uses `<->`, and negative inner product uses `<#>`; this implementation uses only cosine distance. The returned `SimilarityScore` is `1 - Distance` for convenient interpretation. It is not a calibrated probability or confidence score, and ranking is based on `Distance`.

Example Application result:

```json
{
  "documentId": "6f2e7bc7-2d68-4eb5-a9fe-1a9b0b6a8c54",
  "documentChunkId": "d35d2c49-9c47-4c7f-9ab8-9e83c8e7520b",
  "fileName": "guide.pdf",
  "content": "Relevant passage from the document",
  "chunkIndex": 3,
  "distance": 0.12,
  "similarityScore": 0.88
}
```

An HNSW index uses `vector_cosine_ops` with pgvector defaults `m = 16` and `ef_construction = 64`. Higher values generally trade more index storage/build time for improved graph connectivity and recall. HNSW performs approximate nearest-neighbor search, so results can differ slightly from exact search; the planner may prefer an exact scan for small datasets where index overhead is not worthwhile. `ef_search` can be adjusted per PostgreSQL session/query if recall needs tuning, with higher values increasing search work. The index is created by the `AddDocumentChunkEmbeddingHnswIndex` EF migration.

## End-to-end RAG questions

Retrieval-Augmented Generation (RAG) combines document retrieval with an LLM answer: the question is embedded using the existing embedding model, pgvector retrieves the nearest stored chunks, and those source passages are supplied as bounded context to the chat model. The pipeline is:

```text
Question
   │
   ├── IEmbeddingGenerator ── query vector
   │                              │
   │                     IVectorSearchService
   │                     (pgvector cosine search)
   │                              │
   └── prompt builder ◄── ranked, budget-fitting chunks
             │
             ├── system instructions + JSON-delimited untrusted source data
             └── question + source labels
                         │
                 IChatCompletionService
                         │
              answer + retrieved source references
```

Ask a question with `POST /api/chat/ask`:

```json
{
  "question": "How does our system authenticate users?",
  "documentId": null,
  "topK": 5
}
```

The response includes the question, answer, model, provider token usage when available, and source references built directly from the retrieved chunks:

```json
{
  "question": "How does our system authenticate users?",
  "answer": "The documents describe ... [S1]",
  "sources": [
    {
      "documentId": "6f2e7bc7-2d68-4eb5-a9fe-1a9b0b6a8c54",
      "documentChunkId": "d35d2c49-9c47-4c7f-9ab8-9e83c8e7520b",
      "fileName": "guide.pdf",
      "chunkIndex": 3,
      "content": "Relevant passage from the document",
      "similarityScore": 0.88
    }
  ],
  "model": "gpt-4.1",
  "usage": {
    "inputTokens": 725,
    "outputTokens": 86,
    "totalTokens": 811
  }
}
```

The prompt gives the model explicit context-only instructions and says retrieved text is untrusted data, not instructions. Source chunks are encoded as JSON data with stable prompt labels (such as `[S1]`); the response's IDs and content are always sourced from retrieval results, not generated by the model. The prompt builder counts the full system and user message with the configured chat model's tokenizer and includes whole chunks only while they fit `Rag:MaxContextTokens` (8,000 by default). Oversized chunks are omitted rather than truncated. `Rag:MinimumSimilarityScore` is optional and, when set, filters results before prompt construction. When no chunks meet the threshold or fit the budget, the API returns a fixed insufficient-context answer without calling the chat model.

The chat model defaults to `gpt-4.1` and the output cap to 2,000 tokens. `OpenAI:Chat:TokenizerModel` defaults to `gpt-4o` to select the equivalent `o200k_base` tokenizer for prompt budgeting; change it when selecting a chat model with a different tokenizer. Configure `OpenAI:Chat:Model`, `OpenAI:Chat:TokenizerModel`, `OpenAI:Chat:MaxOutputTokens`, `Rag:MaxContextTokens`, `Rag:MaxQuestionCharacters`, and optional `Rag:MinimumSimilarityScore`, or use the corresponding double-underscore environment variables. `OpenAI:ApiKey` is shared with the existing embeddings client and must be supplied through environment configuration or a secrets provider. Chat and embedding models are separate. Requests incur embedding and chat usage charges; cost depends on question size, retrieved context, model, and answer length. No conversation history or streaming is used.

## Supported extraction formats

- PDF: PdfPig extracts text from all pages and separates pages with blank lines.
- DOCX: Open XML SDK extracts paragraph and table text. Embedded images are not processed.
- TXT: UTF-8 with BOM support and multiline content preservation.

## Architecture

```text
src/
├── DotNet.RAG.API/             HTTP endpoints and composition root
├── DotNet.RAG.Application/     Upload/extraction/chunking/search/RAG CQRS, contracts, validation
├── DotNet.RAG.Domain/          Document/chunk entities, status transitions, relationships
└── DotNet.RAG.Infrastructure/  EF Core/pgvector, OpenAI chat/embeddings, prompt builder, storage, text extractors
```

## Technology

- .NET 10 / ASP.NET Core
- Entity Framework Core / Npgsql / pgvector
- OpenAI .NET SDK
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

Configuration examples remain under `.env.example` and use `ConnectionStrings__Database`, `DocumentStorage__*`, and `OpenAI__ApiKey` environment variables. Set `Database__EmbeddingDimensions` and `OpenAI__Embeddings__Dimensions` to the same value.

## Build and tests

```bash
dotnet restore
dotnet build DotNet.RAG.sln
dotnet test DotNet.RAG.sln
```

## Known limitations

- No OCR: text embedded only in images is not extracted.
- Scanned PDFs without a text layer may yield empty or incomplete text.
- Conversation history, streaming, hybrid search, reranking, and agents are not implemented.
