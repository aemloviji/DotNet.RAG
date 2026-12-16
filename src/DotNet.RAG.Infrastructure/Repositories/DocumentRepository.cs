using DotNet.RAG.Application.Repositories;
using DotNet.RAG.Domain.Entities;
using DotNet.RAG.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DotNet.RAG.Infrastructure.Repositories;

public sealed partial class DocumentRepository(ApplicationDbContext dbContext) : IDocumentRepository
{
    public Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Documents.Include(document => document.Chunks)
            .SingleOrDefaultAsync(document => document.Id == id, cancellationToken);

    public async Task AddAsync(Document document, CancellationToken cancellationToken = default)
    {
        await dbContext.Documents.AddAsync(document, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
