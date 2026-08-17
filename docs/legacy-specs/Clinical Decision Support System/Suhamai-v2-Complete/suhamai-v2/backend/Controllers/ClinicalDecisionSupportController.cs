using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Suhamai.Api.Services;

namespace Suhamai.Api.Controllers;

/// <summary>
/// Clinical Decision Support API Controller
/// Provides AI-powered clinical analysis for doctors:
/// - OCR extraction from handwritten notes
/// - Differential diagnosis with confidence levels
/// - Treatment protocols with step-by-step procedures
/// - Medicine recommendations with dosing
/// - Lab test recommendations
/// - Admission criteria assessment
/// </summary>
[ApiController]
[Route("api/v1/clinical")]
[Authorize(Policy = "ProviderOnly")]
public class ClinicalDecisionSupportController : ControllerBase
{
    private readonly ClinicalDecisionSupportService _clinicalService;
    private readonly ILogger<ClinicalDecisionSupportController> _logger;

    public ClinicalDecisionSupportController(
        ClinicalDecisionSupportService clinicalService,
        ILogger<ClinicalDecisionSupportController> logger)
    {
        _clinicalService = clinicalService;
        _logger = logger;
    }

    /// <summary>
    /// Analyze clinical notes from image (OCR + AI Analysis)
    /// Accepts handwritten clinical notes and returns comprehensive analysis
    /// </summary>
    /// <remarks>
    /// This is the main endpoint for clinical decision support.
    /// 
    /// Pipeline:
    /// 1. OCR extracts text from handwritten notes (Gemini)
    /// 2. AI parses clinical findings (Claude)
    /// 3. AI generates comprehensive clinical analysis (Claude)
    /// 
    /// Returns:
    /// - Parsed clinical findings
    /// - Differential diagnoses with ICD-10 codes
    /// - Recommended investigations
    /// - Treatment protocol
    /// - Medicine recommendations
    /// - Admission assessment
    /// - Red flags and warnings
    /// </remarks>
    [HttpPost("analyze-notes")]
    [RequestSizeLimit(10 * 1024 * 1024)] // 10MB limit
    public async Task<ActionResult<ClinicalAnalysisResponse>> AnalyzeClinicalNotes(
        IFormFile image,
        [FromForm] int? patientAge,
        [FromForm] string? patientGender,
        [FromForm] decimal? patientWeight,
        [FromForm] string? allergies,
        [FromForm] string? comorbidities,
        [FromForm] string? currentMedications,
        [FromForm] string? doctorSpecialty)
    {
        try
        {
            if (image == null || image.Length == 0)
            {
                return BadRequest(new { error = "Image file is required" });
            }

            // Validate image type
            var allowedTypes = new[] { "image/jpeg", "image/png", "image/webp", "image/heic" };
            if (!allowedTypes.Contains(image.ContentType.ToLower()))
            {
                return BadRequest(new { error = "Invalid image format. Supported: JPEG, PNG, WebP, HEIC" });
            }

            _logger.LogInformation(
                "Clinical analysis request from {Specialty} for {Age}yo {Gender}",
                doctorSpecialty ?? "General", patientAge, patientGender);

            // Build patient demographics
            PatientDemographics? patient = null;
            if (patientAge.HasValue || !string.IsNullOrEmpty(patientGender))
            {
                patient = new PatientDemographics
                {
                    Age = patientAge ?? 0,
                    Gender = patientGender ?? "Unknown",
                    WeightKg = patientWeight,
                    Allergies = ParseCommaSeparated(allergies),
                    Comorbidities = ParseCommaSeparated(comorbidities),
                    CurrentMedications = ParseCommaSeparated(currentMedications)
                };
            }

            // Read image bytes
            using var memoryStream = new MemoryStream();
            await image.CopyToAsync(memoryStream);
            var imageBytes = memoryStream.ToArray();

            // Run clinical analysis pipeline
            var result = await _clinicalService.AnalyzeClinicalNotesAsync(
                imageBytes,
                image.ContentType,
                patient,
                doctorSpecialty);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing clinical notes");
            return StatusCode(500, new { error = "Failed to analyze clinical notes" });
        }
    }

