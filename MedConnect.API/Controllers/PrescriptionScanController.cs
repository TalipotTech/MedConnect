using MedConnect.API.DTOs;
using MedConnect.API.Services;
using MedConnect.API.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MedConnect.API.Controllers;

[ApiController]
[Route("api/v1/prescription-scans")]
public class PrescriptionScanController : ControllerBase
{
    private readonly IPrescriptionScanService _prescriptionService;
    private readonly IMedicineInfoService _medicineService;
    private readonly IAiChatService _chatService;
    private readonly MedConnectDbContext _context;
    private readonly ILogger<PrescriptionScanController> _logger;
    private readonly IPrescriptionVitalsPolicy _vitalsPolicy;

    public PrescriptionScanController(
        IPrescriptionScanService prescriptionService,
        IMedicineInfoService medicineService,
        IAiChatService chatService,
        MedConnectDbContext context,
        ILogger<PrescriptionScanController> logger,
        IPrescriptionVitalsPolicy vitalsPolicy)
    {
        _vitalsPolicy = vitalsPolicy;
        _prescriptionService = prescriptionService;
        _medicineService = medicineService;
        _chatService = chatService;
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Provider scans a prescription (pharmacy/lab)
    /// </summary>
    [HttpPost("provider-scan")]
    [ProducesResponseType(typeof(ScannedPrescriptionResponse), 200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> ProviderScan(
        [FromForm] string providerId,
        [FromForm] string patientPhone,
        [FromForm] string? patientName,
        [FromForm] string? doctorName,
        [FromForm] string? clinicName,
        [FromForm] string? medicineForWhom,
        IFormFile image)
    {
        try
        {
            if (image == null || image.Length == 0)
                return BadRequest(new { message = "No image provided" });

            if (string.IsNullOrEmpty(providerId))
                return BadRequest(new { message = "Provider ID is required" });

            if (string.IsNullOrEmpty(patientPhone))
                return BadRequest(new { message = "Patient phone is required" });

            // Parse providerId: could be numeric ID or provider code like "provider-mvp"
            int providerIdInt;
            if (!int.TryParse(providerId, out providerIdInt))
            {
                // Look up provider by code
                var provider = await _context.Providers
                    .FirstOrDefaultAsync(p => p.ProviderCode == providerId);
                
                if (provider == null)
                {
                    return BadRequest(new { message = $"Provider with code '{providerId}' not found" });
                }
                
                providerIdInt = provider.Id;
                _logger.LogInformation("Resolved provider code {ProviderCode} to ID {ProviderId}", 
                    providerId, providerIdInt);
            }

            _logger.LogInformation("Provider {ProviderId} scanning prescription for {PatientPhone}", 
                providerIdInt, patientPhone);

            // Read image bytes
            using var ms = new MemoryStream();
            await image.CopyToAsync(ms);
            var imageBytes = ms.ToArray();

            var result = await _prescriptionService.ProcessProviderScanAsync(
                providerIdInt,
                patientPhone,
                patientName,
                doctorName,
                clinicName,
                medicineForWhom,
                imageBytes,
                image.ContentType
            );

            return Ok(new
            {
                success = true,
                message = "Prescription scanned successfully",
                data = _vitalsPolicy.Apply(result, User)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing provider scan");
            return StatusCode(500, new { message = "Failed to process prescription scan", error = ex.Message });
        }
    }

    /// <summary>
    /// Pharmacist reviews a provider scan and saves the patient / doctor / clinic details
    /// (pre-filled from the image) — marks the provider prescription "Saved".
    /// </summary>
    [HttpPut("provider-scan/{id}/details")]
    [Authorize]
    [ProducesResponseType(typeof(ProviderPrescriptionDetailsDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> SaveProviderScanDetails(string id, [FromBody] SaveProviderPrescriptionDetailsRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.ProviderId))
                return BadRequest(new { message = "Provider ID is required" });

            int providerIdInt;
            if (!int.TryParse(request.ProviderId, out providerIdInt))
            {
                var provider = await _context.Providers.FirstOrDefaultAsync(p => p.ProviderCode == request.ProviderId);
                if (provider == null)
                    return BadRequest(new { message = $"Provider with code '{request.ProviderId}' not found" });
                providerIdInt = provider.Id;
            }

            var details = await _prescriptionService.SaveProviderPrescriptionDetailsAsync(id, providerIdInt, request);
            if (details == null)
                return NotFound(new { message = "Prescription not found for this provider" });

            return Ok(new { success = true, message = "Prescription saved", data = details });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving provider scan details for {Id}", id);
            return StatusCode(500, new { message = "Failed to save prescription details" });
        }
    }

    /// <summary>
    /// Patient scans their own prescription
    /// </summary>
    [HttpPost("patient-scan")]
    [Authorize]
    [ProducesResponseType(typeof(ScannedPrescriptionResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> PatientScan(
        [FromForm] long? doctorId,
        [FromForm] long? consultationId,
        IFormFile image)
    {
        try
        {
            if (image == null || image.Length == 0)
                return BadRequest(new { message = "No image provided" });

            // Get patient ID from JWT claims
            var patientIdClaim = User.FindFirst("patientId")?.Value;
            if (string.IsNullOrEmpty(patientIdClaim) || !long.TryParse(patientIdClaim, out var patientId))
                return Unauthorized(new { message = "Invalid patient token" });

            _logger.LogInformation("Patient {PatientId} scanning prescription", patientId);

            // Read image bytes
            using var ms = new MemoryStream();
            await image.CopyToAsync(ms);
            var imageBytes = ms.ToArray();

            var result = await _prescriptionService.ProcessPatientScanAsync(
                patientId,
                doctorId,
                consultationId,
                imageBytes,
                image.ContentType
            );

            return Ok(new
            {
                success = true,
                message = "Prescription scanned successfully",
                data = _vitalsPolicy.Apply(result, User)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing patient scan");
            return StatusCode(500, new { message = "Failed to process prescription scan", error = ex.Message });
        }
    }

    /// <summary>
    /// Get scanned prescription by ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ScannedPrescriptionResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetPrescription(string id)
    {
        try
        {
            var prescription = await _prescriptionService.GetPrescriptionByIdAsync(id);
            
            if (prescription == null)
                return NotFound(new { message = "Prescription not found" });

            return Ok(new
            {
                success = true,
                data = _vitalsPolicy.Apply(prescription, User)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching prescription {PrescriptionId}", id);
            return StatusCode(500, new { message = "Failed to fetch prescription" });
        }
    }

    /// <summary>
    /// All scans of the same prescription (rescans by the same provider for the same patient,
    /// visit date and doctor), newest first, each with read-quality markers. Includes this scan.
    /// </summary>
    [HttpGet("{id}/rescans")]
    [Authorize]
    [ProducesResponseType(typeof(List<ScanQualitySummaryDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetRescans(string id)
    {
        try
        {
            var scans = await _prescriptionService.GetRescansAsync(id);
            if (scans == null)
                return NotFound(new { message = "Prescription not found" });

            return Ok(new { success = true, count = scans.Count, data = scans });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching rescans of prescription {PrescriptionId}", id);
            return StatusCode(500, new { message = "Failed to fetch rescans" });
        }
    }

    /// <summary>
    /// Get scanned prescription by SQL Server prescription ID
    /// </summary>
    [HttpGet("sql/{prescriptionId:long}")]
    [ProducesResponseType(typeof(ScannedPrescriptionResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetPrescriptionBySqlId(long prescriptionId)
    {
        try
        {
            var prescription = await _prescriptionService.GetPrescriptionBySqlIdAsync(prescriptionId);
            
            if (prescription == null)
                return NotFound(new { message = "Prescription not found" });

            return Ok(new
            {
                success = true,
                data = _vitalsPolicy.Apply(prescription, User)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching prescription by SQL ID {PrescriptionId}", prescriptionId);
            return StatusCode(500, new { message = "Failed to fetch prescription" });
        }
    }

    /// <summary>
    /// Get patient's prescriptions
    /// </summary>
    [HttpGet("patient/{patientId}")]
    [Authorize]
    [ProducesResponseType(typeof(List<ScannedPrescriptionListItemDto>), 200)]
    public async Task<IActionResult> GetPatientPrescriptions(long patientId)
    {
        try
        {
            var prescriptions = await _prescriptionService.GetPatientPrescriptionsAsync(patientId);
            
            return Ok(new
            {
                success = true,
                count = prescriptions.Count,
                data = prescriptions
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching prescriptions for patient {PatientId}", patientId);
            return StatusCode(500, new { message = "Failed to fetch prescriptions" });
        }
    }

    /// <summary>
    /// Get provider's prescriptions (shared with them)
    /// </summary>
    [HttpGet("provider/{providerId}")]
    [ProducesResponseType(typeof(List<ProviderPrescriptionListDto>), 200)]
    public async Task<IActionResult> GetProviderPrescriptions(string providerId)
    {
        try
        {
            // Parse providerId: could be numeric ID or provider code
            int providerIdInt;
            if (!int.TryParse(providerId, out providerIdInt))
            {
                // Look up provider by code
                var provider = await _context.Providers
                    .FirstOrDefaultAsync(p => p.ProviderCode == providerId);
                
                if (provider == null)
                {
                    return BadRequest(new { message = $"Provider with code '{providerId}' not found" });
                }
                
                providerIdInt = provider.Id;
            }

            var prescriptions = await _prescriptionService.GetProviderPrescriptionsAsync(providerIdInt);
            
            return Ok(new
            {
                success = true,
                count = prescriptions.Count,
                data = prescriptions
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching prescriptions for provider {ProviderId}", providerId);
            return StatusCode(500, new { message = "Failed to fetch prescriptions" });
        }
    }

    /// <summary>
    /// Share prescription with providers
    /// </summary>
    [HttpPost("share")]
    [Authorize]
    [ProducesResponseType(typeof(ShareScannedPrescriptionResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> SharePrescription([FromBody] ShareScannedPrescriptionRequest request)
    {
        try
        {
            if (string.IsNullOrEmpty(request.PrescriptionId))
                return BadRequest(new { message = "Prescription ID is required" });

            if (request.ProviderIds == null || !request.ProviderIds.Any())
                return BadRequest(new { message = "At least one provider is required" });

            var result = await _prescriptionService.SharePrescriptionAsync(
                request.PrescriptionId,
                request.ProviderIds,
                request.Notes
            );

            return Ok(new
            {
                success = true,
                message = $"Prescription shared with {result.SharedWithCount} providers",
                data = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sharing prescription");
            return StatusCode(500, new { message = "Failed to share prescription", error = ex.Message });
        }
    }

    /// <summary>
    /// Update prescription status (fulfilled/cancelled)
    /// </summary>
    [HttpPut("status")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> UpdatePrescriptionStatus([FromBody] UpdatePrescriptionStatusRequest request)
    {
        try
        {
            var providerIdStr = User.FindFirst("providerId")?.Value;
            if (string.IsNullOrEmpty(providerIdStr))
                return BadRequest(new { message = "Provider ID not found in token" });

            // Parse providerId: could be numeric ID or provider code
            int providerIdInt;
            if (!int.TryParse(providerIdStr, out providerIdInt))
            {
                // Look up provider by code
                var provider = await _context.Providers
                    .FirstOrDefaultAsync(p => p.ProviderCode == providerIdStr);
                
                if (provider == null)
                {
                    return BadRequest(new { message = $"Provider with code '{providerIdStr}' not found" });
                }
                
                providerIdInt = provider.Id;
            }

            var success = await _prescriptionService.UpdatePrescriptionStatusAsync(
                request.PrescriptionId,
                providerIdInt,
                request.Status,
                request.Notes
            );

            if (!success)
                return NotFound(new { message = "Prescription not found or access denied" });

            return Ok(new
            {
                success = true,
                message = $"Prescription status updated to {request.Status}"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating prescription status");
            return StatusCode(500, new { message = "Failed to update prescription status" });
        }
    }

    /// <summary>
    /// Get medicine information
    /// </summary>
    [HttpGet("medicine/{medicineName}")]
    [ProducesResponseType(typeof(MedicineInfoResponse), 200)]
    public async Task<IActionResult> GetMedicineInfo(
        string medicineName, 
        [FromQuery] int? patientAge,
        [FromQuery] bool refresh = false)
    {
        try
        {
            _logger.LogInformation("Fetching medicine info for {MedicineName} (refresh: {Refresh})", 
                medicineName, refresh);

            var medicineInfo = await _medicineService.GetMedicineInformationAsync(medicineName, patientAge, refresh);

            return Ok(new
            {
                success = true,
                data = medicineInfo,
                cached = !refresh
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching medicine information");
            return StatusCode(500, new { message = "Failed to fetch medicine information" });
        }
    }

    /// <summary>
    /// Get enhanced medicine information with comprehensive pharmaceutical data
    /// </summary>
    [HttpGet("medicine/{medicineName}/enhanced")]
    [ProducesResponseType(typeof(EnhancedMedicineInfoResponse), 200)]
    public async Task<IActionResult> GetEnhancedMedicineInfo(
        string medicineName, 
        [FromQuery] int? patientAge,
        [FromQuery] bool refresh = false)
    {
        try
        {
            _logger.LogInformation("Fetching enhanced medicine info for {MedicineName} (refresh: {Refresh})", 
                medicineName, refresh);

            var medicineInfo = await _medicineService.GetEnhancedMedicineInformationAsync(medicineName, patientAge, refresh);

            return Ok(new
            {
                success = true,
                data = medicineInfo,
                disclaimer = "This information is for healthcare professional reference only. " +
                            "Verify all information before prescribing or dispensing. " +
                            "Prices are approximate and may vary by location and time.",
                cacheInfo = medicineInfo.CachedVersion.HasValue ? new
                {
                    version = medicineInfo.CachedVersion,
                    cachedAt = medicineInfo.CachedAt,
                    dataSource = medicineInfo.DataSource
                } : null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching enhanced medicine information");
            return StatusCode(500, new { message = "Failed to fetch enhanced medicine information" });
        }
    }

    /// <summary>
    /// Get version history for a medicine
    /// </summary>
    [HttpGet("medicine/{medicineName}/versions")]
    [ProducesResponseType(200)]
    public async Task<IActionResult> GetMedicineVersionHistory(string medicineName)
    {
        try
        {
            var versions = await _medicineService.GetMedicineVersionHistoryAsync(medicineName);

            return Ok(new
            {
                success = true,
                data = new
                {
                    medicine = medicineName,
                    totalVersions = versions.Count,
                    versions = versions.Select(v => new
                    {
                        id = v.Id,
                        version = v.Version,
                        createdAt = v.CreatedAt,
                        isCurrent = v.IsCurrent,
                        source = v.Source,
                        modelVersion = v.ModelVersion,
                        accessCount = v.AccessCount,
                        expiresAt = v.ExpiresAt,
                        isExpired = v.ExpiresAt < DateTime.UtcNow
                    })
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching version history");
            return StatusCode(500, new { message = "Failed to fetch version history" });
        }
    }

    /// <summary>
    /// Compare two versions of medicine data
    /// </summary>
    [HttpGet("medicine/compare")]
    [ProducesResponseType(200)]
    public async Task<IActionResult> CompareMedicineVersions(
        [FromQuery] string versionId1,
        [FromQuery] string versionId2)
    {
        try
        {
            var comparison = await _medicineService.CompareMedicineVersionsAsync(versionId1, versionId2);

            return Ok(new
            {
                success = true,
                data = comparison
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error comparing versions");
            return StatusCode(500, new { message = "Failed to compare versions" });
        }
    }

    /// <summary>
    /// AI chatbot for medicine queries
    /// </summary>
    [HttpPost("chat")]
    [ProducesResponseType(typeof(ChatResponse), 200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> Chat([FromBody] ChatRequest request)
    {
        try
        {
            if (string.IsNullOrEmpty(request.Message))
                return BadRequest(new { message = "Message is required" });

            var response = await _chatService.ChatAsync(
                request.UserId,
                request.Message,
                request.PrescriptionId,
                request.MedicineNames
            );

            return Ok(new
            {
                success = true,
                data = response
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing chat message");
            return StatusCode(500, new { message = "Failed to process chat message" });
        }
    }

    /// <summary>
    /// Get chat history
    /// </summary>
    [HttpGet("chat/history")]
    [ProducesResponseType(200)]
    public async Task<IActionResult> GetChatHistory([FromQuery] long userId, [FromQuery] string? prescriptionId)
    {
        try
        {
            var history = await _chatService.GetChatHistoryAsync(userId, prescriptionId);

            return Ok(new
            {
                success = true,
                count = history.Count,
                data = history
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching chat history");
            return StatusCode(500, new { message = "Failed to fetch chat history" });
        }
    }
}
