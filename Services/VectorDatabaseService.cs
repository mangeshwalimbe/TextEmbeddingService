using System.Collections.Concurrent;
using System.Diagnostics;
using VectorDbApi.Models;
using VectorDbApi.VectorStore;

namespace VectorDbApi.Services;

/// <summary>
/// Orchestrates document storage, embedding generation, and vector search.
///
/// Data flow for adding a document:
///   Request → Generate embedding → Store Document metadata → Store VectorEntry → Return Document
///
/// Data flow for search:
///   Query text → Generate embedding → Cosine similarity against all vectors
///   → Filter + rank → Map back to Documents → Return SearchResponse
/// </summary>
public class VectorDatabaseService : IVectorDatabaseService
{
    private readonly InMemoryVectorStore _vectorStore;
    private readonly IEmbeddingService _embeddingService;

    // Separate dictionary keeps document metadata without duplicating the vector
    private readonly ConcurrentDictionary<string, Document> _documents = new();

    public int TotalDocuments => _documents.Count;

    public VectorDatabaseService(InMemoryVectorStore vectorStore, IEmbeddingService embeddingService)
    {
        _vectorStore = vectorStore;
        _embeddingService = embeddingService;
    }

    // ── Write operations ───────────────────────────────────────────────────

    public Task<Document> AddDocumentAsync(AddDocumentRequest request)
    {
        var id = Guid.NewGuid().ToString("N")[..12];

        // 1. Generate embedding from title + content (concatenated for richer signal)
        string textToEmbed = $"{request.Title}. {request.Content}";
        float[] embedding = _embeddingService.GenerateEmbedding(textToEmbed);

        // 2. Store the vector entry
        _vectorStore.Upsert(new VectorEntry
        {
            Id = id,
            Embedding = embedding,
            Payload = new Dictionary<string, object>
            {
                ["category"] = request.Category,
                ["title"] = request.Title
            }
        });

        // 3. Store the document metadata
        var document = new Document
        {
            Id = id,
            Title = request.Title,
            Content = request.Content,
            Category = request.Category,
            Metadata = request.Metadata,
            CreatedAt = DateTime.UtcNow,
            VectorDimensions = _embeddingService.Dimensions
        };
        _documents[id] = document;

        return Task.FromResult(document);
    }

    public async Task<List<Document>> AddDocumentsBatchAsync(List<AddDocumentRequest> requests)
    {
        var results = new List<Document>();
        foreach (var req in requests)
            results.Add(await AddDocumentAsync(req));
        return results;
    }

    // ── Read operations ────────────────────────────────────────────────────

    public Document? GetDocument(string id) =>
        _documents.TryGetValue(id, out var doc) ? doc : null;

    public List<Document> GetAllDocuments() =>
        _documents.Values.OrderByDescending(d => d.CreatedAt).ToList();

    public bool DeleteDocument(string id)
    {
        _vectorStore.Delete(id);
        return _documents.TryRemove(id, out _);
    }

    // ── Search ─────────────────────────────────────────────────────────────

    public SearchResponse Search(SearchRequest request)
    {
        var sw = Stopwatch.StartNew();

        float[] queryEmbedding = _embeddingService.GenerateEmbedding(request.Query);

        // Optional category filter applied at the vector store level
        Func<Dictionary<string, object>, bool>? filter = null;
        if (!string.IsNullOrWhiteSpace(request.CategoryFilter))
        {
            filter = payload =>
                payload.TryGetValue("category", out var cat) &&
                string.Equals(cat?.ToString(), request.CategoryFilter, StringComparison.OrdinalIgnoreCase);
        }

        var hits = _vectorStore.Search(
            queryEmbedding,
            topK: Math.Clamp(request.TopK, 1, 50),
            minScore: request.MinScore,
            filter: filter);

        sw.Stop();

        var results = hits
            .Select((hit, idx) => new SearchResult
            {
                Document = _documents.TryGetValue(hit.Entry.Id, out var doc)
                    ? doc
                    : new Document { Id = hit.Entry.Id, Title = "[deleted]" },
                SimilarityScore = hit.Score,
                Rank = idx + 1
            })
            .ToList();

        return new SearchResponse
        {
            Query = request.Query,
            TotalResults = results.Count,
            SearchTimeMs = sw.ElapsedMilliseconds,
            Results = results,
            QueryEmbeddingInfo = BuildEmbeddingInfo(queryEmbedding)
        };
    }

    public SearchResponse FindSimilar(string documentId, int topK = 5)
    {
        var entry = _vectorStore.Get(documentId);
        if (entry is null)
            throw new KeyNotFoundException($"Document '{documentId}' not found.");

        var doc = _documents[documentId];
        var sw = Stopwatch.StartNew();

        // Exclude the source document from results
        var hits = _vectorStore.Search(entry.Embedding, topK + 1)
            .Where(h => h.Entry.Id != documentId)
            .Take(topK)
            .ToList();

        sw.Stop();

        var results = hits
            .Select((hit, idx) => new SearchResult
            {
                Document = _documents.TryGetValue(hit.Entry.Id, out var d)
                    ? d
                    : new Document { Id = hit.Entry.Id, Title = "[deleted]" },
                SimilarityScore = hit.Score,
                Rank = idx + 1
            })
            .ToList();

        return new SearchResponse
        {
            Query = $"[Similar to: {doc.Title}]",
            TotalResults = results.Count,
            SearchTimeMs = sw.ElapsedMilliseconds,
            Results = results,
            QueryEmbeddingInfo = BuildEmbeddingInfo(entry.Embedding)
        };
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private static EmbeddingInfo BuildEmbeddingInfo(float[] vector)
    {
        float magnitude = MathF.Sqrt(vector.Sum(v => v * v));
        return new EmbeddingInfo
        {
            Dimensions = vector.Length,
            // Return only the first 20 dimensions in the response to keep payload small
            Vector = vector.Take(20).ToArray(),
            Magnitude = magnitude
        };
    }
}
