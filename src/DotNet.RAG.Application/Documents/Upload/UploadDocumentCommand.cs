using MediatR;

namespace DotNet.RAG.Application.Documents.Upload;

public sealed record UploadDocumentCommand(
    Stream Content,
    string FileName,
    string ContentType,
    long Length) : IRequest<UploadDocumentResponse>;
