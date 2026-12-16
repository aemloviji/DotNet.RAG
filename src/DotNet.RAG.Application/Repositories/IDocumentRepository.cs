using DotNet.RAG.Domain.Entities;

namespace DotNet.RAG.Application.Repositories;

/// <summary>Persistence operations for documents; implementations belong to Infrastructure.</summary>
public partial interface IDocumentRepository
{
    Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(Document document, CancellationToken cancellationToken = default);
}
