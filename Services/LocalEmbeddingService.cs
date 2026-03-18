using Lucene.Net.Analysis.Core;

namespace VectorDbApi.Services;

/// <summary>
/// A fully local embedding service.
///
/// How it works:
///   1. Tokenise text into lowercase words (stop-words removed).
///   2. Map each token to a bucket in a fixed-size vector using a stable hash.
///      Multiple tokens can collide into the same bucket (hash trick / feature hashing).
///   3. Weight each token by its sub-linear TF: log(1 + count).
///   4. L2-normalise the vector so cosine similarity equals the dot product.
///
/// This approach mirrors the "hashing trick" used in large-scale ML (scikit-learn's
/// HashingVectorizer) and is deterministic, making it easy to reproduce.
///
/// Limitation: semantically related words that don't share tokens won't be close in
/// this space (no semantic understanding like a transformer model). For a production
/// system you would swap this out for an OpenAI / Azure OpenAI embedding call or a
/// local ONNX sentence-transformer model.
/// </summary>
public class LocalEmbeddingService : IEmbeddingService
{
    public int Dimensions => 512;

    private static readonly HashSet<string> StopWords =
        new(StopAnalyzer.ENGLISH_STOP_WORDS_SET, StringComparer.OrdinalIgnoreCase);

    public float[] GenerateEmbedding(string text)
    {
        var tokenFreq = Tokenize(text);
        var vector = new float[Dimensions];

        foreach (var (token, count) in tokenFreq)
        {
            // Sub-linear TF weighting
            float weight = MathF.Log(1f + count);

            // Primary bucket
            int bucket = StableBucket(token, Dimensions);
            vector[bucket] += weight;

            // Bigram-style: also hash pairs of adjacent characters to capture morphology
            if (token.Length >= 4)
            {
                for (int i = 0; i <= token.Length - 3; i++)
                {
                    string trigram = token[i..(i + 3)];
                    int trigramBucket = StableBucket(trigram, Dimensions);
                    vector[trigramBucket] += weight * 0.5f;
                }
            }
        }

        NormalizeL2(vector);
        return vector;
    }

    public Dictionary<string, float> GetTopTokenWeights(string text, int topN = 10)
    {
        var tokenFreq = Tokenize(text);
        return tokenFreq
            .Select(kv => new { Token = kv.Key, Weight = MathF.Log(1f + kv.Value) })
            .OrderByDescending(x => x.Weight)
            .Take(topN)
            .ToDictionary(x => x.Token, x => x.Weight);
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private static Dictionary<string, int> Tokenize(string text)
    {
        var freq = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        var tokens = text
            .ToLowerInvariant()
            .Split(new[] { ' ', '\t', '\n', '\r', ',', '.', '!', '?', ';', ':', '"', '\'',
                           '(', ')', '[', ']', '{', '}', '-', '_', '/', '\\' },
                   StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length > 2 && !StopWords.Contains(t));

        foreach (var token in tokens)
            freq[token] = freq.GetValueOrDefault(token) + 1;

        return freq;
    }

    /// <summary>
    /// Maps a string to a bucket index using a non-negative stable hash.
    /// Uses FNV-1a for good distribution across the vector space.
    /// </summary>
    private static int StableBucket(string token, int size)
    {
        unchecked
        {
            uint hash = 2166136261u;
            foreach (char c in token)
            {
                hash ^= (byte)c;
                hash *= 16777619u;
            }
            return (int)(hash % (uint)size);
        }
    }

    private static void NormalizeL2(float[] vector)
    {
        float magnitude = 0f;
        foreach (float v in vector) magnitude += v * v;
        magnitude = MathF.Sqrt(magnitude);

        if (magnitude > 0f)
            for (int i = 0; i < vector.Length; i++)
                vector[i] /= magnitude;
    }
}
