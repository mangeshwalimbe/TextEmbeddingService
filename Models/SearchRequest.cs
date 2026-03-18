using System.ComponentModel.DataAnnotations;

namespace VectorDbApi.Models;

public class SearchRequest
{
    [Required]
    [MinLength(1)]
    public string Query { get; set; } = string.Empty;

    /// <summary>Maximum number of results to return (1-50).</summary>
    public int TopK { get; set; } = 5;

    /// <summary>Minimum cosine similarity score threshold (0.0 - 1.0).</summary>
    public float MinScore { get; set; } = 0.0f;

    /// <summary>Optional category filter.</summary>
    public string? CategoryFilter { get; set; }
}
