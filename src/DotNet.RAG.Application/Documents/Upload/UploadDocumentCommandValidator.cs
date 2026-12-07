using FluentValidation;

namespace DotNet.RAG.Application.Documents.Upload;

public sealed class UploadDocumentCommandValidator : AbstractValidator<UploadDocumentCommand>
{
    public const long MaximumFileSize = 20 * 1024 * 1024;

    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".docx", ".txt"
    };

    private static readonly HashSet<string> SupportedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "text/plain"
    };

    public UploadDocumentCommandValidator()
    {
        RuleFor(command => command.Content)
            .NotNull().WithMessage("A document file is required.");
        RuleFor(command => command.FileName)
            .NotEmpty().WithMessage("A file name is required.")
            .Must(fileName => SupportedExtensions.Contains(Path.GetExtension(fileName)))
            .WithMessage("Only PDF, DOCX, and TXT files are supported.");
        RuleFor(command => command.ContentType)
            .Must(type => SupportedContentTypes.Contains(type))
            .WithMessage("The file MIME type is not supported.");
        RuleFor(command => command.Length)
            .GreaterThan(0).WithMessage("The file must not be empty.")
            .LessThanOrEqualTo(MaximumFileSize).WithMessage("The file size must not exceed 20 MB.");
    }
}
