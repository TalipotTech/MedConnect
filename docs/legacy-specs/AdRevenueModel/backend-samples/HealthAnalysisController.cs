using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Suhamai.Api.Services;

namespace Suhamai.Api.Controllers;

/// <summary>
/// Health Analysis API Controller
/// Provides endpoints for medical document analysis and health recommendations
/// </summary>
[ApiController]
[Route("api/v1/health-analysis")]
[Authorize]
public class HealthAnalysisController : ControllerBase
{
    private readonly HealthAnalysisService _healthAnalysisService;
    private readonly GeminiOcrService _ocrService;
    private readonly ILogger<HealthAnalysisController> _logger;

    public HealthAnalysisController(
        HealthAnalysisService healthAnalysisService,
        GeminiOcrService ocrService,
        ILogger<HealthAnalysisController> logger)
    {
        _healthAnalysisService = healthAnalysisService;
        _ocrService = ocrService;
        _logger = logger;
    }

    /// <summary>
    /// Analyze a single medical document (image)
    /// Stage 1: OCR with Gemini, Stage 2: Analysis with Claude
    /// </summary>
    [HttpPost("document")]
    [RequestSizeLimit(10 * 1024 * 1024)] // 10MB limit
    public async Task<ActionResult<DocumentAnalysisResponse>> AnalyzeDocument(
        [FromForm] AnalyzeDocumentRequest request)
    {
        try
        {
            var patientId = User.FindFirst("sub")?.Value 
                ?? throw new UnauthorizedAccessException();

            // Validate file
            if (request.Image == null || request.Image.Length == 0)
            {
                return BadRequest(new { error = "No image provided" });
            }

            // Read image bytes
            using var memoryStream = new MemoryStream();
            await request.Image.CopyToAsync(memoryStream);
            var imageBytes = memoryStream.ToArray();

            // Stage 1: OCR with Gemini
            _logger.LogInformation("Starting OCR for document type: {DocumentType}", request.DocumentType);
            
            var ocrResult = await _ocrService.ExtractMedicalDataAsync(
                imageBytes,
                request.Image.ContentType,
                request.DocumentType);

            if (!ocrResult.Success)
            {
                return BadRequest(new { error = "Failed to extract text from image", details = ocrResult.Error });
            }

            // Create extracted data object
            var extractedData = new ExtractedDocumentData
            {
                DocumentType = request.DocumentType,
                DocumentDate = request.DocumentDate ?? DateTime.UtcNow,
                RawText = ocrResult.RawText ?? "",
                StructuredData = ocrResult.StructuredData
            };

            // Stage 2: Analysis with Claude
            _logger.LogInformation("Starting Claude analysis for patient: {PatientId}", patientId);
            
            var analysisResult = await _healthAnalysisService.AnalyzeSingleDocumentAsync(
                patientId,
                ocrResult.DocumentId ?? Guid.NewGuid().ToString(),
                extractedData);

            return Ok(new DocumentAnalysisResponse
            {
                Success = true,
                DocumentId = ocrResult.DocumentId,
                OcrResult = new OcrResultDto
                {
                    RawText = ocrResult.RawText,
                    Confidence = ocrResult.Confidence,
                    Medications = ocrResult.Medications,
                    Diagnosis = ocrResult.Diagnosis
                },
                Analysis = analysisResult,
                Disclaimer = MEDICAL_DISCLAIMER
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing document");
            return StatusCode(500, new { error = "Failed to analyze document" });
        }
    }

    /// <summary>
    /// Get comprehensive health analysis for a patient
    /// Analyzes all documents and generates recommendations
    /// </summary>
    [HttpGet("patient/{patientId}")]
    public async Task<ActionResult<PatientHealthAnalysisResponse>> GetPatientAnalysis(
        string patientId,
        [FromQuery] bool forceRefresh = false)
    {
        try
        {
            // Verify access (patient can only access their own data, or provider access)
            var currentUserId = User.FindFirst("sub")?.Value;
            var userRole = User.FindFirst("role")?.Value;
            
            if (currentUserId != patientId && userRole != "Doctor" && userRole != "Admin")
            {
                return Forbid();
            }

            // Get patient profile if available
            PatientProfile? profile = null; // TODO: Fetch from database

            var analysis = await _healthAnalysisService.AnalyzePatientHistoryAsync(
                patientId,
                profile);

            return Ok(new PatientHealthAnalysisResponse
            {
                Success = true,
                Analysis = analysis,
                Disclaimer = MEDICAL_DISCLAIMER
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting patient analysis for {PatientId}", patientId);
            return StatusCode(500, new { error = "Failed to get patient analysis" });
        }
    }

    /// <summary>
    /// Check for drug interactions
    /// </summary>
    [HttpPost("drug-interactions")]
    public async Task<ActionResult<DrugInteractionResponse>> CheckDrugInteractions(
        [FromBody] DrugInteractionRequest request)
    {
        try
        {
            if (request.Medications == null || request.Medications.Count < 2)
            {
                return BadRequest(new { error = "At least 2 medications required" });
            }

            var result = await _healthAnalysisService.CheckDrugInteractionsAsync(
                request.Medications);

            return Ok(new DrugInteractionResponse
            {
                Success = true,
                Result = result,
                Disclaimer = "Drug interaction information is for educational purposes only. " +
                            "Always consult your pharmacist or doctor before making medication changes."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking drug interactions");
            return StatusCode(500, new { error = "Failed to check drug interactions" });
        }
    }

    /// <summary>
    /// Get recommended follow-up tests
    /// </summary>
    [HttpPost("recommended-tests")]
    public async Task<ActionResult<TestRecommendationResponse>> GetRecommendedTests(
        [FromBody] TestRecommendationRequest request)
    {
        try
        {
            var patientId = User.FindFirst("sub")?.Value 
                ?? throw new UnauthorizedAccessException();

            var recommendations = await _healthAnalysisService.GetRecommendedTestsAsync(
                patientId,
                request.Conditions,
                request.RecentLabResults);

            return Ok(new TestRecommendationResponse
            {
                Success = true,
                Recommendations = recommendations,
                Disclaimer = "Test recommendations are suggestions based on your conditions. " +
                            "Your doctor will determine which tests are actually needed."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting test recommendations");
            return StatusCode(500, new { error = "Failed to get test recommendations" });
        }
    }

    /// <summary>
    /// Get specialist consultation recommendations
    /// </summary>
    [HttpPost("specialist-recommendations")]
    public async Task<ActionResult<SpecialistRecommendationResponse>> GetSpecialistRecommendations(
        [FromBody] SpecialistRecommendationRequest request)
    {
        try
        {
            var recommendations = await _healthAnalysisService.GetSpecialistRecommendationsAsync(
                request.Conditions,
                request.Alerts ?? new List<HealthAlert>());

            return Ok(new SpecialistRecommendationResponse
            {
                Success = true,
                Recommendations = recommendations,
                Disclaimer = "Specialist recommendations are suggestions only. " +
                            "Consult your primary care doctor for referrals."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting specialist recommendations");
            return StatusCode(500, new { error = "Failed to get specialist recommendations" });
        }
    }

    /// <summary>
    /// Get health alerts for a patient
    /// </summary>
    [HttpGet("alerts/{patientId}")]
    public async Task<ActionResult<HealthAlertsResponse>> GetHealthAlerts(string patientId)
    {
        try
        {
            var currentUserId = User.FindFirst("sub")?.Value;
            if (currentUserId != patientId)
            {
                return Forbid();
            }

            var analysis = await _healthAnalysisService.AnalyzePatientHistoryAsync(patientId);

            return Ok(new HealthAlertsResponse
            {
                Success = true,
                Alerts = analysis.Alerts,
                LastUpdated = analysis.AnalyzedAt
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting health alerts for {PatientId}", patientId);
            return StatusCode(500, new { error = "Failed to get health alerts" });
        }
    }

    private const string MEDICAL_DISCLAIMER = 
        "⚠️ IMPORTANT: This analysis is generated by AI for informational purposes only. " +
        "It is NOT a substitute for professional medical advice, diagnosis, or treatment. " +
        "Always consult qualified healthcare providers for medical decisions. " +
        "In case of emergency, contact emergency services immediately.";
}

#region Request/Response DTOs

public class AnalyzeDocumentRequest
{
    public IFormFile? Image { get; set; }
    public string DocumentType { get; set; } = "prescription"; // prescription, lab_report, diagnosis, other
    public DateTime? DocumentDate { get; set; }
}

public class DocumentAnalysisResponse
{
    public bool Success { get; set; }
    public string? DocumentId { get; set; }
    public OcrResultDto? OcrResult { get; set; }
    public DocumentAnalysisResult? Analysis { get; set; }
    public string? Disclaimer { get; set; }
}

public class OcrResultDto
{
    public string? RawText { get; set; }
    public double? Confidence { get; set; }
    public List<MedicationDto>? Medications { get; set; }
    public string? Diagnosis { get; set; }
}

public class MedicationDto
{
    public string Name { get; set; } = "";
    public string? Dosage { get; set; }
    public string? Frequency { get; set; }
    public string? Duration { get; set; }
}

public class PatientHealthAnalysisResponse
{
    public bool Success { get; set; }
    public PatientHealthAnalysis? Analysis { get; set; }
    public string? Disclaimer { get; set; }
}

public class DrugInteractionRequest
{
    public List<Medication> Medications { get; set; } = new();
}

public class DrugInteractionResponse
{
    public bool Success { get; set; }
    public DrugInteractionResult? Result { get; set; }
    public string? Disclaimer { get; set; }
}

public class TestRecommendationRequest
{
    public List<string> Conditions { get; set; } = new();
    public List<LabResult>? RecentLabResults { get; set; }
}

public class TestRecommendationResponse
{
    public bool Success { get; set; }
    public List<TestRecommendation> Recommendations { get; set; } = new();
    public string? Disclaimer { get; set; }
}

public class SpecialistRecommendationRequest
{
    public List<string> Conditions { get; set; } = new();
    public List<HealthAlert>? Alerts { get; set; }
}

public class SpecialistRecommendationResponse
{
    public bool Success { get; set; }
    public List<SpecialistRecommendation> Recommendations { get; set; } = new();
    public string? Disclaimer { get; set; }
}

public class HealthAlertsResponse
{
    public bool Success { get; set; }
    public List<HealthAlert> Alerts { get; set; } = new();
    public DateTime LastUpdated { get; set; }
}

#endregion
