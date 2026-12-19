using MedConnect.API.DTOs;
using MedConnect.API.Services;
using MedConnect.API.Services.Doctor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace MedConnect.API.Controllers.Doctor;

/// <summary>
/// Doctor-specific prescription scanning and viewing controller
/// OCR uses the configured Gemini models; enhanced medicine analysis uses the configured advanced model
/// Separated from pharmacy workflow for better code organization
/// </summary>
[ApiController]
[Route("api/doctor/prescriptions")]
[Authorize]
public class DoctorPrescriptionsController : ControllerBase
{
    private readonly IDoctorPrescriptionService _prescriptionService;
    private readonly ILogger<DoctorPrescriptionsController> _logger;

    private readonly IErrorLogService _errorLog;

    public DoctorPrescriptionsController(
        IDoctorPrescriptionService prescriptionService,
        ILogger<DoctorPrescriptionsController> logger,
        IErrorLogService errorLog)
    {
        _errorLog = errorLog;
        _prescriptionService = prescriptionService;
        _logger = logger;
    }

    /// <summary>
    /// Doctor scans a patient's prescription
    /// Uses the configured Gemini flash model for OCR extraction
    /// </summary>
    /// <param name="patientId">Patient ID from SQL database</param>
    /// <param name="consultationId">Optional consultation ID</param>
    /// <param name="image">Prescription image file</param>
    /// <returns>Scanned prescription with extracted medicines</returns>
    [HttpPost("scan")]
    [ProducesResponseType(typeof(ScannedPrescriptionResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> ScanPrescription(
        [FromForm] long patientId,
        [FromForm] long? consultationId,
        IFormFile image)
    {
        try
        {
            if (image == null || image.Length == 0)
            {
                return BadRequest(new { message = "No image provided" });
            }

            // Get doctor ID from JWT claims
            var doctorIdClaim = User.FindFirst("DoctorId")?.Value;
            if (string.IsNullOrEmpty(doctorIdClaim) || !long.TryParse(doctorIdClaim, out var doctorId))
            {
                return Unauthorized(new { message = "Doctor ID not found in token" });
            }

            _logger.LogInformation("Doctor {DoctorId} scanning prescription for patient {PatientId}",
                doctorId, patientId);

            // Read image bytes
            using var ms = new MemoryStream();
            await image.CopyToAsync(ms);
            var imageBytes = ms.ToArray();

            // Process with the configured OCR model
            var result = await _prescriptionService.ProcessDoctorScanAsync(
                doctorId,
                patientId,
                consultationId,
                imageBytes,
                image.ContentType);

            return Ok(new
            {
                success = true,
                data = result,
                message = "Prescription scanned successfully"
            });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid argument in doctor prescription scan");
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error scanning prescription for doctor");
            return StatusCode(500, new { message = "Failed to scan prescription", error = ex.Message });
        }
    }

    /// <summary>
    /// Get a specific prescription by ID
    /// </summary>
    /// <param name="prescriptionId">MongoDB prescription ID</param>
    /// <returns>Full prescription details with medicines</returns>
    [HttpGet("{prescriptionId}")]
    [ProducesResponseType(typeof(ScannedPrescriptionResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetPrescription(string prescriptionId)
    {
        try
        {
            var prescription = await _prescriptionService.GetPrescriptionByIdAsync(prescriptionId);
            return Ok(new
            {
                success = true,
                data = prescription
            });
        }
        catch (ArgumentException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving prescription {PrescriptionId}", prescriptionId);
            return StatusCode(500, new { message = "Failed to retrieve prescription" });
        }
    }

    /// <summary>
    /// Doctor scans of one patient, by any doctor (the patient's Prescriptions list shows them)
    /// </summary>
    [HttpGet("patient/{patientId:long}")]
    [Authorize(Roles = "Doctor,Admin")]
    [ProducesResponseType(typeof(List<ScannedPrescriptionListItemDto>), 200)]
    public async Task<IActionResult> GetPatientScans(long patientId)
    {
        var prescriptions = await _prescriptionService.GetPatientDoctorScansAsync(patientId);
        return Ok(new { success = true, data = prescriptions, count = prescriptions.Count });
    }

    /// <summary>
    /// Get all prescriptions scanned by the logged-in doctor
    /// </summary>
    /// <returns>List of prescription summaries</returns>
    [HttpGet("my-scans")]
    [ProducesResponseType(typeof(List<ScannedPrescriptionListItemDto>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetMyPrescriptions()
    {
        try
        {
            // Get doctor ID from JWT claims
            var doctorIdClaim = User.FindFirst("DoctorId")?.Value;
            if (string.IsNullOrEmpty(doctorIdClaim) || !long.TryParse(doctorIdClaim, out var doctorId))
            {
                return Unauthorized(new { message = "Doctor ID not found in token" });
            }

            var prescriptions = await _prescriptionService.GetDoctorPrescriptionsAsync(doctorId);

            return Ok(new
            {
                success = true,
                data = prescriptions,
                count = prescriptions.Count
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving doctor prescriptions");
            return StatusCode(500, new { message = "Failed to retrieve prescriptions" });
        }
    }

    /// <summary>
    /// Refine a prescription's OCR data
    /// Can refine whole image or a selected region
    /// Uses the configured Gemini pro model for refinement
    /// </summary>
    /// <param name="prescriptionId">MongoDB prescription ID</param>
    /// <param name="request">Refinement request with optional region</param>
    /// <returns>Updated prescription with refinement history</returns>
    [HttpPost("{prescriptionId}/refine")]
    [ProducesResponseType(typeof(ScannedPrescriptionResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> RefinePrescription(
        string prescriptionId,
        [FromBody] RefineRegionRequest request)
    {
        try
        {
            _logger.LogInformation("Refining prescription {PrescriptionId}",
                prescriptionId);

            var result = await _prescriptionService.RefinePrescriptionAsync(prescriptionId, request);

            return Ok(new
            {
                success = true,
                data = result,
                message = "Prescription refined successfully"
            });
        }
        catch (ArgumentException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error refining prescription {PrescriptionId}", prescriptionId);
            var reference = await _errorLog.LogAsync("Doctor prescription refine", prescriptionId, ex, HttpContext);
            return StatusCode(500, new { message = RefineFailureMessage.For(request?.Region != null, reference), reference });
        }
    }

    /// <summary>
    /// Get enhanced medicine information for a medicine in the prescription
    /// Integrates with existing enhanced medicine feature
    /// </summary>
    /// <param name="medicineName">Name of the medicine</param>
    /// <param name="patientAge">Optional patient age for age-specific dosing</param>
    /// <returns>Enhanced medicine information</returns>
    [HttpGet("medicine/{medicineName}/enhanced")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> GetEnhancedMedicineInfo(
        string medicineName,
        [FromQuery] int? patientAge = null)
    {
        try
        {
            // This endpoint delegates to the existing enhanced medicine service
            // The frontend will call this to get detailed medicine information
            // Implementation will be handled by the existing MedicineInfoService

            _logger.LogInformation("Doctor requesting enhanced medicine info for: {MedicineName}, Age: {PatientAge}",
                medicineName, patientAge);

            // Return info that this endpoint is available
            // The actual implementation uses the existing PrescriptionScanController endpoint
            return Ok(new
            {
                success = true,
                message = "Use /api/v1/prescription-scans/medicine/{medicineName}/enhanced endpoint",
                redirectUrl = $"/api/v1/prescription-scans/medicine/{medicineName}/enhanced?patientAge={patientAge}"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in enhanced medicine info endpoint");
            return StatusCode(500, new { message = "Failed to retrieve medicine information" });
        }
    }
}
