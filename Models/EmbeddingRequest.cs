using System.ComponentModel.DataAnnotations;

namespace VectorDbApi.Models;

public class EmbeddingRequest
{
    [Required]
    [MinLength(1)]
    public string Text { get; set; } = string.Empty;
}

public class EmbeddingResponse
{
    public string Text { get; set; } = string.Empty;
    public float[] Vector { get; set; } = Array.Empty<float>();
    public int Dimensions { get; set; }
    public float Magnitude { get; set; }
    public Dictionary<string, float> TopTokenWeights { get; set; } = new();
}
