using DotNet.RAG.Application.Repositories;

namespace DotNet.RAG.Application.Repositories;

public partial interface IDocumentRepository
{
    Task UpdateAsync(DotNet.RAG.Domain.Entities.Document document, CancellationToken cancellationToken = default);
}
