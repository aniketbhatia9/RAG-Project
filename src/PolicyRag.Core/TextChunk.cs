namespace PolicyRag.Core;

/// <summary>One piece of a document. Index is its position, so we can cite it later.</summary>
public record TextChunk(int Index, string Text);
