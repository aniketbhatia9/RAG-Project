namespace PolicyRag.Core;

/// <summary>Turns text into vectors. Documents and questions are embedded slightly differently.</summary>
public interface ITextEmbedder
{
    Task<ReadOnlyMemory<float>> EmbedDocumentAsync(string text, CancellationToken ct = default);
    Task<ReadOnlyMemory<float>> EmbedQuestionAsync(string question, CancellationToken ct = default);
}

/// <summary>Saves chunks with their vectors and finds the closest ones.</summary>
public interface IChunkStore
{
    Task ReplaceDocumentAsync(string source, IReadOnlyList<EmbeddedChunk> chunks, CancellationToken ct = default);
    Task<IReadOnlyList<SearchResult>> SearchAsync(ReadOnlyMemory<float> question, int top, CancellationToken ct = default);
}

public record EmbeddedChunk(TextChunk Chunk, ReadOnlyMemory<float> Embedding);

/// <summary>Similarity: higher means closer in meaning.</summary>
public record SearchResult(string Source, int ChunkIndex, string Text, double Similarity);
