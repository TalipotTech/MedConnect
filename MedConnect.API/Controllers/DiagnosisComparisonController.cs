using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using MedConnect.API.Data;
using MedConnect.API.Models;
using MedConnect.API.Models.MongoDB;
using MedConnect.API.Services;

namespace MedConnect.API.Controllers;

[ApiController]
[Route("api/diagnosis-comparison")]
public class DiagnosisComparisonController : ControllerBase
{
    private readonly MedConnectDbContext _context;
    private readonly IMongoDatabase _mongoDatabase;
    private readonly IAiDiagnosisService _geminiService;
    private readonly ClaudeDiagnosisService _claudeService;
    private readonly DiagnosisComparisonService _comparisonService;
    private readonly ILogger<DiagnosisComparisonController> _logger;

    public DiagnosisComparisonController(
        MedConnectDbContext context,
        IMongoDatabase mongoDatabase,
        IAiDiagnosisService geminiService,
        ClaudeDiagnosisService claudeService,
        DiagnosisComparisonService comparisonService,
        ILogger<DiagnosisComparisonController> logger)
    {
        _context = context;
        _mongoDatabase = mongoDatabase;
        _geminiService = geminiService;
        _claudeService = claudeService;
        _comparisonService = comparisonService;
        _logger = logger;
    }

