using System.Collections.Concurrent;

namespace VectorDbApi.VectorStore;

/// <summary>
/// Thread-safe in-memory vector store.
///
/// Core operations:
///   - Upsert: store a vector with its associated payload
///   - Search: find the top-K nearest neighbours using cosine similarity
///   - Delete / Get: standard CRUD operations
///
/// Cosine similarity is chosen over Euclidean distance because it measures
/// the angle between vectors (direction) rather than magnitude, which is
/// ideal for text embeddings where the length of the vector is normalised.
/// </summary>
public class InMemoryVectorStore
{
    private readonly ConcurrentDictionary<string, VectorEntry> _store = new();

    // ── Write ──────────────────────────────────────────────────────────────

    public void Upsert(VectorEntry entry)
    {
        if (entry.Embedding.Length == 0)
            throw new ArgumentException("Embedding vector must not be empty.", nameof(entry));

        _store[entry.Id] = entry;
    }

    public bool Delete(string id) => _store.TryRemove(id, out _);

    // ── Read ───────────────────────────────────────────────────────────────

    public VectorEntry? Get(string id) =>
        _store.TryGetValue(id, out var entry) ? entry : null;

    public IReadOnlyList<VectorEntry> GetAll() =>
        _store.Values.OrderBy(e => e.InsertedAt).ToList();

    public int Count => _store.Count;

    // ── Similarity search ──────────────────────────────────────────────────

    /// <summary>
    /// Returns the <paramref name="topK"/> entries whose embedding vectors are
    /// most similar to <paramref name="queryVector"/>, sorted by descending
    /// cosine similarity score.
    /// </summary>
    /// <param name="queryVector">The query embedding (must be the same dimension as stored vectors).</param>
    /// <param name="topK">Number of results to return.</param>
    /// <param name="minScore">Minimum cosine similarity threshold (0–1). Results below are excluded.</param>
    /// <param name="filter">Optional predicate applied to each entry's Payload before scoring.</param>
    public List<(VectorEntry Entry, float Score)> Search(
        float[] queryVector,
        int topK = 5,
        float minScore = 0f,
        Func<Dictionary<string, object>, bool>? filter = null)
    {
        topK = Math.Clamp(topK, 1, 50);

        var queryMagnitude = Magnitude(queryVector);
        if (queryMagnitude == 0)
            return new List<(VectorEntry, float)>();

        var results = _store.Values
            .Where(e => filter == null || filter(e.Payload))
            .Select(entry =>
            {
                float score = CosineSimilarity(queryVector, entry.Embedding, queryMagnitude);
                return (Entry: entry, Score: score);
            })
            .Where(r => r.Score >= minScore)
            .OrderByDescending(r => r.Score)
            .Take(topK)
            .ToList();

        return results;
    }

    // ── Vector math ────────────────────────────────────────────────────────

    /// <summary>
    /// Cosine similarity = (A · B) / (|A| × |B|)
    /// Returns a value in [-1, 1] where 1 = identical direction.
    /// For normalised embeddings |A| = 1, so this reduces to the dot product.
    /// </summary>
    private static float CosineSimilarity(float[] a, float[] b, float magnitudeA)
    {
        if (a.Length != b.Length)
            return 0f;

        float dot = 0f;
        for (int i = 0; i < a.Length; i++)
            dot += a[i] * b[i];

        float magnitudeB = Magnitude(b);
        if (magnitudeB == 0) return 0f;

        return dot / (magnitudeA * magnitudeB);
    }

    private static float Magnitude(float[] v)
    {
        float sum = 0f;
        foreach (float x in v) sum += x * x;
        return MathF.Sqrt(sum);
    }
}
