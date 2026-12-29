using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.Extensions.AI;
using Npgsql;
using PolicyRag.Api;
using PolicyRag.Core;

var builder = WebApplication.CreateBuilder(args);

// Both are secrets: the key is an environment variable, the connection string is in user-secrets.
var apiKey = builder.Configuration["GEMINI_API_KEY"]
    ?? throw new InvalidOperationException("Set the GEMINI_API_KEY environment variable.");
var connectionString = builder.Configuration.GetConnectionString("PolicyRag")
    ?? throw new InvalidOperationException("Set ConnectionStrings:PolicyRag in user-secrets.");

builder.Services.AddProblemDetails();

builder.Services.AddSingleton(_ =>
{
    var dataSource = new NpgsqlDataSourceBuilder(connectionString);
    dataSource.UseVector(); // teaches Npgsql the pgvector type
    return dataSource.Build();
});
// Gemini is sometimes briefly overloaded, so retry with a growing delay before giving up.
builder.Services.AddSingleton(_ => new Client(apiKey: apiKey, httpOptions: new HttpOptions
{
    Timeout = 30_000, // milliseconds
    RetryOptions = new HttpRetryOptions { Attempts = 4, InitialDelay = 1, MaxDelay = 8 } // seconds
}));
builder.Services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(services =>
    services.GetRequiredService<Client>().Models
        .AsIEmbeddingGenerator(GeminiTextEmbedder.Model, GeminiTextEmbedder.Dimensions));

// Smaller chunks than the default, because each policy section is only about 40 words.
builder.Services.AddSingleton(new TextChunker(chunkSize: 60, overlap: 15));
builder.Services.AddSingleton<ITextEmbedder, GeminiTextEmbedder>();
builder.Services.AddSingleton<IChunkStore, PostgresChunkStore>();
builder.Services.AddSingleton<DocumentService>();

builder.Services.AddSingleton<IChatClient>(services =>
    services.GetRequiredService<Client>().AsIChatClient(GeminiAnswerWriter.Model));
builder.Services.AddSingleton<IAnswerWriter, GeminiAnswerWriter>();
builder.Services.AddSingleton<AnswerService>();

var app = builder.Build();

// Errors return a plain response without internal details:
// 503 "try again later" when Gemini is overloaded or rate-limited, otherwise 500.
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = error => error is ServerError or ClientError { StatusCode: 429 }
        ? StatusCodes.Status503ServiceUnavailable
        : StatusCodes.Status500InternalServerError
});

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// Shows how a document would be split.
app.MapPost("/api/chunks/preview", (PreviewRequest request, TextChunker chunker) =>
{
    if (string.IsNullOrWhiteSpace(request.Text))
        return Results.BadRequest(new { error = "Text is required." });

    var chunks = chunker.Split(request.Text);
    return Results.Ok(new { count = chunks.Count, chunks });
});

// Adds a document, or replaces it if the source name already exists.
app.MapPost("/api/documents", async (IndexRequest request, DocumentService documents, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.Source) || string.IsNullOrWhiteSpace(request.Text))
        return Results.BadRequest(new { error = "Source and text are required." });
    if (request.Text.Length > 100_000)
        return Results.BadRequest(new { error = "Text is limited to 100,000 characters." });

    var saved = await documents.IndexAsync(request.Source, request.Text, ct);
    return Results.Ok(new { request.Source, chunks = saved });
});

app.MapPost("/api/search", async (SearchRequest request, DocumentService documents, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.Question) || request.Question.Length > 1000)
        return Results.BadRequest(new { error = "A question of up to 1,000 characters is required." });

    return Results.Ok(await documents.SearchAsync(request.Question, Math.Clamp(request.Top ?? 3, 1, 10), ct));
});

// The full RAG flow: search, then answer from what was found.
app.MapPost("/api/ask", async (AskRequest request, AnswerService answers, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.Question) || request.Question.Length > 1000)
        return Results.BadRequest(new { error = "A question of up to 1,000 characters is required." });

    return Results.Ok(await answers.AskAsync(request.Question, ct));
});

app.Run();

public record PreviewRequest(string? Text);
public record IndexRequest(string? Source, string? Text);
public record SearchRequest(string? Question, int? Top);
public record AskRequest(string? Question);
