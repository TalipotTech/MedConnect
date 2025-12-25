using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MedConnect.API.Services;
using MedConnect.API.Models;
using System.Security.Claims;

namespace MedConnect.API.Controllers;

/// <summary>
/// Health Analysis API Controller
/// Provides endpoints for health insights and recommendations based on prescriptions
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class HealthAnalysisController : ControllerBase
{
    private readonly IHealthAnalysisService _healthAnalysisService;
    private readonly ILogger<HealthAnalysisController> _logger;

    private const string DISCLAIMER = "Health insights are AI-generated for informational purposes only. " +
        "Always consult your doctor or healthcare provider for medical decisions.";

    public HealthAnalysisController(
        IHealthAnalysisService healthAnalysisService,
        ILogger<HealthAnalysisController> logger)
    {
        _healthAnalysisService = healthAnalysisService;
        _logger = logger;
    }

    /// <summary>
    /// Get comprehensive health insights for a prescription
    /// </summary>
    /// <param name="prescriptionId">Prescription ID</param>
    [HttpGet("prescription/{prescriptionId}")]
    [ProducesResponseType(typeof(HealthInsightsResponse), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(404)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<HealthInsightsResponse>> GetPrescriptionHealthInsights(string prescriptionId)
    {
        try
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId) || !long.TryParse(userId, out var patientId))
            {
                return Unauthorized(new { error = "Invalid user authentication" });
            }

            _logger.LogInformation("Getting health insights for prescription {PrescriptionId}", prescriptionId);

            var insights = await _healthAnalysisService.AnalyzePrescriptionHealthAsync(prescriptionId, patientId);

            return Ok(new HealthInsightsResponse
            {
                Success = true,
                Data = insights,
                Disclaimer = DISCLAIMER
            });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Prescription {PrescriptionId} not found", prescriptionId);
            return NotFound(new { error = "Prescription not found" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting health insights for prescription {PrescriptionId}", prescriptionId);
            return StatusCode(500, new { error = "Failed to get health insights" });
        }
    }

    /// <summary>
    /// Check for health alerts based on medicines
    /// </summary>
    [HttpPost("alerts")]
    [ProducesResponseType(typeof(HealthAlertsResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<HealthAlertsResponse>> CheckHealthAlerts(
        [FromBody] HealthAlertsRequest request)
    {
        try
        {
            if (request.Medicines == null || !request.Medicines.Any())
            {
                return BadRequest(new { error = "At least 1 medicine required" });
            }

            _logger.LogInformation("Checking health alerts for {Count} medicines", request.Medicines.Count);

            var alerts = await _healthAnalysisService.CheckHealthAlertsAsync(
                request.Medicines,
                request.PatientContext);

            return Ok(new HealthAlertsResponse
            {
                Success = true,
                Data = alerts,
                Disclaimer = "Alerts are AI-generated. Consult your doctor for any concerns."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking health alerts");
            return StatusCode(500, new { error = "Failed to check health alerts" });
        }
    }

    /// <summary>
    /// Get health recommendations based on medicines
    /// </summary>
    [HttpPost("recommendations")]
    [ProducesResponseType(typeof(HealthRecommendationsResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<HealthRecommendationsResponse>> GetHealthRecommendations(
        [FromBody] HealthRecommendationsRequest request)
    {
        try
        {
            if (request.Medicines == null || !request.Medicines.Any())
            {
                return BadRequest(new { error = "At least 1 medicine required" });
            }

            _logger.LogInformation("Getting health recommendations for {Count} medicines", request.Medicines.Count);

            var recommendations = await _healthAnalysisService.GetHealthRecommendationsAsync(
                request.Medicines,
                request.PatientContext);

            return Ok(new HealthRecommendationsResponse
            {
                Success = true,
                Data = recommendations,
                Disclaimer = DISCLAIMER
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting health recommendations");
            return StatusCode(500, new { error = "Failed to get health recommendations" });
        }
    }
}

#region Request/Response Models

public class HealthInsightsResponse
{
    public bool Success { get; set; }
    public HealthInsights? Data { get; set; }
    public string? Disclaimer { get; set; }
}

public class HealthAlertsRequest
{
    public List<PrescribedMedicine> Medicines { get; set; } = new();
    public PatientContext? PatientContext { get; set; }
}

public class HealthAlertsResponse
{
    public bool Success { get; set; }
    public List<HealthAlert>? Data { get; set; }
    public string? Disclaimer { get; set; }
}

public class HealthRecommendationsRequest
{
    public List<PrescribedMedicine> Medicines { get; set; } = new();
    public PatientContext? PatientContext { get; set; }
}

public class HealthRecommendationsResponse
{
    public bool Success { get; set; }
    public HealthRecommendations? Data { get; set; }
    public string? Disclaimer { get; set; }
}

#endregion
