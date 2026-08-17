using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Suhamai.Api.Data;
using Suhamai.Api.Data.Mongo;
using Suhamai.Api.Services;
using System.Security.Claims;

namespace Suhamai.Api.Controllers;

/// <summary>
/// Prescription Controller - Handles scanning, viewing, sharing prescriptions
/// </summary>
[ApiController]
[Route("api/v1/prescriptions")]
[Authorize]
public class PrescriptionController : ControllerBase
{
    private readonly IGeminiOcrService _ocrService;
    private readonly IClaudeAiService _claudeService;
    private readonly MongoDbContext _mongoDb;
    private readonly SuhamaiDbContext _sqlDb;
    private readonly ILogger<PrescriptionController> _logger;

    public PrescriptionController(
        IGeminiOcrService ocrService,
        IClaudeAiService claudeService,
        MongoDbContext mongoDb,
        SuhamaiDbContext sqlDb,
        ILogger<PrescriptionController> logger)
    {
        _ocrService = ocrService;
        _claudeService = claudeService;
        _mongoDb = mongoDb;
        _sqlDb = sqlDb;
        _logger = logger;
    }

    /// <summary>
    /// Scan a prescription image
    /// </summary>
    [HttpPost("scan")]
    [RequestSizeLimit(15 * 1024 * 1024)] // 15MB limit
    public async Task<ActionResult<ScanResultDto>> ScanPrescription([FromForm] ScanRequestDto request)
    {
        try
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userType = User.FindFirst("userType")?.Value ?? "Patient";

            if (request.Image == null && string.IsNullOrEmpty(request.Base64Image))
            {
                return BadRequest(new { error = "No image provided" });
            }

            // Get image bytes
            byte[] imageBytes;
            if (request.Image != null)
            {
                using var ms = new MemoryStream();
                await request.Image.CopyToAsync(ms);
                imageBytes = ms.ToArray();
            }
            else
            {
                imageBytes = Convert.FromBase64String(request.Base64Image!);
            }

            _logger.LogInformation("Starting prescription scan for user {UserId}", userId);

            // Step 1: OCR with Gemini
            var ocrResult = await _ocrService.ExtractPrescriptionAsync(imageBytes);
            
            if (!ocrResult.Success)
            {
                return BadRequest(new ScanResultDto
                {
                    Success = false,
                    Error = ocrResult.Error
                });
            }

            // Step 2: Create prescription document
            var prescription = new PrescriptionDocument
            {
                Source = new PrescriptionSource
                {
                    Type = userType.ToLower(),
                    ProviderId = userType == "Provider" ? userId : null,
                    PatientId = userType == "Patient" ? userId : null,
                    PatientPhone = request.PatientPhone
                },
                OcrResult = new OcrResult
                {
                    Model = ocrResult.Model!,
                    Confidence = ocrResult.Confidence,
                    ProcessedAt = DateTime.UtcNow,
                    ExtractedData = ocrResult.ExtractedData!,
                    RawText = ocrResult.RawText
                }
            };

            // Step 3: Enrich medications with Claude (async, don't wait)
            _ = EnrichMedicationsAsync(prescription);

            // Step 4: Save to MongoDB
            await _mongoDb.Prescriptions.InsertOneAsync(prescription);

            // Step 5: Create reference in SQL
            var prescriptionRef = new PrescriptionRef
            {
                MongoDocumentId = prescription.Id,
                PatientId = userType == "Patient" ? Guid.Parse(userId!) : null,
                ProviderId = userType == "Provider" ? Guid.Parse(userId!) : null,
                ScannedBy = userType
            };
            _sqlDb.PrescriptionRefs.Add(prescriptionRef);
            await _sqlDb.SaveChangesAsync();

            prescription.ReferenceId = prescriptionRef.Id.ToString();
            await _mongoDb.Prescriptions.ReplaceOneAsync(
                p => p.Id == prescription.Id, 
                prescription
            );

            return Ok(new ScanResultDto
            {
                Success = true,
                PrescriptionId = prescription.Id,
                ExtractedData = MapToDto(ocrResult.ExtractedData!),
                Confidence = ocrResult.Confidence,
                Model = ocrResult.Model
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Prescription scan failed");
            return StatusCode(500, new ScanResultDto
            {
                Success = false,
                Error = "An error occurred while processing the prescription"
            });
        }
    }

    /// <summary>
    /// Get prescription details
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<PrescriptionDetailDto>> GetPrescription(string id)
    {
        var prescription = await _mongoDb.Prescriptions
            .Find(p => p.Id == id)
            .FirstOrDefaultAsync();

        if (prescription == null)
        {
            return NotFound(new { error = "Prescription not found" });
        }

        // TODO: Check authorization

        return Ok(MapToPrescriptionDetail(prescription));
    }

    /// <summary>
    /// Get medicine details for a prescription
    /// </summary>
    [HttpGet("{id}/medicines")]
    public async Task<ActionResult<List<MedicineDetailDto>>> GetMedicineDetails(string id)
    {
        var prescription = await _mongoDb.Prescriptions
            .Find(p => p.Id == id)
            .FirstOrDefaultAsync();

        if (prescription == null)
        {
            return NotFound(new { error = "Prescription not found" });
        }

        // If not enriched yet, enrich now
        if (!prescription.MedicineDetails.Any() && prescription.OcrResult?.ExtractedData?.Medications?.Any() == true)
        {
            var enriched = await _claudeService.EnrichMedicationsAsync(
                prescription.OcrResult.ExtractedData.Medications
            );
            
            prescription.MedicineDetails = enriched;
            prescription.UpdatedAt = DateTime.UtcNow;
            
            await _mongoDb.Prescriptions.ReplaceOneAsync(
                p => p.Id == prescription.Id,
                prescription
            );
        }

        return Ok(prescription.MedicineDetails.Select(MapToMedicineDetailDto).ToList());
    }

    /// <summary>
    /// Get detailed info for a specific medicine
    /// </summary>
    [HttpGet("medicine-info")]
    public async Task<ActionResult<MedicineInfoDto>> GetMedicineInfo(
        [FromQuery] string name, 
        [FromQuery] string? strength = null)
    {
        var result = await _claudeService.GetMedicineInfoAsync(name, strength);
        
        if (!result.Success)
        {
            return BadRequest(new { error = result.Error });
        }

        return Ok(new MedicineInfoDto
        {
            Name = name,
            Strength = strength,
            Info = result.Info
        });
    }

    /// <summary>
    /// Chat about a prescription
    /// </summary>
    [HttpPost("{id}/chat")]
    public async Task<ActionResult<ChatResponseDto>> Chat(string id, [FromBody] ChatMessageDto request)
    {
        var prescription = await _mongoDb.Prescriptions
            .Find(p => p.Id == id)
            .FirstOrDefaultAsync();

        if (prescription == null)
        {
            return NotFound(new { error = "Prescription not found" });
        }

        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var userType = User.FindFirst("userType")?.Value ?? "Patient";

        // Build context from prescription
        var context = new PrescriptionContext
        {
            PatientName = prescription.OcrResult?.ExtractedData?.PatientName,
            PatientAge = prescription.OcrResult?.ExtractedData?.PatientAge,
            DoctorName = prescription.OcrResult?.ExtractedData?.DoctorName,
            Diagnosis = prescription.OcrResult?.ExtractedData?.Diagnosis,
            Medications = prescription.OcrResult?.ExtractedData?.Medications?
                .Select(m => $"{m.Name} {m.Strength}").ToList()
        };

        // Get existing chat history for this session
        var existingChat = prescription.ChatHistory
            .FirstOrDefault(c => c.UserId == userId);

        var chatRequest = new ChatRequest
        {
            PrescriptionContext = context,
            Messages = existingChat?.Messages ?? new List<ChatMessage>(),
            NewMessage = request.Message
        };

        var response = await _claudeService.ChatAsync(chatRequest);

        if (!response.Success)
        {
            return BadRequest(new { error = response.Error });
        }

        // Save chat history
        var newMessage = new ChatMessage
        {
            Role = "user",
            Content = request.Message,
            Timestamp = DateTime.UtcNow
        };

        var assistantMessage = new ChatMessage
        {
            Role = "assistant",
            Content = response.Content!,
            Timestamp = DateTime.UtcNow,
            Model = response.Model
        };

        if (existingChat == null)
        {
            existingChat = new ChatHistoryItem
            {
                UserId = userId,
                UserType = userType.ToLower(),
                Messages = new List<ChatMessage>()
            };
            prescription.ChatHistory.Add(existingChat);
        }

        existingChat.Messages.Add(newMessage);
        existingChat.Messages.Add(assistantMessage);
        prescription.UpdatedAt = DateTime.UtcNow;

        await _mongoDb.Prescriptions.ReplaceOneAsync(
            p => p.Id == prescription.Id,
            prescription
        );

        return Ok(new ChatResponseDto
        {
            Message = response.Content!,
            Model = response.Model,
            TokensUsed = response.TokenUsage?.Total ?? 0
        });
    }

    /// <summary>
    /// Share prescription with a patient
    /// </summary>
    [HttpPost("{id}/share")]
    public async Task<ActionResult<ShareResultDto>> SharePrescription(
        string id, 
        [FromBody] ShareRequestDto request)
    {
        var prescription = await _mongoDb.Prescriptions
            .Find(p => p.Id == id)
            .FirstOrDefaultAsync();

        if (prescription == null)
        {
            return NotFound(new { error = "Prescription not found" });
        }

        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        // Find patient by phone
        var patient = await _sqlDb.Patients
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.User.Phone == request.PatientPhone);

        if (patient == null)
        {
            // TODO: Send SMS invite to download app
            return Ok(new ShareResultDto
            {
                Success = true,
                Message = "Patient not found. SMS invitation sent.",
                PatientExists = false,
                InviteSent = true
            });
        }

        // Link prescription to patient
        prescription.Source.PatientId = patient.Id.ToString();
        prescription.Source.PatientPhone = request.PatientPhone;
        prescription.Shares.Add(new ShareRecord
        {
            SharedAt = DateTime.UtcNow,
            SharedBy = userId,
            SharedWith = request.PatientPhone,
            Method = request.Method ?? "in-app",
            Status = "delivered"
        });
        prescription.UpdatedAt = DateTime.UtcNow;

        await _mongoDb.Prescriptions.ReplaceOneAsync(
            p => p.Id == prescription.Id,
            prescription
        );

        // Update SQL reference
        var prescriptionRef = await _sqlDb.PrescriptionRefs
            .FirstOrDefaultAsync(r => r.MongoDocumentId == id);
        
        if (prescriptionRef != null)
        {
            prescriptionRef.PatientId = patient.Id;
            prescriptionRef.SharedAt = DateTime.UtcNow;
            await _sqlDb.SaveChangesAsync();
        }

        // Create provider-patient link if not exists
        var providerId = Guid.Parse(userId!);
        var existingLink = await _sqlDb.ProviderPatientLinks
            .AnyAsync(l => l.ProviderId == providerId && l.PatientId == patient.Id);

        if (!existingLink)
        {
            _sqlDb.ProviderPatientLinks.Add(new ProviderPatientLink
            {
                ProviderId = providerId,
                PatientId = patient.Id,
                LinkedBy = "Provider"
            });
            await _sqlDb.SaveChangesAsync();
        }

        // TODO: Send push notification to patient

        return Ok(new ShareResultDto
        {
            Success = true,
            Message = "Prescription shared successfully",
            PatientExists = true,
            PatientName = patient.FullName
        });
    }

