using DotNet.RAG.Domain.Enums;

namespace DotNet.RAG.Domain.Entities;

public sealed partial class Document
{
    public void MarkProcessing()
    {
        if (Status is not (DocumentStatus.Uploaded or DocumentStatus.Failed))
            throw new InvalidOperationException($"Document cannot move to Processing from status {Status}.");
        Status = DocumentStatus.Processing;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkProcessed()
    {
        if (Status != DocumentStatus.Processing)
            throw new InvalidOperationException($"Document cannot move to Processed from status {Status}.");
        Status = DocumentStatus.Processed;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
