using Microsoft.EntityFrameworkCore;
using MedConnect.API.Data;
using MedConnect.API.Models;
using MongoDB.Driver;
using MongoDB.Bson;
using MedConnect.API.Services.Storage;

namespace MedConnect.API.Services;

public class LabResultService : ILabResultService
{
    private readonly MedConnectDbContext _context;
    private readonly IMongoDatabase _mongoDatabase;
    private readonly IFileStorage _storageService;
    private readonly ILogger<LabResultService> _logger;
    
    public LabResultService(
        MedConnectDbContext context,
        IMongoDatabase mongoDatabase,
        IFileStorage storageService,
        ILogger<LabResultService> logger)
    {
        _context = context;
        _mongoDatabase = mongoDatabase;
        _storageService = storageService;
        _logger = logger;
    }
    
    public async Task<CreateLabResultResponse> CreateLabResultAsync(CreateLabResultRequest request)
    {
        _logger.LogInformation("Creating lab result for Patient {PatientId}", request.PatientId);
        
        // 1. Upload image to cloud storage
        var imageUrl = await _storageService.UploadAsync(
            request.ImageBytes, 
            request.ContentType, 
            "lab_results");
        
        // 2. Determine result type from extracted data
        var resultType = DetermineResultType(request.ExtractedData);
        
        // 3. Create MongoDB document first
        var mongoDoc = new LabResultMongoDocument
        {
            Id = ObjectId.GenerateNewId().ToString(),
            PatientId = request.PatientId,
            LabId = request.LabId,
            ImageUrl = imageUrl,
            ExtractedData = request.ExtractedData,
            CreatedAt = DateTime.UtcNow
        };
        
        var labResultsCollection = _mongoDatabase.GetCollection<LabResultMongoDocument>("lab_results");
        await labResultsCollection.InsertOneAsync(mongoDoc);
        
        // 4. Create lab result in PostgreSQL
        var labResult = new LabResult
        {
            PatientId = request.PatientId,
            LabId = request.LabId,
            ResultType = resultType,
            OriginalImageUrl = imageUrl,
            MongoDocumentId = mongoDoc.Id,
            OcrConfidence = CalculateConfidence(request.ExtractedData),
            TestDate = ParseTestDate(request.ExtractedData.TestDate),
            CreatedAt = DateTime.UtcNow
        };
        
        _context.LabResults.Add(labResult);
        await _context.SaveChangesAsync();
        
        // 5. Update MongoDB with PostgreSQL ID
        mongoDoc.LabResultId = labResult.Id;
        var filter = Builders<LabResultMongoDocument>.Filter.Eq(d => d.Id, mongoDoc.Id);
        var update = Builders<LabResultMongoDocument>.Update.Set(d => d.LabResultId, labResult.Id);
        await labResultsCollection.UpdateOneAsync(filter, update);
        
        _logger.LogInformation("Lab result {Id} created successfully", labResult.Id);
        
        return new CreateLabResultResponse
        {
            LabResultId = labResult.Id,
            MongoDocumentId = mongoDoc.Id,
            ImageUrl = imageUrl,
            TestCount = request.ExtractedData.Parameters.Count,
            OcrConfidence = labResult.OcrConfidence
        };
    }
    
    public async Task<LabResultDetailDto?> GetLabResultAsync(long id)
    {
        var labResult = await _context.LabResults
            .Include(lr => lr.Patient)
            .Include(lr => lr.Lab)
            .FirstOrDefaultAsync(lr => lr.Id == id);
        
        if (labResult == null)
            return null;
        
        var labResultsCollection = _mongoDatabase.GetCollection<LabResultMongoDocument>("lab_results");
        var mongoDoc = await labResultsCollection
            .Find(d => d.Id == labResult.MongoDocumentId)
            .FirstOrDefaultAsync();
        
        // Generate signed URL for the image (valid for 60 minutes)
        var imageUrl = labResult.OriginalImageUrl;
        if (!string.IsNullOrEmpty(imageUrl))
        {
            try
            {
                imageUrl = _storageService.GetPublicOrProxyUrl(imageUrl, 60);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to generate signed URL for lab result image, using original URL");
            }
        }
        
        return new LabResultDetailDto
        {
            Id = labResult.Id,
            PatientId = labResult.PatientId,
            PatientName = labResult.Patient.FullName,
            LabId = labResult.LabId,
            LabName = labResult.Lab?.Name,
            ImageUrl = imageUrl,
            ResultType = labResult.ResultType,
            OcrConfidence = labResult.OcrConfidence,
            TestDate = labResult.TestDate,
            CreatedAt = labResult.CreatedAt,
            ExtractedData = mongoDoc?.ExtractedData
        };
    }
    
