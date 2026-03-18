namespace VectorDbApi.Services;

public interface IEmbeddingService
{
    /// <summary>Generates a fixed-size embedding vector for the given text.</summary>
    float[] GenerateEmbedding(string text);

    /// <summary>Returns the dimensionality of embeddings produced by this service.</summary>
    int Dimensions { get; }

    /// <summary>Returns the top weighted tokens for a text (useful for explainability).</summary>
    Dictionary<string, float> GetTopTokenWeights(string text, int topN = 10);
}
