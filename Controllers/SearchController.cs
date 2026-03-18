using Microsoft.AspNetCore.Mvc;
using VectorDbApi.Models;
using VectorDbApi.Services;

namespace VectorDbApi.Controllers;

/// <summary>Semantic vector search operations.</summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class SearchController : ControllerBase
{
    private readonly IVectorDatabaseService _db;
    private readonly ILogger<SearchController> _logger;

    public SearchController(IVectorDatabaseService db, ILogger<SearchController> logger)
    {
        _db = db;
        _logger = logger;
    }

    // POST /api/search
    /// <summary>
    /// Performs semantic similarity search across all stored documents.
    ///
    /// The query is embedded into a vector, then compared against all stored
    /// document vectors using cosine similarity. Results are ranked by score
    /// (higher = more similar).
    /// </summary>
    [HttpPost]
    [ProducesResponseType<SearchResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult Search([FromBody] SearchRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        request.TopK = Math.Clamp(request.TopK, 1, 50);
        request.MinScore = Math.Clamp(request.MinScore, 0f, 1f);

        var response = _db.Search(request);
        _logger.LogInformation(
            "Search '{Query}' → {Count} results in {Ms}ms",
            request.Query, response.TotalResults, response.SearchTimeMs);

        return Ok(response);
    }

    // GET /api/search/similar/{id}
    /// <summary>
    /// Finds documents similar to the given document (content-based recommendation).
    /// Uses the stored embedding of the source document as the query vector.
    /// </summary>
    [HttpGet("similar/{id}")]
    [ProducesResponseType<SearchResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult FindSimilar(string id, [FromQuery] int topK = 5)
    {
        try
        {
            topK = Math.Clamp(topK, 1, 20);
            var response = _db.FindSimilar(id, topK);
            return Ok(response);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    // POST /api/search/quick
    /// <summary>Quick single-field search using a plain query string.</summary>
    [HttpPost("quick")]
    [ProducesResponseType<SearchResponse>(StatusCodes.Status200OK)]
    public IActionResult QuickSearch([FromBody] QuickSearchRequest request)
    {
        var searchRequest = new SearchRequest
        {
            Query = request.Query,
            TopK = request.TopK,
            MinScore = 0.0f
        };
        return Search(searchRequest);
    }
}

public class QuickSearchRequest
{
    public string Query { get; set; } = string.Empty;
    public int TopK { get; set; } = 5;
}
