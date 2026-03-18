using System.ComponentModel.DataAnnotations;

namespace VectorDbApi.Models;

public class AddDocumentRequest
{
    [Required]
    [MinLength(1)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MinLength(1)]
    public string Content { get; set; } = string.Empty;

    public string Category { get; set; } = "General";

    public Dictionary<string, string> Metadata { get; set; } = new();
}
