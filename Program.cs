using VectorDbApi.Models;
using VectorDbApi.Services;
using VectorDbApi.VectorStore;

var builder = WebApplication.CreateBuilder(args);

// ── Services ───────────────────────────────────────────────────────────────

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "Vector Database API",
        Version = "v1",
        Description = """
            A fully working demonstration of a vector database implemented in C#.

            ## What is a Vector Database?
            A vector database stores data as high-dimensional numeric vectors (embeddings).
            Instead of exact keyword matching, it finds semantically similar items by
            measuring the angle between vectors (cosine similarity).

            ## How this API works
            1. **Add documents** → text is converted to a 512-dimensional embedding vector
            2. **Search** → your query is embedded, then compared to all stored vectors
            3. **Results** are ranked by cosine similarity score (0 = unrelated, 1 = identical)

            ## Embedding approach
            Uses a local hash-based TF embedding (no external API keys required).
            For production use, swap `LocalEmbeddingService` with OpenAI or Azure OpenAI embeddings.
            """
    });
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        c.IncludeXmlComments(xmlPath);
});

// Register the vector store as a singleton (shared state across requests)
builder.Services.AddSingleton<InMemoryVectorStore>();
builder.Services.AddSingleton<IEmbeddingService, LocalEmbeddingService>();
builder.Services.AddSingleton<IVectorDatabaseService, VectorDatabaseService>();

var app = builder.Build();

// ── Middleware ─────────────────────────────────────────────────────────────

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Vector Database API v1");
    c.RoutePrefix = string.Empty; // Swagger UI at root
    c.DocumentTitle = "Vector Database API";
    c.DefaultModelsExpandDepth(2);
    c.DisplayRequestDuration();
});

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// ── Seed sample data ───────────────────────────────────────────────────────

await SeedSampleDataAsync(app.Services);

app.Run();

// ── Sample data seeding ────────────────────────────────────────────────────

static async Task SeedSampleDataAsync(IServiceProvider services)
{
    var db = services.GetRequiredService<IVectorDatabaseService>();
    var logger = services.GetRequiredService<ILogger<Program>>();

    var sampleDocuments = new List<AddDocumentRequest>
    {
        // Technology
        new()
        {
            Title = "Introduction to Machine Learning",
            Content = "Machine learning is a subset of artificial intelligence that enables systems to learn " +
                      "and improve from experience without being explicitly programmed. It focuses on developing " +
                      "computer programs that can access data and use it to learn for themselves.",
            Category = "Technology",
            Metadata = new() { ["author"] = "Alice Chen", ["year"] = "2024" }
        },
        new()
        {
            Title = "Deep Learning and Neural Networks",
            Content = "Deep learning uses artificial neural networks with multiple layers to model complex patterns " +
                      "in data. Convolutional networks excel at image recognition while transformers have " +
                      "revolutionised natural language processing tasks.",
            Category = "Technology",
            Metadata = new() { ["author"] = "Bob Smith", ["year"] = "2024" }
        },
        new()
        {
            Title = "Vector Databases Explained",
            Content = "A vector database stores data as high-dimensional numerical vectors called embeddings. " +
                      "These vectors capture semantic meaning, enabling similarity search. Unlike traditional " +
                      "databases that match exact values, vector databases find conceptually related data " +
                      "using distance metrics such as cosine similarity or Euclidean distance.",
            Category = "Technology",
            Metadata = new() { ["author"] = "Carol White", ["year"] = "2024" }
        },
        new()
        {
            Title = "Semantic Search vs Keyword Search",
            Content = "Traditional keyword search finds documents containing exact query words. Semantic search " +
                      "understands the meaning behind words, returning relevant results even when different " +
                      "vocabulary is used. Vector embeddings power semantic search by representing meaning numerically.",
            Category = "Technology",
            Metadata = new() { ["author"] = "David Lee", ["year"] = "2024" }
        },
        new()
        {
            Title = "Introduction to Large Language Models",
            Content = "Large language models (LLMs) like GPT-4 and Claude are trained on vast text corpora " +
                      "to understand and generate human language. They use transformer architectures with " +
                      "attention mechanisms to capture long-range dependencies in text.",
            Category = "Technology",
            Metadata = new() { ["author"] = "Eva Martinez", ["year"] = "2024" }
        },

        // Science
        new()
        {
            Title = "Quantum Computing Fundamentals",
            Content = "Quantum computers use quantum mechanical phenomena such as superposition and entanglement " +
                      "to perform calculations. Qubits can represent 0 and 1 simultaneously, allowing exponential " +
                      "speedups for specific problems like factoring large numbers.",
            Category = "Science",
            Metadata = new() { ["author"] = "Frank Zhang", ["year"] = "2023" }
        },
        new()
        {
            Title = "CRISPR Gene Editing Technology",
            Content = "CRISPR-Cas9 is a revolutionary gene editing tool that allows scientists to add, remove, " +
                      "or alter genetic material. It works like molecular scissors guided by RNA to cut DNA " +
                      "at specific locations, enabling precise genetic modifications.",
            Category = "Science",
            Metadata = new() { ["author"] = "Grace Kim", ["year"] = "2023" }
        },
        new()
        {
            Title = "Climate Change and Global Warming",
            Content = "Global warming results from increased greenhouse gas emissions, primarily carbon dioxide " +
                      "from burning fossil fuels. Rising temperatures cause sea level rise, extreme weather events, " +
                      "and disruption of ecosystems worldwide.",
            Category = "Science",
            Metadata = new() { ["author"] = "Henry Brown", ["year"] = "2024" }
        },

        // Health
        new()
        {
            Title = "The Importance of Sleep",
            Content = "Quality sleep is essential for physical and mental health. During sleep the brain " +
                      "consolidates memories, repairs tissues, and releases growth hormones. Adults need " +
                      "7-9 hours of sleep per night for optimal cognitive function and immune health.",
            Category = "Health",
            Metadata = new() { ["author"] = "Iris Johnson", ["year"] = "2024" }
        },
        new()
        {
            Title = "Nutrition and Healthy Eating",
            Content = "A balanced diet rich in fruits, vegetables, whole grains, and lean proteins provides " +
                      "essential nutrients. Limiting processed foods, sugar, and saturated fats reduces the " +
                      "risk of chronic diseases such as diabetes and cardiovascular disease.",
            Category = "Health",
            Metadata = new() { ["author"] = "Jack Williams", ["year"] = "2024" }
        },

        // Finance
        new()
        {
            Title = "Introduction to Cryptocurrency",
            Content = "Cryptocurrencies are digital currencies using blockchain technology and cryptography. " +
                      "Bitcoin was the first decentralised cryptocurrency. They operate without central bank " +
                      "control, using distributed ledgers to record transactions transparently.",
            Category = "Finance",
            Metadata = new() { ["author"] = "Karen Davis", ["year"] = "2024" }
        },
        new()
        {
            Title = "Stock Market Investing Basics",
            Content = "Investing in stocks means buying ownership shares in companies. Long-term investing " +
                      "in diversified index funds typically outperforms active trading. Key metrics include " +
                      "P/E ratio, earnings per share, and dividend yield.",
            Category = "Finance",
            Metadata = new() { ["author"] = "Liam Wilson", ["year"] = "2024" }
        }
    };

    await db.AddDocumentsBatchAsync(sampleDocuments);
    logger.LogInformation("Seeded {Count} sample documents into the vector database.", sampleDocuments.Count);
}