    public async Task<List<LabResultSummaryDto>> GetPatientLabResultsAsync(long patientId)
    {
        var labResults = await _context.LabResults
            .Include(lr => lr.Lab)
            .Where(lr => lr.PatientId == patientId)
            .OrderByDescending(lr => lr.TestDate)
            .Take(50)
            .ToListAsync();
        
        var labResultsCollection = _mongoDatabase.GetCollection<LabResultMongoDocument>("lab_results");
        var summaries = new List<LabResultSummaryDto>();
        
        foreach (var labResult in labResults)
        {
            var mongoDoc = await labResultsCollection
                .Find(d => d.Id == labResult.MongoDocumentId)
                .FirstOrDefaultAsync();
            
            var abnormalCount = mongoDoc?.ExtractedData.Parameters
                .Count(p => !string.IsNullOrEmpty(p.Flag) && 
                           !p.Flag.Equals("Normal", StringComparison.OrdinalIgnoreCase)) ?? 0;
            
            summaries.Add(new LabResultSummaryDto
            {
                Id = labResult.Id,
                LabName = labResult.Lab?.Name ?? mongoDoc?.ExtractedData.LabName,
                ResultType = labResult.ResultType,
                TestDate = labResult.TestDate,
                ParameterCount = mongoDoc?.ExtractedData.Parameters.Count ?? 0,
                AbnormalCount = abnormalCount
            });
        }
        
        return summaries;
    }
    
    private static string DetermineResultType(LabResultExtractedData data)
    {
        if (data.Parameters.Any(p => 
            p.TestName?.Contains("CBC", StringComparison.OrdinalIgnoreCase) == true ||
            p.TestName?.Contains("Hemoglobin", StringComparison.OrdinalIgnoreCase) == true))
        {
            return "Complete Blood Count";
        }
        
        if (data.Parameters.Any(p => 
            p.TestName?.Contains("Glucose", StringComparison.OrdinalIgnoreCase) == true ||
            p.TestName?.Contains("HbA1c", StringComparison.OrdinalIgnoreCase) == true))
        {
            return "Diabetes Panel";
        }
        
        if (data.Parameters.Any(p => 
            p.TestName?.Contains("Cholesterol", StringComparison.OrdinalIgnoreCase) == true ||
            p.TestName?.Contains("Lipid", StringComparison.OrdinalIgnoreCase) == true))
        {
            return "Lipid Profile";
        }
        
        if (data.Parameters.Any(p => 
            p.TestName?.Contains("Creatinine", StringComparison.OrdinalIgnoreCase) == true ||
            p.TestName?.Contains("Urea", StringComparison.OrdinalIgnoreCase) == true))
        {
            return "Kidney Function";
        }
        
        if (data.Parameters.Any(p => 
            p.TestName?.Contains("Liver", StringComparison.OrdinalIgnoreCase) == true ||
            p.TestName?.Contains("ALT", StringComparison.OrdinalIgnoreCase) == true ||
            p.TestName?.Contains("AST", StringComparison.OrdinalIgnoreCase) == true))
        {
            return "Liver Function";
        }
        
        return "General Lab Test";
    }
    
    private static double? CalculateConfidence(LabResultExtractedData data)
    {
        if (data.Parameters.Count == 0)
            return 0.0;
        
        var filledFields = data.Parameters.Count(p => 
            !string.IsNullOrWhiteSpace(p.TestName) && 
            !string.IsNullOrWhiteSpace(p.Value));
        
        return (double)filledFields / data.Parameters.Count;
    }
    
    private static DateTime ParseTestDate(string? dateStr)
    {
        if (string.IsNullOrWhiteSpace(dateStr))
            return DateTime.UtcNow;
        
        if (DateTime.TryParse(dateStr, out var date))
            return DateTime.SpecifyKind(date, DateTimeKind.Utc);
        
        return DateTime.UtcNow;
    }
}

// MongoDB document model
public class LabResultMongoDocument
{
    public string Id { get; set; } = string.Empty;
    public long LabResultId { get; set; }
    public long PatientId { get; set; }
    public long? LabId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public LabResultExtractedData ExtractedData { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}
