namespace VectorDbApi.VectorStore;

/// <summary>
/// A single entry stored in the vector database.
/// Contains the raw embedding vector alongside document metadata.
/// </summary>
public class VectorEntry
{
    public string Id { get; set; } = string.Empty;
    public float[] Embedding { get; set; } = Array.Empty<float>();
    public Dictionary<string, object> Payload { get; set; } = new();
    public DateTime InsertedAt { get; set; } = DateTime.UtcNow;
}
