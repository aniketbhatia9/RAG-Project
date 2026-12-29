namespace PolicyRag.Core;

/// <summary>The two halves of retrieval: index a document, then search it.</summary>
public class DocumentService(TextChunker chunker, ITextEmbedder embedder, IChunkStore store)
{
    /// <summary>Splits, embeds and saves a document. Returns the number of chunks saved.</summary>
    public async Task<int> IndexAsync(string source, string text, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        // Embed everything before saving, so a failed API call leaves the old version in place.
        var embedded = new List<EmbeddedChunk>();
        foreach (var chunk in chunker.Split(text))
            embedded.Add(new EmbeddedChunk(chunk, await embedder.EmbedDocumentAsync(chunk.Text, ct)));

        await store.ReplaceDocumentAsync(source, embedded, ct);
        return embedded.Count;
    }

    public async Task<IReadOnlyList<SearchResult>> SearchAsync(string question, int top = 3, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(question);

        var vector = await embedder.EmbedQuestionAsync(question, ct);
        return await store.SearchAsync(vector, top, ct);
    }
}