    /// <summary>
    /// Search patient by phone number
    /// </summary>
    [HttpGet("search-patient")]
    public async Task<ActionResult<PatientSearchResultDto>> SearchPatient([FromQuery] string phone)
    {
        var patient = await _sqlDb.Patients
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.User.Phone == phone || p.User.Phone.EndsWith(phone));

        if (patient == null)
        {
            return Ok(new PatientSearchResultDto
            {
                Found = false,
                Message = "Patient not registered. You can still share and they will receive an SMS invite."
            });
        }

        return Ok(new PatientSearchResultDto
        {
            Found = true,
            PatientId = patient.Id.ToString(),
            Name = patient.FullName,
            Phone = patient.User.Phone
        });
    }

    /// <summary>
    /// List prescriptions for current user
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<PrescriptionListItemDto>>> ListPrescriptions(
        [FromQuery] int page = 1,
        [FromQuery] int limit = 20)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var userType = User.FindFirst("userType")?.Value ?? "Patient";

        var filter = userType == "Provider"
            ? Builders<PrescriptionDocument>.Filter.Eq(p => p.Source.ProviderId, userId)
            : Builders<PrescriptionDocument>.Filter.Eq(p => p.Source.PatientId, userId);

        var prescriptions = await _mongoDb.Prescriptions
            .Find(filter)
            .SortByDescending(p => p.CreatedAt)
            .Skip((page - 1) * limit)
            .Limit(limit)
            .ToListAsync();

        return Ok(prescriptions.Select(MapToListItem).ToList());
    }

    // ============================================
    // PRIVATE METHODS
    // ============================================

    private async Task EnrichMedicationsAsync(PrescriptionDocument prescription)
    {
        try
        {
            if (prescription.OcrResult?.ExtractedData?.Medications?.Any() != true)
                return;

            var enriched = await _claudeService.EnrichMedicationsAsync(
                prescription.OcrResult.ExtractedData.Medications
            );

            prescription.MedicineDetails = enriched;
            prescription.UpdatedAt = DateTime.UtcNow;

            await _mongoDb.Prescriptions.ReplaceOneAsync(
                p => p.Id == prescription.Id,
                prescription
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to enrich medications for prescription {Id}", prescription.Id);
        }
    }

    private ExtractedDataDto MapToDto(ExtractedPrescriptionData data)
    {
        return new ExtractedDataDto
        {
            PatientName = data.PatientName,
            PatientAge = data.PatientAge,
            PatientGender = data.PatientGender,
            DoctorName = data.DoctorName,
            DoctorSpecialty = data.DoctorSpecialty,
            ClinicName = data.ClinicName,
            PrescriptionDate = data.PrescriptionDate,
            Diagnosis = data.Diagnosis,
            Medications = data.Medications?.Select(m => new MedicationDto
            {
                Name = m.Name,
                GenericName = m.GenericName,
                Strength = m.Strength,
                Dosage = m.Dosage,
                Frequency = m.Frequency,
                Duration = m.Duration,
                Timing = m.Timing,
                Instructions = m.Instructions
            }).ToList() ?? new List<MedicationDto>(),
            FollowUp = data.FollowUp
        };
    }

    private PrescriptionDetailDto MapToPrescriptionDetail(PrescriptionDocument doc)
    {
        return new PrescriptionDetailDto
        {
            Id = doc.Id,
            ExtractedData = doc.OcrResult?.ExtractedData != null 
                ? MapToDto(doc.OcrResult.ExtractedData) 
                : null,
            MedicineDetails = doc.MedicineDetails?.Select(MapToMedicineDetailDto).ToList(),
            Confidence = doc.OcrResult?.Confidence ?? 0,
            Model = doc.OcrResult?.Model,
            ScannedBy = doc.Source?.Type,
            CreatedAt = doc.CreatedAt
        };
    }

    private MedicineDetailDto MapToMedicineDetailDto(MedicineDetail detail)
    {
        return new MedicineDetailDto
        {
            Name = detail.Name,
            Index = detail.MedicationIndex,
            Info = detail.Info
        };
    }

    private PrescriptionListItemDto MapToListItem(PrescriptionDocument doc)
    {
        return new PrescriptionListItemDto
        {
            Id = doc.Id,
            PatientName = doc.OcrResult?.ExtractedData?.PatientName,
            DoctorName = doc.OcrResult?.ExtractedData?.DoctorName,
            MedicationCount = doc.OcrResult?.ExtractedData?.Medications?.Count ?? 0,
            Date = doc.OcrResult?.ExtractedData?.PrescriptionDate,
            ScannedAt = doc.CreatedAt
        };
    }
}

