using Microsoft.AspNetCore.Mvc;
using VectorDbApi.Models;
using VectorDbApi.Services;

namespace VectorDbApi.Controllers;

/// <summary>Manage documents stored in the vector database.</summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class DocumentsController : ControllerBase
{
    private readonly IVectorDatabaseService _db;
    private readonly ILogger<DocumentsController> _logger;

    public DocumentsController(IVectorDatabaseService db, ILogger<DocumentsController> logger)
    {
        _db = db;
        _logger = logger;
    }

    // GET /api/documents
    /// <summary>Returns all documents stored in the vector database.</summary>
    [HttpGet]
    [ProducesResponseType<IEnumerable<Document>>(StatusCodes.Status200OK)]
    public IActionResult GetAll()
    {
        var docs = _db.GetAllDocuments();
        return Ok(new
        {
            total = docs.Count,
            documents = docs
        });
    }

    // GET /api/documents/{id}
    /// <summary>Returns a single document by its ID.</summary>
    [HttpGet("{id}")]
    [ProducesResponseType<Document>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetById(string id)
    {
        var doc = _db.GetDocument(id);
        return doc is null ? NotFound(new { error = $"Document '{id}' not found." }) : Ok(doc);
    }

    // POST /api/documents
    /// <summary>
    /// Adds a document to the vector database.
    /// The text is automatically embedded and stored as a high-dimensional vector.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<Document>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Add([FromBody] AddDocumentRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var doc = await _db.AddDocumentAsync(request);
        _logger.LogInformation("Added document {Id}: {Title}", doc.Id, doc.Title);

        return CreatedAtAction(nameof(GetById), new { id = doc.Id }, doc);
    }

    // POST /api/documents/batch
    /// <summary>Adds multiple documents in a single request.</summary>
    [HttpPost("batch")]
    [ProducesResponseType<IEnumerable<Document>>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddBatch([FromBody] List<AddDocumentRequest> requests)
    {
        if (requests is null || requests.Count == 0)
            return BadRequest(new { error = "Request body must contain at least one document." });

        if (requests.Count > 100)
            return BadRequest(new { error = "Batch size cannot exceed 100 documents." });

        var docs = await _db.AddDocumentsBatchAsync(requests);
        _logger.LogInformation("Batch added {Count} documents", docs.Count);

        return StatusCode(StatusCodes.Status201Created, new
        {
            addedCount = docs.Count,
            documents = docs
        });
    }

    // DELETE /api/documents/{id}
    /// <summary>Removes a document and its vector from the database.</summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Delete(string id)
    {
        bool removed = _db.DeleteDocument(id);
        if (!removed)
            return NotFound(new { error = $"Document '{id}' not found." });

        _logger.LogInformation("Deleted document {Id}", id);
        return Ok(new { message = $"Document '{id}' deleted successfully." });
    }

    // GET /api/documents/stats
    /// <summary>Returns aggregate statistics about the vector store.</summary>
    [HttpGet("stats")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetStats()
    {
        var docs = _db.GetAllDocuments();
        var categories = docs.GroupBy(d => d.Category)
                             .Select(g => new { category = g.Key, count = g.Count() });

        return Ok(new
        {
            totalDocuments = _db.TotalDocuments,
            vectorDimensions = docs.FirstOrDefault()?.VectorDimensions ?? 0,
            categories,
            newestDocument = docs.OrderByDescending(d => d.CreatedAt).FirstOrDefault()?.CreatedAt
        });
    }
}
