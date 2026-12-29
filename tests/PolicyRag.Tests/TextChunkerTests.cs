using PolicyRag.Core;

namespace PolicyRag.Tests;

public class TextChunkerTests
{
    // Builds "w1 w2 w3 ..." so expected results are easy to read.
    private static string Words(int count) =>
        string.Join(' ', Enumerable.Range(1, count).Select(i => $"w{i}"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \n ")]
    public void Split_EmptyText_ReturnsNoChunks(string? text)
    {
        Assert.Empty(new TextChunker().Split(text));
    }

    [Fact]
    public void Split_ShortText_ReturnsOneChunk()
    {
        var chunk = Assert.Single(new TextChunker(chunkSize: 10, overlap: 2).Split("Leave is 30 days"));

        Assert.Equal(new TextChunk(0, "Leave is 30 days"), chunk);
    }

    [Fact]
    public void Split_LongText_RepeatsOverlapInNextChunk()
    {
        var chunks = new TextChunker(chunkSize: 4, overlap: 1).Split(Words(10));

        Assert.Equal(
            ["w1 w2 w3 w4", "w4 w5 w6 w7", "w7 w8 w9 w10"],
            chunks.Select(c => c.Text));
        Assert.Equal([0, 1, 2], chunks.Select(c => c.Index));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(5, -1)]
    [InlineData(5, 5)]
    public void Constructor_InvalidSettings_Throws(int chunkSize, int overlap)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TextChunker(chunkSize, overlap));
    }
}
