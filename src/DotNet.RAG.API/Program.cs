using DotNet.RAG.API.Configuration;
using DotNet.RAG.API.HealthChecks;
using DotNet.RAG.Application;
using DotNet.RAG.Application.Documents.Upload;
using DotNet.RAG.Application.Documents.Extract;
using DotNet.RAG.Infrastructure;
using FluentValidation;
using MediatR;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddOptions<OpenAiOptions>()
    .Bind(builder.Configuration.GetSection(OpenAiOptions.SectionName));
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
        UnsupportedDocumentFormatException => StatusCodes.Status422UnprocessableEntity,
        DotNet.RAG.Application.TextExtraction.DocumentTextExtractionException => StatusCodes.Status422UnprocessableEntity,
        _ => StatusCodes.Status500InternalServerError
    };
    await context.Response.WriteAsJsonAsync(new
    {
        title = context.Response.StatusCode == 500 ? "Unexpected server error" : "Document extraction failed",
        status = context.Response.StatusCode,
        detail = exceptionFeature?.Error.Message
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

app.Run();

public partial class Program;
