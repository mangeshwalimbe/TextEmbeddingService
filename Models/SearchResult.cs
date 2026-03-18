namespace VectorDbApi.Models;

public class SearchResult
{
    public Document Document { get; set; } = null!;

    /// <summary>Cosine similarity score between query vector and document vector (0.0 - 1.0).</summary>
    public float SimilarityScore { get; set; }

    /// <summary>Rank position in the result list (1-based).</summary>
    public int Rank { get; set; }
}

public class SearchResponse
{
    public string Query { get; set; } = string.Empty;
    public int TotalResults { get; set; }
    public long SearchTimeMs { get; set; }
    public List<SearchResult> Results { get; set; } = new();
    public EmbeddingInfo QueryEmbeddingInfo { get; set; } = null!;
}

public class EmbeddingInfo
{
    public int Dimensions { get; set; }
    public float[] Vector { get; set; } = Array.Empty<float>();
    public float Magnitude { get; set; }
}