    /// <summary>
    /// Analyze clinical text directly (when OCR is done separately)
    /// </summary>
    [HttpPost("analyze-text")]
    public async Task<ActionResult<ClinicalAnalysisResponse>> AnalyzeClinicalText(
        [FromBody] ClinicalTextAnalysisRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.ClinicalText))
            {
                return BadRequest(new { error = "Clinical text is required" });
            }

            _logger.LogInformation("Analyzing clinical text for {Age}yo patient",
                request.Patient?.Age);

            var result = await _clinicalService.AnalyzeClinicalTextAsync(
                request.ClinicalText,
                request.Patient,
                request.DoctorSpecialty);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing clinical text");
            return StatusCode(500, new { error = "Failed to analyze clinical text" });
        }
    }

    /// <summary>
    /// Get detailed treatment protocol for a specific diagnosis
    /// </summary>
    [HttpGet("treatment-protocol/{diagnosis}")]
    public async Task<ActionResult<TreatmentProtocolResponse>> GetTreatmentProtocol(
        string diagnosis,
        [FromQuery] int? patientAge,
        [FromQuery] string? patientGender,
        [FromQuery] decimal? patientWeight,
        [FromQuery] string? comorbidities)
    {
        try
        {
            PatientDemographics? patient = null;
            if (patientAge.HasValue)
            {
                patient = new PatientDemographics
                {
                    Age = patientAge.Value,
                    Gender = patientGender ?? "Unknown",
                    WeightKg = patientWeight,
                    Comorbidities = ParseCommaSeparated(comorbidities)
                };
            }

            var protocol = await _clinicalService.GetTreatmentProtocolAsync(diagnosis, patient);

            return Ok(new TreatmentProtocolResponse
            {
                Success = true,
                Diagnosis = diagnosis,
                Protocol = protocol,
                Disclaimer = CLINICAL_DISCLAIMER
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting treatment protocol for {Diagnosis}", diagnosis);
            return StatusCode(500, new { error = "Failed to get treatment protocol" });
        }
    }

    /// <summary>
    /// Assess whether patient needs hospital admission
    /// </summary>
    [HttpPost("assess-admission")]
    public async Task<ActionResult<AdmissionAssessmentResponse>> AssessAdmission(
        [FromBody] AdmissionAssessmentRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Diagnosis))
            {
                return BadRequest(new { error = "Diagnosis is required" });
            }

            var assessment = await _clinicalService.AssessAdmissionNeedAsync(
                request.Diagnosis,
                request.VitalSigns,
                request.Symptoms,
                request.Patient);

            return Ok(new AdmissionAssessmentResponse
            {
                Success = true,
                Assessment = assessment,
                Disclaimer = CLINICAL_DISCLAIMER
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assessing admission for {Diagnosis}", request.Diagnosis);
            return StatusCode(500, new { error = "Failed to assess admission need" });
        }
    }

    /// <summary>
    /// Get differential diagnosis for given symptoms
    /// </summary>
    [HttpPost("differential-diagnosis")]
    public async Task<ActionResult<DifferentialDiagnosisResponse>> GetDifferentialDiagnosis(
        [FromBody] DifferentialDiagnosisRequest request)
    {
        try
        {
            if (request.Symptoms == null || !request.Symptoms.Any())
            {
                return BadRequest(new { error = "At least one symptom is required" });
            }

            // Build clinical text from symptoms
            var clinicalText = $"""
                Chief Complaints:
                {string.Join("\n", request.Symptoms.Select(s => $"- {s}"))}
                
                {(request.Duration != null ? $"Duration: {request.Duration}" : "")}
                {(request.VitalSigns != null ? $"Vitals: BP {request.VitalSigns.BloodPressure}, PR {request.VitalSigns.HeartRate}" : "")}
                """;

            var result = await _clinicalService.AnalyzeClinicalTextAsync(
                clinicalText,
                request.Patient,
                request.DoctorSpecialty);

            return Ok(new DifferentialDiagnosisResponse
            {
                Success = true,
                Symptoms = request.Symptoms,
                DifferentialDiagnoses = result.Analysis?.DifferentialDiagnoses,
                RecommendedInvestigations = result.Analysis?.RecommendedInvestigations,
                Disclaimer = CLINICAL_DISCLAIMER
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating differential diagnosis");
            return StatusCode(500, new { error = "Failed to generate differential diagnosis" });
        }
    }

    /// <summary>
    /// Get investigation recommendations for a diagnosis
    /// </summary>
    [HttpGet("investigations/{diagnosis}")]
    public async Task<ActionResult<InvestigationResponse>> GetInvestigations(
        string diagnosis,
        [FromQuery] string? urgency) // stat, urgent, routine
    {
        try
        {
            var result = await _clinicalService.AnalyzeClinicalTextAsync(
                $"Provisional diagnosis: {diagnosis}. Recommend investigations.",
                null,
                null);

            var investigations = result.Analysis?.RecommendedInvestigations;

            // Filter by urgency if specified
            if (!string.IsNullOrEmpty(urgency) && investigations != null)
            {
                if (investigations.LaboratoryTests != null)
                {
                    investigations.LaboratoryTests = investigations.LaboratoryTests
                        .Where(t => t.Urgency.Equals(urgency, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }
            }

            return Ok(new InvestigationResponse
            {
                Success = true,
                Diagnosis = diagnosis,
                Investigations = investigations,
                Disclaimer = CLINICAL_DISCLAIMER
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting investigations for {Diagnosis}", diagnosis);
            return StatusCode(500, new { error = "Failed to get investigations" });
        }
    }

    /// <summary>
    /// Get medicine recommendations for a diagnosis with dosing
    /// </summary>
    [HttpPost("medicine-recommendations")]
    public async Task<ActionResult<MedicineRecommendationResponse>> GetMedicineRecommendations(
        [FromBody] MedicineRecommendationRequest request)
    {
        try
        {
            var clinicalText = $"""
                Diagnosis: {request.Diagnosis}
                {(request.Severity != null ? $"Severity: {request.Severity}" : "")}
                """;

            var result = await _clinicalService.AnalyzeClinicalTextAsync(
                clinicalText,
                request.Patient,
                null);

            return Ok(new MedicineRecommendationResponse
            {
                Success = true,
                Diagnosis = request.Diagnosis,
                Recommendations = result.Analysis?.RecommendedMedicines,
                Disclaimer = CLINICAL_DISCLAIMER
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting medicine recommendations");
            return StatusCode(500, new { error = "Failed to get medicine recommendations" });
        }
    }

    #region Helper Methods

    private List<string>? ParseCommaSeparated(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return null;

        return input.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s => !string.IsNullOrEmpty(s))
            .ToList();
    }

    private const string CLINICAL_DISCLAIMER =
        "⚠️ CLINICAL DECISION SUPPORT DISCLAIMER: " +
        "This analysis is AI-generated for decision support only. " +
        "It is NOT a substitute for clinical judgment. " +
        "Verify all diagnoses and dosages before treatment. " +
        "Final decisions rest with the treating physician.";

    #endregion
}

#region Request/Response DTOs

public class ClinicalTextAnalysisRequest
{
    public string ClinicalText { get; set; } = "";
    public PatientDemographics? Patient { get; set; }
    public string? DoctorSpecialty { get; set; }
}

public class TreatmentProtocolResponse
{
    public bool Success { get; set; }
    public string Diagnosis { get; set; } = "";
    public TreatmentProtocol? Protocol { get; set; }
    public string? Disclaimer { get; set; }
}

public class AdmissionAssessmentRequest
{
    public string Diagnosis { get; set; } = "";
    public VitalSigns? VitalSigns { get; set; }
    public List<string>? Symptoms { get; set; }
    public PatientDemographics? Patient { get; set; }
}

public class AdmissionAssessmentResponse
{
    public bool Success { get; set; }
    public AdmissionAssessment? Assessment { get; set; }
    public string? Disclaimer { get; set; }
}

public class DifferentialDiagnosisRequest
{
    public List<string> Symptoms { get; set; } = new();
    public string? Duration { get; set; }
    public VitalSigns? VitalSigns { get; set; }
    public PatientDemographics? Patient { get; set; }
    public string? DoctorSpecialty { get; set; }
}

public class DifferentialDiagnosisResponse
{
    public bool Success { get; set; }
    public List<string>? Symptoms { get; set; }
    public List<DifferentialDiagnosis>? DifferentialDiagnoses { get; set; }
    public RecommendedInvestigations? RecommendedInvestigations { get; set; }
    public string? Disclaimer { get; set; }
}

public class InvestigationResponse
{
    public bool Success { get; set; }
    public string Diagnosis { get; set; } = "";
    public RecommendedInvestigations? Investigations { get; set; }
    public string? Disclaimer { get; set; }
}

public class MedicineRecommendationRequest
{
    public string Diagnosis { get; set; } = "";
    public string? Severity { get; set; }
    public PatientDemographics? Patient { get; set; }
}

public class MedicineRecommendationResponse
{
    public bool Success { get; set; }
    public string Diagnosis { get; set; } = "";
    public List<MedicineRecommendation>? Recommendations { get; set; }
    public string? Disclaimer { get; set; }
}

#endregion
