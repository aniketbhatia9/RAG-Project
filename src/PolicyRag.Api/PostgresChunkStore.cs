using Npgsql;
using Pgvector;
using PolicyRag.Core;

namespace PolicyRag.Api;

public class PostgresChunkStore(NpgsqlDataSource db) : IChunkStore
{
    /// <summary>Deletes the old version and saves the new one in one transaction.</summary>
    public async Task ReplaceDocumentAsync(string source, IReadOnlyList<EmbeddedChunk> chunks, CancellationToken ct = default)
    {
        await using var connection = await db.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);

        await using (var delete = new NpgsqlCommand("DELETE FROM chunks WHERE source = $1", connection, transaction))
        {
            delete.Parameters.AddWithValue(source);
            await delete.ExecuteNonQueryAsync(ct);
        }

        foreach (var (chunk, embedding) in chunks)
        {
            await using var insert = new NpgsqlCommand(
                "INSERT INTO chunks (source, chunk_index, text, embedding) VALUES ($1, $2, $3, $4)",
                connection, transaction);
            insert.Parameters.AddWithValue(source);
            insert.Parameters.AddWithValue(chunk.Index);
            insert.Parameters.AddWithValue(chunk.Text);
            insert.Parameters.AddWithValue(new Vector(embedding));
            await insert.ExecuteNonQueryAsync(ct);
        }

        await transaction.CommitAsync(ct);
    }

    public async Task<IReadOnlyList<SearchResult>> SearchAsync(ReadOnlyMemory<float> question, int top, CancellationToken ct = default)
    {
        // <=> is cosine distance (smaller = closer), so 1 - distance gives similarity.
        await using var command = db.CreateCommand(
            """
            SELECT source, chunk_index, text, 1 - (embedding <=> $1) AS similarity
            FROM chunks
            ORDER BY embedding <=> $1
            LIMIT $2
            """);
        command.Parameters.AddWithValue(new Vector(question));
        command.Parameters.AddWithValue(top);

        var results = new List<SearchResult>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            results.Add(new SearchResult(reader.GetString(0), reader.GetInt32(1), reader.GetString(2), reader.GetDouble(3)));
        return results;
    }
}