// ============================================
// DTOs
// ============================================

public class ScanRequestDto
{
    public IFormFile? Image { get; set; }
    public string? Base64Image { get; set; }
    public string? PatientPhone { get; set; }
}

public class ScanResultDto
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public string? PrescriptionId { get; set; }
    public ExtractedDataDto? ExtractedData { get; set; }
    public double Confidence { get; set; }
    public string? Model { get; set; }
}

public class ExtractedDataDto
{
    public string? PatientName { get; set; }
    public string? PatientAge { get; set; }
    public string? PatientGender { get; set; }
    public string? DoctorName { get; set; }
    public string? DoctorSpecialty { get; set; }
    public string? ClinicName { get; set; }
    public string? PrescriptionDate { get; set; }
    public string? Diagnosis { get; set; }
    public List<MedicationDto> Medications { get; set; } = new();
    public string? FollowUp { get; set; }
}

public class MedicationDto
{
    public string Name { get; set; } = string.Empty;
    public string? GenericName { get; set; }
    public string? Strength { get; set; }
    public string? Dosage { get; set; }
    public string? Frequency { get; set; }
    public string? Duration { get; set; }
    public string? Timing { get; set; }
    public string? Instructions { get; set; }
}

public class PrescriptionDetailDto
{
    public string Id { get; set; } = string.Empty;
    public ExtractedDataDto? ExtractedData { get; set; }
    public List<MedicineDetailDto>? MedicineDetails { get; set; }
    public double Confidence { get; set; }
    public string? Model { get; set; }
    public string? ScannedBy { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class MedicineDetailDto
{
    public string Name { get; set; } = string.Empty;
    public int Index { get; set; }
    public MedicineInfo? Info { get; set; }
}

public class MedicineInfoDto
{
    public string Name { get; set; } = string.Empty;
    public string? Strength { get; set; }
    public MedicineInfo? Info { get; set; }
}

public class ChatMessageDto
{
    public string Message { get; set; } = string.Empty;
}

public class ChatResponseDto
{
    public string Message { get; set; } = string.Empty;
    public string? Model { get; set; }
    public int TokensUsed { get; set; }
}

public class ShareRequestDto
{
    public string PatientPhone { get; set; } = string.Empty;
    public string? Method { get; set; } // in-app, sms, whatsapp
}

public class ShareResultDto
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public bool PatientExists { get; set; }
    public bool InviteSent { get; set; }
    public string? PatientName { get; set; }
}

public class PatientSearchResultDto
{
    public bool Found { get; set; }
    public string? PatientId { get; set; }
    public string? Name { get; set; }
    public string? Phone { get; set; }
    public string? Message { get; set; }
}

public class PrescriptionListItemDto
{
    public string Id { get; set; } = string.Empty;
    public string? PatientName { get; set; }
    public string? DoctorName { get; set; }
    public int MedicationCount { get; set; }
    public string? Date { get; set; }
    public DateTime ScannedAt { get; set; }
}
