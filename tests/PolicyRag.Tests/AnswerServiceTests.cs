using PolicyRag.Core;

namespace PolicyRag.Tests;

public class AnswerServiceTests
{
    private static readonly SearchResult Sick = new("policy.txt", 1, "Sick leave is 12 days.", 0.7);
    private static readonly SearchResult Remote = new("policy.txt", 3, "Remote work is 2 days a week.", 0.6);

    private static (AnswerService Service, FakeWriter Writer) Create(DraftAnswer draft, params SearchResult[] passages)
    {
        var writer = new FakeWriter(draft);
        var stub = new StubSearch(passages);
        return (new AnswerService(new DocumentService(new TextChunker(), stub, stub), writer), writer);
    }

    [Fact]
    public async Task AskAsync_Answered_ReturnsOnlyTheCitedSource()
    {
        var (service, _) = Create(new DraftAnswer(true, "12 days.", [1]), Sick, Remote);

        var result = await service.AskAsync("How many sick days?");

        Assert.True(result.Found);
        Assert.Equal("12 days.", result.Answer);
        Assert.Equal([Sick], result.Sources);
    }

    [Fact]
    public async Task AskAsync_ModelFindsNoAnswer_SaysDontKnow()
    {
        var (service, _) = Create(new DraftAnswer(false, "Paris", [1]), Sick);

        var result = await service.AskAsync("Capital of France?");

        Assert.False(result.Found);
        Assert.Equal(AnswerService.NotFoundMessage, result.Answer);
        Assert.Empty(result.Sources);
    }

    [Fact]
    public async Task AskAsync_ModelInventsSource_SaysDontKnow()
    {
        var (service, _) = Create(new DraftAnswer(true, "50 days.", [0, 9]), Sick);

        Assert.False((await service.AskAsync("How many sick days?")).Found);
    }

    [Fact]
    public async Task AskAsync_NoPassages_DoesNotCallTheModel()
    {
        var (service, writer) = Create(new DraftAnswer(true, "Anything", [1]));

        Assert.False((await service.AskAsync("How many sick days?")).Found);
        Assert.Equal(0, writer.Calls);
    }

    private class FakeWriter(DraftAnswer draft) : IAnswerWriter
    {
        public int Calls { get; private set; }

        public Task<DraftAnswer> WriteAsync(string question, IReadOnlyList<SearchResult> passages, CancellationToken ct = default)
        {
            Calls++;
            return Task.FromResult(draft);
        }
    }

    private class StubSearch(IReadOnlyList<SearchResult> results) : ITextEmbedder, IChunkStore
    {
        public Task<ReadOnlyMemory<float>> EmbedDocumentAsync(string text, CancellationToken ct = default) =>
            Task.FromResult(ReadOnlyMemory<float>.Empty);
        public Task<ReadOnlyMemory<float>> EmbedQuestionAsync(string question, CancellationToken ct = default) =>
            Task.FromResult(ReadOnlyMemory<float>.Empty);
        public Task ReplaceDocumentAsync(string source, IReadOnlyList<EmbeddedChunk> chunks, CancellationToken ct = default) =>
            Task.CompletedTask;
        public Task<IReadOnlyList<SearchResult>> SearchAsync(ReadOnlyMemory<float> question, int top, CancellationToken ct = default) =>
            Task.FromResult(results);
    }
}
