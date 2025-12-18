using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MedConnect.API.Models;

public class RegionExtraction
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }
    
    [BsonElement("consultationId")]
    public long ConsultationId { get; set; }
    
    [BsonElement("originalImageUrl")]
    public string OriginalImageUrl { get; set; } = string.Empty;
    
    [BsonElement("region")]
    public BsonDocument Region { get; set; } = new();
    
    [BsonElement("extractedData")]
    public BsonDocument ExtractedData { get; set; } = new();
    
    [BsonElement("modelUsed")]
    public string ModelUsed { get; set; } = string.Empty;
    
    [BsonElement("confidenceScore")]
    public double ConfidenceScore { get; set; }
    
    [BsonElement("tokenUsage")]
    public BsonDocument TokenUsage { get; set; } = new();
    
    [BsonElement("processingTimeMs")]
    public long ProcessingTimeMs { get; set; }
    
    [BsonElement("extractedBy")]
    public string? ExtractedBy { get; set; }
    
    [BsonElement("notes")]
    public string? Notes { get; set; }
    
    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
