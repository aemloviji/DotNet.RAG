using DotNet.RAG.API.HealthChecks;
using DotNet.RAG.Application;
using DotNet.RAG.Application.Chunking;
using DotNet.RAG.Application.Configuration;
using DotNet.RAG.Application.Documents.Chunk;
using DotNet.RAG.Application.Documents.Ask;
using DotNet.RAG.Application.Documents.Embeddings;
using DotNet.RAG.Application.Documents.Extract;
using DotNet.RAG.Application.Documents.Upload;
using DotNet.RAG.Infrastructure;
using FluentValidation;
using MediatR;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddOptions<TextChunkingOptions>()
    .Bind(builder.Configuration.GetSection(TextChunkingOptions.SectionName))
    .Validate(options => options.IsValid,
        "MaxTokensPerChunk must be positive; OverlapTokens must be non-negative and smaller than MaxTokensPerChunk; MinTokensPerChunk must be non-negative and no greater than MaxTokensPerChunk.")
    .ValidateOnStart();
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandler(exceptionApp => exceptionApp.Run(async context =>
{
    var exceptionFeature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
    context.Response.StatusCode = exceptionFeature?.Error switch
    {
        DocumentNotFoundException => StatusCodes.Status404NotFound,
        RagQueryValidationException => StatusCodes.Status400BadRequest,
        RagProviderException => StatusCodes.Status502BadGateway,
        DotNet.RAG.Application.Chat.ChatCompletionException => StatusCodes.Status502BadGateway,
        DocumentNotProcessedException => StatusCodes.Status409Conflict,
        DocumentHasNoChunksException => StatusCodes.Status409Conflict,
        EmbeddingGenerationException => StatusCodes.Status502BadGateway,
        UnsupportedDocumentFormatException => StatusCodes.Status422UnprocessableEntity,
        DotNet.RAG.Application.TextExtraction.DocumentTextExtractionException => StatusCodes.Status422UnprocessableEntity,
        _ => StatusCodes.Status500InternalServerError
    };
    var error = exceptionFeature?.Error;
    await context.Response.WriteAsJsonAsync(new
    {
        title = context.Response.StatusCode switch
        {
            StatusCodes.Status404NotFound => "Document not found",
            StatusCodes.Status400BadRequest => "Invalid question request",
            StatusCodes.Status409Conflict => "Document is not ready for chunking",
            StatusCodes.Status502BadGateway => "AI provider request failed",
            StatusCodes.Status422UnprocessableEntity => "Document processing failed",
            _ => "Unexpected server error"
        },
        status = context.Response.StatusCode,
        detail = error?.Message,
        errors = error is RagQueryValidationException validationException
            ? new Dictionary<string, string[]> { [validationException.Field] = [validationException.Message] }
            : null
    });
}));

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapGet("/", () => Results.Ok(new { service = "DotNet.RAG", status = "running" }))
    .WithName("GetServiceStatus");
app.MapHealthChecks("/health");
app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.MapPost("/api/documents", async (
    HttpRequest request,
    IMediator mediator,
    IValidator<UploadDocumentCommand> validator,
    CancellationToken cancellationToken) =>
{
    if (!request.HasFormContentType)
        return Results.BadRequest(new { error = "Content type must be multipart/form-data." });

    var form = await request.ReadFormAsync(cancellationToken);
    var file = form.Files.GetFile("file");
    if (file is null)
        return Results.BadRequest(new { error = "A file is required.", field = "file" });

    await using var stream = file.OpenReadStream();
    var command = new UploadDocumentCommand(stream, file.FileName, file.ContentType, file.Length);
    var validation = await validator.ValidateAsync(command, cancellationToken);
    if (!validation.IsValid)
        return Results.ValidationProblem(validation.Errors
            .GroupBy(error => error.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray()));

    var response = await mediator.Send(command, cancellationToken);
    return Results.Created($"/api/documents/{response.Id}", response);
})
.DisableAntiforgery()
.Accepts<IFormFile>("multipart/form-data")
.WithName("UploadDocument");

app.MapPost("/api/documents/{documentId:guid}/extract", async (
    Guid documentId,
    IMediator mediator,
    CancellationToken cancellationToken) =>
{
    var response = await mediator.Send(new ExtractDocumentTextCommand(documentId), cancellationToken);
    return Results.Ok(response);
})
.WithName("ExtractDocumentText")
.WithSummary("Extract text from an uploaded PDF, DOCX, or TXT document.");

app.MapPost("/api/documents/{documentId:guid}/chunks", async (
    Guid documentId,
    IMediator mediator,
    CancellationToken cancellationToken) =>
{
    var response = await mediator.Send(new CreateDocumentChunksCommand(documentId), cancellationToken);
    return Results.Ok(response);
})
.WithName("CreateDocumentChunks")
.WithSummary("Generate and persist token-based chunks for a processed document.");

app.MapPost("/api/documents/{documentId:guid}/embeddings", async (
    Guid documentId,
    IMediator mediator,
    CancellationToken cancellationToken) =>
{
    var response = await mediator.Send(new GenerateDocumentEmbeddingsCommand(documentId), cancellationToken);
    return Results.Ok(response);
})
.WithName("GenerateDocumentEmbeddings")
.WithSummary("Generate and persist OpenAI embeddings for unembedded document chunks.");

app.MapPost("/api/chat/ask", async (
    AskQuestionQuery query,
    IMediator mediator,
    CancellationToken cancellationToken) =>
{
    var response = await mediator.Send(query, cancellationToken);
    return Results.Ok(response);
})
.WithName("AskQuestion")
.WithSummary("Answer a natural-language question using retrieved document context.");

app.Run();

public partial class Program;
