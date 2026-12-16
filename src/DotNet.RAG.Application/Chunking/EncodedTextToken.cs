namespace DotNet.RAG.Application.Chunking;

public sealed record EncodedTextToken(int Id, int StartOffset, int EndOffset);
