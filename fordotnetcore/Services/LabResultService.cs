using Microsoft.EntityFrameworkCore;
using MedConnect.Api;
using MedConnect.Api.Data;
using MedConnect.Api.Models;

namespace MedConnect.Api.Services;

public class LabResultService : ILabResultService
{
    private readonly MedConnectDbContext _context;
    private readonly IMongoDocumentService _mongoService;
    private readonly ICloudStorageService _storageService;
    private readonly ILogger<LabResultService> _logger;
    
    public LabResultService(
        MedConnectDbContext context,
        IMongoDocumentService mongoService,
        ICloudStorageService storageService,
        ILogger<LabResultService> logger)
    {
        _context = context;
        _mongoService = mongoService;
        _storageService = storageService;
        _logger = logger;
    }
    
    public async Task<CreateLabResultResponse> CreateLabResultAsync(CreateLabResultRequest request)
    {
        _logger.LogInformation("Creating lab result for Patient {PatientId}", request.PatientId);
        
        // 1. Upload image to cloud storage
        var imageUrl = await _storageService.UploadImageAsync(
            request.ImageBytes, 
            request.ContentType, 
            "lab_results");
        
        // 2. Determine result type from extracted data
        var resultType = DetermineResultType(request.ExtractedData);
        
        // 3. Create lab result in PostgreSQL
        var labResult = new LabResult
        {
            PatientId = request.PatientId,
            LabId = request.LabId,
            ResultType = resultType,
            OriginalImageUrl = imageUrl,
            MongoDocumentId = "", // Will be set after MongoDB insert
            OcrConfidence = CalculateConfidence(request.ExtractedData),
            TestDate = ParseTestDate(request.ExtractedData.TestDate),
            CreatedAt = DateTime.UtcNow
        };
        
        _context.LabResults.Add(labResult);
        await _context.SaveChangesAsync();
        
        // 4. Save detailed data to MongoDB
        var mongoDoc = new LabResultDocument
        {
            LabResultId = labResult.Id,
            PatientId = request.PatientId,
            LabId = request.LabId,
            ImageUrl = imageUrl,
            ExtractedData = request.ExtractedData
        };
        
        var mongoId = await _mongoService.SaveLabResultDocumentAsync(mongoDoc);
        
        // 5. Update lab result with MongoDB ID
        labResult.MongoDocumentId = mongoId;
        await _context.SaveChangesAsync();
        
        _logger.LogInformation("Lab result {Id} created successfully", labResult.Id);
        
        return new CreateLabResultResponse
        {
            LabResultId = labResult.Id,
            MongoDocumentId = mongoId,
            ImageUrl = imageUrl,
            TestCount = request.ExtractedData.Parameters.Count,
            OcrConfidence = labResult.OcrConfidence
        };
    }
    
    public async Task<LabResultDetailDto?> GetLabResultAsync(long id)
    {
        var labResult = await _context.LabResults
            .Include(lr => lr.Patient).ThenInclude(p => p.User)
            .Include(lr => lr.Lab)
            .FirstOrDefaultAsync(lr => lr.Id == id);
        
        if (labResult == null)
            return null;
        
        var mongoDoc = await _mongoService.GetLabResultDocumentAsync(labResult.MongoDocumentId);
        
        return new LabResultDetailDto
        {
            Id = labResult.Id,
            PatientId = labResult.PatientId,
            PatientName = labResult.Patient.FullName,
            LabId = labResult.LabId,
            LabName = labResult.Lab?.Name,
            ImageUrl = labResult.OriginalImageUrl,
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
        
        var summaries = new List<LabResultSummaryDto>();
        
        foreach (var labResult in labResults)
        {
            var mongoDoc = await _mongoService.GetLabResultDocumentAsync(labResult.MongoDocumentId);
            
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
        // Try to determine test type from parameters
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
        
        // Higher confidence if more fields are populated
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
            return date;
        
        return DateTime.UtcNow;
    }
}
