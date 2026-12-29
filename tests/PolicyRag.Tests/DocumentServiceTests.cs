using PolicyRag.Core;

namespace PolicyRag.Tests;

// Fakes replace Gemini and PostgreSQL, so these tests are fast, free and work offline.
public class DocumentServiceTests
{
    private readonly FakeEmbedder _embedder = new();
    private readonly FakeStore _store = new();

    private DocumentService CreateService() => new(new TextChunker(chunkSize: 2, overlap: 0), _embedder, _store);

    [Fact]
    public async Task IndexAsync_SavesEveryChunkWithItsOwnVector()
    {
        var count = await CreateService().IndexAsync("policy.txt", "a bb ccc dddd");

        Assert.Equal(2, count);
        Assert.Equal("policy.txt", _store.Source);
        Assert.Equal(["a bb", "ccc dddd"], _store.Saved!.Select(c => c.Chunk.Text));
        // The fake vector is the text length, so this proves vectors aren't mixed up.
        Assert.Equal([4f, 8f], _store.Saved!.Select(c => c.Embedding.Span[0]));
    }

    [Fact]
    public async Task IndexAsync_EmbeddingFails_SavesNothing()
    {
        _embedder.FailOn = "ccc dddd";

        await Assert.ThrowsAsync<HttpRequestException>(() => CreateService().IndexAsync("policy.txt", "a bb ccc dddd"));

        Assert.Null(_store.Saved);
    }

    [Fact]
    public async Task SearchAsync_EmbedsAsQuestionAndPassesTop()
    {
        await CreateService().SearchAsync("leave?", top: 5);

        Assert.Equal(-6f, _store.SearchedVector.Span[0]); // negative = embedded as a question
        Assert.Equal(5, _store.Top);
    }

    private class FakeEmbedder : ITextEmbedder
    {
        public string? FailOn { get; set; }

        public Task<ReadOnlyMemory<float>> EmbedDocumentAsync(string text, CancellationToken ct = default) =>
            text == FailOn
                ? throw new HttpRequestException("model unavailable")
                : Task.FromResult<ReadOnlyMemory<float>>(new float[] { text.Length });

        public Task<ReadOnlyMemory<float>> EmbedQuestionAsync(string question, CancellationToken ct = default) =>
            Task.FromResult<ReadOnlyMemory<float>>(new float[] { -question.Length });
    }

    private class FakeStore : IChunkStore
    {
        public string? Source { get; private set; }
        public IReadOnlyList<EmbeddedChunk>? Saved { get; private set; }
        public ReadOnlyMemory<float> SearchedVector { get; private set; }
        public int Top { get; private set; }

        public Task ReplaceDocumentAsync(string source, IReadOnlyList<EmbeddedChunk> chunks, CancellationToken ct = default)
        {
            (Source, Saved) = (source, chunks);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<SearchResult>> SearchAsync(ReadOnlyMemory<float> question, int top, CancellationToken ct = default)
        {
            (SearchedVector, Top) = (question, top);
            return Task.FromResult<IReadOnlyList<SearchResult>>([]);
        }
    }
}
