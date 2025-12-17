using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MedConnect.API.Models;

public class OcrRefinement
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }
    
    [BsonElement("consultationId")]
    public long ConsultationId { get; set; }
    
    [BsonElement("originalImageUrl")]
    public string OriginalImageUrl { get; set; } = string.Empty;
    
    [BsonElement("modelUsed")]
    public string ModelUsed { get; set; } = string.Empty;
    
    [BsonElement("refinedData")]
    public BsonDocument RefinedData { get; set; } = new();
    
    [BsonElement("confidenceScore")]
    public double ConfidenceScore { get; set; }
    
    [BsonElement("tokenUsage")]
    public BsonDocument TokenUsage { get; set; } = new();
    
    [BsonElement("processingTimeMs")]
    public long ProcessingTimeMs { get; set; }
    
    [BsonElement("refinedBy")]
    public string? RefinedBy { get; set; }
    
    [BsonElement("refinementNotes")]
    public string? RefinementNotes { get; set; }
    
    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
