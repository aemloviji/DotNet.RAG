using DotNet.RAG.Application.Repositories;
using DotNet.RAG.Infrastructure.Persistence;

namespace DotNet.RAG.Infrastructure.Repositories;

public sealed partial class DocumentRepository
{
    public async Task UpdateAsync(DotNet.RAG.Domain.Entities.Document document, CancellationToken cancellationToken = default)
    {
        dbContext.Documents.Update(document);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