    /// <summary>
    /// Run dual-model diagnosis comparison (Gemini + Claude)
    /// This provides consensus-based clinical decision support
    /// </summary>
    [HttpPost("run")]
    public async Task<IActionResult> RunDualModelComparison([FromBody] DualModelComparisonRequest request)
    {
        try
        {
            _logger.LogInformation("Starting dual-model diagnosis comparison for version {VersionId}", 
                request.DiagnosisVersionId);

            // Get the diagnosis version
            var version = await _context.DiagnosisVersions
                .Include(v => v.DiagnosisSession)
                .FirstOrDefaultAsync(v => v.Id == request.DiagnosisVersionId);

            if (version == null)
            {
                return NotFound(new { error = "Diagnosis version not found" });
            }

            // Get the diagnosis document from MongoDB
            var collection = _mongoDatabase.GetCollection<DiagnosisVersionDocument>("diagnosis_versions");
            var filter = Builders<DiagnosisVersionDocument>.Filter.Eq(d => d.Id, version.MongoDocumentId);
            var diagnosisDoc = await collection.Find(filter).FirstOrDefaultAsync();

            if (diagnosisDoc == null)
            {
                return NotFound(new { error = "Diagnosis document not found in MongoDB" });
            }

            // Prepare data for AI analysis
            var extractedData = diagnosisDoc.ExtractedData ?? new ExtractedDiagnosisData();
            var images = diagnosisDoc.CapturedImages ?? new List<CapturedImageData>();

            // Run both models in parallel
            _logger.LogInformation("Running Gemini and Claude diagnosis in parallel");
            
            var geminiTask = _geminiService.GetDiagnosisSuggestionsAsync(extractedData, images);
            var claudeTask = _claudeService.GetDiagnosisSuggestionsAsync(extractedData, images);

            await Task.WhenAll(geminiTask, claudeTask);

            var geminiSuggestions = await geminiTask;
            var claudeSuggestions = await claudeTask;

            _logger.LogInformation("Both models completed. Running comparison analysis");

            // Compare the results
            var comparisonAnalysis = _comparisonService.CompareDiagnoses(
                geminiSuggestions,
                claudeSuggestions);

            // Save comparison to MongoDB
            var comparisonDoc = new DiagnosisComparisonDocument
            {
                DiagnosisVersionId = version.Id,
                ConsultationId = version.DiagnosisSession.ConsultationId,
                GeminiSuggestions = geminiSuggestions,
                ClaudeSuggestions = claudeSuggestions,
                ComparisonAnalysis = comparisonAnalysis,
                CreatedAt = DateTime.UtcNow,
                ComparisonStatus = "completed"
            };

            var comparisonCollection = _mongoDatabase.GetCollection<DiagnosisComparisonDocument>("diagnosis_comparisons");
            await comparisonCollection.InsertOneAsync(comparisonDoc);

            _logger.LogInformation("Dual-model comparison completed. MongoDB ID: {MongoId}", comparisonDoc.Id);

            var response = new DualModelComparisonResponse
            {
                ComparisonId = comparisonDoc.Id!,
                DiagnosisVersionId = version.Id,
                GeminiSuggestions = geminiSuggestions,
                ClaudeSuggestions = claudeSuggestions,
                ComparisonAnalysis = comparisonAnalysis,
                AgreementScore = comparisonAnalysis.OverallAgreementScore,
                ComparisonStatus = "completed",
                CreatedAt = comparisonDoc.CreatedAt
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error running dual-model diagnosis comparison");
            return StatusCode(500, new { error = "Failed to run dual-model comparison", detail = ex.Message });
        }
    }

    /// <summary>
    /// Get comparison results by version ID
    /// </summary>
    [HttpGet("version/{versionId}")]
    public async Task<IActionResult> GetComparisonByVersion(long versionId)
    {
        try
        {
            var collection = _mongoDatabase.GetCollection<DiagnosisComparisonDocument>("diagnosis_comparisons");
            var filter = Builders<DiagnosisComparisonDocument>.Filter.Eq(d => d.DiagnosisVersionId, versionId);
            var comparison = await collection.Find(filter).FirstOrDefaultAsync();

            if (comparison == null)
            {
                return NotFound(new { error = "Comparison not found for this version" });
            }

            var response = new DualModelComparisonResponse
            {
                ComparisonId = comparison.Id!,
                DiagnosisVersionId = comparison.DiagnosisVersionId,
                GeminiSuggestions = comparison.GeminiSuggestions,
                ClaudeSuggestions = comparison.ClaudeSuggestions,
                ComparisonAnalysis = comparison.ComparisonAnalysis,
                AgreementScore = comparison.ComparisonAnalysis?.OverallAgreementScore ?? 0,
                ComparisonStatus = comparison.ComparisonStatus,
                CreatedAt = comparison.CreatedAt
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving comparison for version {VersionId}", versionId);
            return StatusCode(500, new { error = "Failed to retrieve comparison" });
        }
    }

    /// <summary>
    /// Get comparison by MongoDB comparison ID
    /// </summary>
    [HttpGet("{comparisonId}")]
    public async Task<IActionResult> GetComparison(string comparisonId)
    {
        try
        {
            var collection = _mongoDatabase.GetCollection<DiagnosisComparisonDocument>("diagnosis_comparisons");
            var filter = Builders<DiagnosisComparisonDocument>.Filter.Eq(d => d.Id, comparisonId);
            var comparison = await collection.Find(filter).FirstOrDefaultAsync();

            if (comparison == null)
            {
                return NotFound(new { error = "Comparison not found" });
            }

            var response = new DualModelComparisonResponse
            {
                ComparisonId = comparison.Id!,
                DiagnosisVersionId = comparison.DiagnosisVersionId,
                GeminiSuggestions = comparison.GeminiSuggestions,
                ClaudeSuggestions = comparison.ClaudeSuggestions,
                ComparisonAnalysis = comparison.ComparisonAnalysis,
                AgreementScore = comparison.ComparisonAnalysis?.OverallAgreementScore ?? 0,
                ComparisonStatus = comparison.ComparisonStatus,
                CreatedAt = comparison.CreatedAt
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving comparison {ComparisonId}", comparisonId);
            return StatusCode(500, new { error = "Failed to retrieve comparison" });
        }
    }

    /// <summary>
    /// Get all comparisons for a consultation
    /// </summary>
    [HttpGet("consultation/{consultationId}")]
    public async Task<IActionResult> GetComparisonsByConsultation(long consultationId)
    {
        try
        {
            var collection = _mongoDatabase.GetCollection<DiagnosisComparisonDocument>("diagnosis_comparisons");
            var filter = Builders<DiagnosisComparisonDocument>.Filter.Eq(d => d.ConsultationId, consultationId);
            var comparisons = await collection.Find(filter).ToListAsync();

            var responses = comparisons.Select(c => new DualModelComparisonResponse
            {
                ComparisonId = c.Id!,
                DiagnosisVersionId = c.DiagnosisVersionId,
                GeminiSuggestions = c.GeminiSuggestions,
                ClaudeSuggestions = c.ClaudeSuggestions,
                ComparisonAnalysis = c.ComparisonAnalysis,
                AgreementScore = c.ComparisonAnalysis?.OverallAgreementScore ?? 0,
                ComparisonStatus = c.ComparisonStatus,
                CreatedAt = c.CreatedAt
            }).ToList();

            return Ok(responses);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving comparisons for consultation {ConsultationId}", consultationId);
            return StatusCode(500, new { error = "Failed to retrieve comparisons" });
        }
    }
}

// DTOs
public class DualModelComparisonRequest
{
    public long DiagnosisVersionId { get; set; }
}

public class DualModelComparisonResponse
{
    public string ComparisonId { get; set; } = string.Empty;
    public long DiagnosisVersionId { get; set; }
    public AiDiagnosisSuggestions? GeminiSuggestions { get; set; }
    public AiDiagnosisSuggestions? ClaudeSuggestions { get; set; }
    public ComparisonAnalysis? ComparisonAnalysis { get; set; }
    public double AgreementScore { get; set; }
    public string ComparisonStatus { get; set; } = "completed";
    public DateTime CreatedAt { get; set; }
}
