using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MedConnect.API.Services;
using MedConnect.API.Models;

namespace MedConnect.API.Controllers;

/// <summary>
/// Medicine Analysis API Controller
/// Provides endpoints for medicine information, interactions, and AI-powered analysis
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class MedicineController : ControllerBase
{
    private readonly IMedicineAnalysisService _medicineService;
    private readonly ILogger<MedicineController> _logger;

    private const string DISCLAIMER = "This information is for educational purposes only. " +
        "Always consult your doctor or pharmacist before making any changes to your medication regimen.";

    public MedicineController(
        IMedicineAnalysisService medicineService,
        ILogger<MedicineController> logger)
    {
        _medicineService = medicineService;
        _logger = logger;
    }

    /// <summary>
    /// Get comprehensive information about a medicine
    /// </summary>
    /// <param name="medicineName">Name of the medicine</param>
    /// <param name="condition">Optional: Medical condition context</param>
    [HttpGet("info/{medicineName}")]
    [ProducesResponseType(typeof(MedicineInfoResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<MedicineInfoResponse>> GetMedicineInfo(
        string medicineName,
        [FromQuery] string? condition = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(medicineName))
            {
                return BadRequest(new { error = "Medicine name is required" });
            }

            _logger.LogInformation("Getting info for medicine: {Medicine}", medicineName);

            var info = await _medicineService.GetMedicineInfoAsync(medicineName, condition);

            return Ok(new MedicineInfoResponse
            {
                Success = true,
                Data = info,
                Disclaimer = DISCLAIMER
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting medicine info for {Medicine}", medicineName);
            return StatusCode(500, new { error = "Failed to get medicine information" });
        }
    }

    /// <summary>
    /// Check for drug interactions between multiple medicines
    /// </summary>
    [HttpPost("interactions")]
    [ProducesResponseType(typeof(InteractionCheckResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<InteractionCheckResponse>> CheckInteractions(
        [FromBody] InteractionCheckRequest request)
    {
        try
        {
            if (request.Medicines == null || request.Medicines.Count < 2)
            {
                return BadRequest(new { error = "At least 2 medicines required" });
            }

            _logger.LogInformation("Checking interactions for {Count} medicines", 
                request.Medicines.Count);

            var result = await _medicineService.CheckDrugInteractionsAsync(request.Medicines);

            return Ok(new InteractionCheckResponse
            {
                Success = true,
                Data = result,
                Disclaimer = "Drug interaction information is for reference only. " +
                            "Always consult your doctor or pharmacist."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking drug interactions");
            return StatusCode(500, new { error = "Failed to check interactions" });
        }
    }

    /// <summary>
    /// Get medicine alternatives/substitutes
    /// </summary>
    [HttpGet("alternatives/{medicineName}")]
    [ProducesResponseType(typeof(AlternativesResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<AlternativesResponse>> GetAlternatives(
        string medicineName,
        [FromQuery] string? reason = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(medicineName))
            {
                return BadRequest(new { error = "Medicine name is required" });
            }

            _logger.LogInformation("Getting alternatives for: {Medicine}", medicineName);

            var alternatives = await _medicineService.GetAlternativesAsync(medicineName, reason);

            return Ok(new AlternativesResponse
            {
                Success = true,
                Data = alternatives,
                Disclaimer = "Always consult your doctor before switching medications."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting alternatives for {Medicine}", medicineName);
            return StatusCode(500, new { error = "Failed to get alternatives" });
        }
    }

    /// <summary>
    /// Analyze a prescription for safety and recommendations
    /// </summary>
    [HttpPost("analyze-prescription")]
    [Authorize]
    [ProducesResponseType(typeof(PrescriptionAnalysisResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<PrescriptionAnalysisResponse>> AnalyzePrescription(
        [FromBody] PrescriptionAnalysisRequest request)
    {
        try
        {
            if (request.Medicines == null || !request.Medicines.Any())
            {
                return BadRequest(new { error = "At least 1 medicine required" });
            }

            _logger.LogInformation("Analyzing prescription with {Count} medicines", 
                request.Medicines.Count);

            var analysis = await _medicineService.AnalyzePrescriptionAsync(
                request.Medicines,
                request.PatientContext);

            return Ok(new PrescriptionAnalysisResponse
            {
                Success = true,
                Data = analysis,
                Disclaimer = DISCLAIMER
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing prescription");
            return StatusCode(500, new { error = "Failed to analyze prescription" });
        }
    }

    /// <summary>
    /// Ask questions about a medicine (AI Chat)
    /// </summary>
    [HttpPost("chat")]
    [ProducesResponseType(typeof(ChatApiResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<ChatApiResponse>> AskQuestion(
        [FromBody] MedicineChatRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Question))
            {
                return BadRequest(new { error = "Question is required" });
            }

            _logger.LogInformation("Processing medicine chat question");

            var response = await _medicineService.AskAboutMedicineAsync(
                request.Question,
                request.MedicineName,
                request.ConversationHistory);

            return Ok(new ChatApiResponse
            {
                Success = true,
                Data = response
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing chat question");
            return StatusCode(500, new { error = "Failed to process question" });
        }
    }

    /// <summary>
    /// Get dosage recommendation based on patient profile
    /// </summary>
    [HttpPost("dosage-recommendation")]
    [Authorize]
    [ProducesResponseType(typeof(DosageRecommendationResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<DosageRecommendationResponse>> GetDosageRecommendation(
        [FromBody] DosageRecommendationRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.MedicineName))
            {
                return BadRequest(new { error = "Medicine name is required" });
            }

            if (request.PatientProfile == null)
            {
                return BadRequest(new { error = "Patient profile is required" });
            }

            _logger.LogInformation("Getting dosage recommendation for {Medicine}", 
                request.MedicineName);

            var recommendation = await _medicineService.GetDosageRecommendationAsync(
                request.MedicineName,
                request.PatientProfile);

            return Ok(new DosageRecommendationResponse
            {
                Success = true,
                Data = recommendation,
                Disclaimer = "Dosage recommendations are general guidance only. " +
                            "Always follow your doctor's prescription."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting dosage recommendation for {Medicine}", 
                request.MedicineName);
            return StatusCode(500, new { error = "Failed to get dosage recommendation" });
        }
    }
}

#region Request/Response Models

public class MedicineInfoResponse
{
    public bool Success { get; set; }
    public MedicineInfo? Data { get; set; }
    public string? Disclaimer { get; set; }
}

public class InteractionCheckRequest
{
    public List<string> Medicines { get; set; } = new();
}

public class InteractionCheckResponse
{
    public bool Success { get; set; }
    public DrugInteractionResult? Data { get; set; }
    public string? Disclaimer { get; set; }
}

public class AlternativesResponse
{
    public bool Success { get; set; }
    public List<MedicineAlternative>? Data { get; set; }
    public string? Disclaimer { get; set; }
}

public class PrescriptionAnalysisRequest
{
    public List<PrescribedMedicine> Medicines { get; set; } = new();
    public PatientContext? PatientContext { get; set; }
}

public class PrescriptionAnalysisResponse
{
    public bool Success { get; set; }
    public PrescriptionAnalysis? Data { get; set; }
    public string? Disclaimer { get; set; }
}

public class MedicineChatRequest
{
    public string Question { get; set; } = "";
    public string? MedicineName { get; set; }
    public List<ChatMessage>? ConversationHistory { get; set; }
}

public class ChatApiResponse
{
    public bool Success { get; set; }
    public ChatResponse? Data { get; set; }
}

public class DosageRecommendationRequest
{
    public string MedicineName { get; set; } = "";
    public PatientProfile PatientProfile { get; set; } = new();
}

public class DosageRecommendationResponse
{
    public bool Success { get; set; }
    public DosageRecommendation? Data { get; set; }
    public string? Disclaimer { get; set; }
}

#endregion
