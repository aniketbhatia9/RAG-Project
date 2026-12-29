namespace PolicyRag.Core;

/// <summary>Asks the language model to answer from the given passages only.</summary>
public interface IAnswerWriter
{
    Task<DraftAnswer> WriteAsync(string question, IReadOnlyList<SearchResult> passages, CancellationToken ct = default);
}

/// <summary>What the model returns. Passage numbers start at 1.</summary>
public record DraftAnswer(bool Found, string? Answer, int[]? PassageNumbers);

public record AskResult(bool Found, string Answer, IReadOnlyList<SearchResult> Sources);

/// <summary>Full RAG flow: find passages, let the model answer, then check its sources.</summary>
public class AnswerService(DocumentService documents, IAnswerWriter writer)
{
    public const string NotFoundMessage = "I don't know. I couldn't find that in the policy documents.";

    public async Task<AskResult> AskAsync(string question, CancellationToken ct = default)
    {
        var passages = await documents.SearchAsync(question, top: 3, ct);
        if (passages.Count == 0) return NotFound();

        var draft = await writer.WriteAsync(question, passages, ct);

        // Models can invent a source, so keep only numbers that match a passage we sent.
        var sources = (draft.PassageNumbers ?? [])
            .Distinct()
            .Where(n => n >= 1 && n <= passages.Count)
            .Select(n => passages[n - 1])
            .ToList();

        // No answer, or an answer with no valid source: don't show it.
        if (!draft.Found || string.IsNullOrWhiteSpace(draft.Answer) || sources.Count == 0)
            return NotFound();

        return new AskResult(true, draft.Answer, sources);
    }

    private static AskResult NotFound() => new(false, NotFoundMessage, []);
}
