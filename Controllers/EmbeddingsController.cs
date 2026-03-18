using Microsoft.AspNetCore.Mvc;
using VectorDbApi.Models;
using VectorDbApi.Services;
using VectorDbApi.VectorStore;

namespace VectorDbApi.Controllers;

/// <summary>
/// Inspect and compare raw embedding vectors.
/// Useful for understanding how the embedding model converts text to numbers.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class EmbeddingsController : ControllerBase
{
    private readonly IEmbeddingService _embeddingService;
    private readonly InMemoryVectorStore _vectorStore;

    public EmbeddingsController(IEmbeddingService embeddingService, InMemoryVectorStore vectorStore)
    {
        _embeddingService = embeddingService;
        _vectorStore = vectorStore;
    }

    // POST /api/embeddings/generate
    /// <summary>
    /// Generates and returns the embedding vector for any text.
    /// Lets you inspect how text is converted into a numeric representation.
    /// </summary>
    [HttpPost("generate")]
    [ProducesResponseType<EmbeddingResponse>(StatusCodes.Status200OK)]
    public IActionResult Generate([FromBody] EmbeddingRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
            return BadRequest(new { error = "Text must not be empty." });

        float[] vector = _embeddingService.GenerateEmbedding(request.Text);
        float magnitude = MathF.Sqrt(vector.Sum(v => v * v));

        return Ok(new EmbeddingResponse
        {
            Text = request.Text,
            Vector = vector,
            Dimensions = vector.Length,
            Magnitude = magnitude,
            TopTokenWeights = _embeddingService.GetTopTokenWeights(request.Text)
        });
    }

    // POST /api/embeddings/compare
    /// <summary>
    /// Computes cosine similarity between two texts.
    /// A score of 1.0 means identical direction; 0.0 means unrelated.
    /// </summary>
    [HttpPost("compare")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Compare([FromBody] CompareTextsRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.TextA) || string.IsNullOrWhiteSpace(request.TextB))
            return BadRequest(new { error = "Both TextA and TextB must be provided." });

        float[] vecA = _embeddingService.GenerateEmbedding(request.TextA);
        float[] vecB = _embeddingService.GenerateEmbedding(request.TextB);

        float similarity = CosineSimilarity(vecA, vecB);

        return Ok(new
        {
            textA = request.TextA,
            textB = request.TextB,
            cosineSimilarity = Math.Round(similarity, 6),
            interpretation = InterpretScore(similarity),
            vectorDimensions = _embeddingService.Dimensions,
            topTokensA = _embeddingService.GetTopTokenWeights(request.TextA),
            topTokensB = _embeddingService.GetTopTokenWeights(request.TextB)
        });
    }

    // GET /api/embeddings/vector/{documentId}
    /// <summary>Returns the raw stored embedding vector for a document.</summary>
    [HttpGet("vector/{documentId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetDocumentVector(string documentId)
    {
        var entry = _vectorStore.Get(documentId);
        if (entry is null)
            return NotFound(new { error = $"Document '{documentId}' not found." });

        float magnitude = MathF.Sqrt(entry.Embedding.Sum(v => v * v));
        int nonZero = entry.Embedding.Count(v => v != 0f);

        return Ok(new
        {
            documentId,
            dimensions = entry.Embedding.Length,
            magnitude = Math.Round(magnitude, 6),
            sparsity = $"{(1.0 - (double)nonZero / entry.Embedding.Length):P1}",
            nonZeroDimensions = nonZero,
            // Show first 50 values for inspection
            vectorPreview = entry.Embedding.Take(50).Select(v => Math.Round(v, 6)),
            fullVector = entry.Embedding
        });
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private static float CosineSimilarity(float[] a, float[] b)
    {
        if (a.Length != b.Length) return 0f;
        float dot = 0f, magA = 0f, magB = 0f;
        for (int i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            magA += a[i] * a[i];
            magB += b[i] * b[i];
        }
        float denom = MathF.Sqrt(magA) * MathF.Sqrt(magB);
        return denom == 0f ? 0f : dot / denom;
    }

    private static string InterpretScore(float score) => score switch
    {
        >= 0.9f => "Very High Similarity - nearly identical meaning",
        >= 0.7f => "High Similarity - strongly related topics",
        >= 0.5f => "Moderate Similarity - somewhat related",
        >= 0.3f => "Low Similarity - loosely related",
        _ => "Very Low Similarity - likely unrelated"
    };
}

public class CompareTextsRequest
{
    public string TextA { get; set; } = string.Empty;
    public string TextB { get; set; } = string.Empty;
}
