using Microsoft.Extensions.AI;
using PolicyRag.Core;

namespace PolicyRag.Api;

/// <summary>Adds the prefixes that gemini-embedding-2 expects, then calls the model.</summary>
public class GeminiTextEmbedder(IEmbeddingGenerator<string, Embedding<float>> generator) : ITextEmbedder
{
    public const string Model = "gemini-embedding-2";
    public const int Dimensions = 768; // must match vector(768) in db/init.sql

    public Task<ReadOnlyMemory<float>> EmbedDocumentAsync(string text, CancellationToken ct = default) =>
        generator.GenerateVectorAsync($"title: none | text: {text}", cancellationToken: ct);

    public Task<ReadOnlyMemory<float>> EmbedQuestionAsync(string question, CancellationToken ct = default) =>
        generator.GenerateVectorAsync($"task: search result | query: {question}", cancellationToken: ct);
}
