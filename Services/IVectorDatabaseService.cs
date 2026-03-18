using VectorDbApi.Models;

namespace VectorDbApi.Services;

public interface IVectorDatabaseService
{
    Task<Document> AddDocumentAsync(AddDocumentRequest request);
    Task<List<Document>> AddDocumentsBatchAsync(List<AddDocumentRequest> requests);
    Document? GetDocument(string id);
    List<Document> GetAllDocuments();
    bool DeleteDocument(string id);
    SearchResponse Search(SearchRequest request);
    SearchResponse FindSimilar(string documentId, int topK = 5);
    int TotalDocuments { get; }
}
