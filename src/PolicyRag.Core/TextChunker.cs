namespace PolicyRag.Core;

/// <summary>
/// Splits text into overlapping groups of words.
/// The overlap repeats the end of one chunk at the start of the next, so a
/// sentence that falls on a boundary is less likely to lose its meaning.
/// </summary>
public class TextChunker
{
    private readonly int _chunkSize;
    private readonly int _overlap;

    public TextChunker(int chunkSize = 120, int overlap = 20)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunkSize);
        ArgumentOutOfRangeException.ThrowIfNegative(overlap);
        // If overlap >= chunkSize, the window would never move forward.
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(overlap, chunkSize);

        _chunkSize = chunkSize;
        _overlap = overlap;
    }

    public IReadOnlyList<TextChunk> Split(string? text)
    {
        var chunks = new List<TextChunk>();
        if (string.IsNullOrWhiteSpace(text)) return chunks;

        // A null separator splits on any whitespace: spaces, tabs and new lines.
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var step = _chunkSize - _overlap;

        for (var start = 0; start < words.Length; start += step)
        {
            var count = Math.Min(_chunkSize, words.Length - start);
            chunks.Add(new TextChunk(chunks.Count, string.Join(' ', words, start, count)));

            // This chunk reached the end, so another would only repeat the overlap.
            if (start + count == words.Length) break;
        }

        return chunks;
    }
}
