using MedConnect.API.DTOs;
using MedConnect.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using MedConnect.API.Data;
using Microsoft.EntityFrameworkCore;

namespace MedConnect.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Doctor")]
public class DiagnosisController : ControllerBase
{
    private readonly IDiagnosisService _diagnosisService;
    private readonly MedConnectDbContext _context;
    private readonly ILogger<DiagnosisController> _logger;

    public DiagnosisController(
        IDiagnosisService diagnosisService,
        MedConnectDbContext context,
        ILogger<DiagnosisController> logger)
    {
        _diagnosisService = diagnosisService;
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Get or create diagnosis session for a consultation (prevents duplicates)
    /// </summary>
    [HttpGet("sessions/by-consultation/{consultationId}")]
    [ProducesResponseType(typeof(DiagnosisSessionResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetDiagnosisSessionByConsultation(long consultationId)
    {
        try
        {
            var session = await _context.DiagnosisSessions
                .Include(s => s.Consultation)
                .FirstOrDefaultAsync(s => s.ConsultationId == consultationId);

            if (session == null)
            {
                return NotFound(new { error = "No diagnosis session found for this consultation" });
            }

            var response = new DiagnosisSessionResponse
            {
                Id = session.Id,
                ConsultationId = session.ConsultationId,
                MongoDocumentId = session.MongoDocumentId,
                CurrentVersion = session.CurrentVersion,
                Status = session.Status,
                IsHipaaCompliant = session.IsHipaaCompliant,
                CreatedAt = session.CreatedAt,
                UpdatedAt = session.UpdatedAt
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving diagnosis session for consultation {ConsultationId}", consultationId);
            return StatusCode(500, new { error = "Failed to retrieve diagnosis session" });
        }
    }

    /// <summary>
    /// Create a new diagnosis session for a consultation
    /// </summary>
    [HttpPost("sessions")]
    [ProducesResponseType(typeof(DiagnosisSessionResponse), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> CreateDiagnosisSession([FromBody] CreateDiagnosisSessionRequest request)
    {
        try
        {
            var userId = GetUserId();

            // Check if session already exists for this consultation
            var existingSession = await _context.DiagnosisSessions
                .FirstOrDefaultAsync(s => s.ConsultationId == request.ConsultationId);

            if (existingSession != null)
            {
                _logger.LogInformation("Diagnosis session already exists for consultation {ConsultationId}, returning existing session {SessionId}", 
                    request.ConsultationId, existingSession.Id);

                var existingResponse = new DiagnosisSessionResponse
                {
                    Id = existingSession.Id,
                    ConsultationId = existingSession.ConsultationId,
                    MongoDocumentId = existingSession.MongoDocumentId,
                    CurrentVersion = existingSession.CurrentVersion,
                    Status = existingSession.Status,
                    IsHipaaCompliant = existingSession.IsHipaaCompliant,
                    CreatedAt = existingSession.CreatedAt,
                    UpdatedAt = existingSession.UpdatedAt
                };

                return Ok(existingResponse); // Return 200 instead of 201 for existing
            }

            _logger.LogInformation("Creating new diagnosis session for consultation {ConsultationId} by user {UserId}", 
                request.ConsultationId, userId);

            var (session, document) = await _diagnosisService.CreateDiagnosisSessionAsync(
                request.ConsultationId, 
                userId);

            var response = new DiagnosisSessionResponse
            {
                Id = session.Id,
                ConsultationId = session.ConsultationId,
                MongoDocumentId = session.MongoDocumentId,
                CurrentVersion = session.CurrentVersion,
                Status = session.Status,
                IsHipaaCompliant = session.IsHipaaCompliant,
                CreatedAt = session.CreatedAt,
                UpdatedAt = session.UpdatedAt
            };

            return CreatedAtAction(nameof(GetDiagnosisSession), new { id = session.Id }, response);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Invalid operation creating diagnosis session");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating diagnosis session");
            return StatusCode(500, new { error = "Failed to create diagnosis session", details = ex.Message });
        }
    }

    /// <summary>
    /// Add a new diagnosis version with multiple images and AI suggestions
    /// </summary>
    [HttpPost("sessions/{sessionId}/versions")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(52428800)] // 50MB limit for multiple images
    [ProducesResponseType(typeof(DiagnosisVersionResponse), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> AddDiagnosisVersion(
        long sessionId,
        [FromForm] List<IFormFile> images,
        [FromForm] string? doctorNotes)
    {
        try
        {
            var userId = GetUserId();

            // Validate images
            if (images == null || !images.Any())
            {
                return BadRequest(new { error = "At least one image is required" });
            }

            if (images.Count > 10)
            {
                return BadRequest(new { error = "Maximum 10 images allowed per version" });
            }

            var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png", "image/webp" };
            var imageBytesList = new List<byte[]>();
            var contentTypes = new List<string>();

            foreach (var image in images)
            {
                // Validate content type
                if (!allowedTypes.Contains(image.ContentType.ToLower()))
                {
                    return BadRequest(new { error = $"Invalid image format for {image.FileName}. Allowed: JPEG, PNG, WebP" });
                }

                // Validate file size (max 10MB per image)
                if (image.Length > 10 * 1024 * 1024)
                {
                    return BadRequest(new { error = $"Image {image.FileName} exceeds 10MB limit" });
                }

                // Read image bytes
                using var ms = new MemoryStream();
                await image.CopyToAsync(ms);
                imageBytesList.Add(ms.ToArray());
                contentTypes.Add(image.ContentType);
            }

            _logger.LogInformation("Adding diagnosis version to session {SessionId} with {ImageCount} images", 
                sessionId, images.Count);

            var (version, document) = await _diagnosisService.AddDiagnosisVersionAsync(
                sessionId,
                imageBytesList,
                contentTypes,
                doctorNotes,
                userId);

            var response = new DiagnosisVersionResponse
            {
                Id = version.Id,
                DiagnosisSessionId = version.DiagnosisSessionId,
                VersionNumber = version.VersionNumber,
                MongoDocumentId = version.MongoDocumentId,
                DoctorNotes = version.DoctorNotes,
                ImageCount = version.ImageCount,
                AiModelUsed = version.AiModelUsed,
                AiConfidence = version.AiConfidence,
                CapturedImages = document.CapturedImages,
                ExtractedData = document.ExtractedData,
                AiSuggestions = document.AiSuggestions,
                CreatedAt = version.CreatedAt
            };

            return CreatedAtAction(
                nameof(GetDiagnosisVersion), 
                new { sessionId = sessionId, versionNumber = version.VersionNumber }, 
                response);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Invalid operation adding diagnosis version");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding diagnosis version to session {SessionId}", sessionId);
            return StatusCode(500, new { error = "Failed to add diagnosis version", details = ex.Message });
        }
    }

    /// <summary>
    /// Get diagnosis session by ID
    /// </summary>
    [HttpGet("sessions/{id}")]
    [ProducesResponseType(typeof(DiagnosisSessionResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetDiagnosisSession(long id)
    {
        try
        {
            var session = await _context.DiagnosisSessions
                .Include(s => s.Consultation)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (session == null)
            {
                return NotFound(new { error = "Diagnosis session not found" });
            }

            var response = new DiagnosisSessionResponse
            {
                Id = session.Id,
                ConsultationId = session.ConsultationId,
                MongoDocumentId = session.MongoDocumentId,
                CurrentVersion = session.CurrentVersion,
                Status = session.Status,
                IsHipaaCompliant = session.IsHipaaCompliant,
                CreatedAt = session.CreatedAt,
                UpdatedAt = session.UpdatedAt
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving diagnosis session {Id}", id);
            return StatusCode(500, new { error = "Failed to retrieve diagnosis session" });
        }
    }

    /// <summary>
    /// Get all versions for a diagnosis session
    /// </summary>
    [HttpGet("sessions/{sessionId}/versions")]
    [ProducesResponseType(typeof(List<DiagnosisVersionResponse>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetAllVersions(long sessionId)
    {
        try
        {
            var session = await _context.DiagnosisSessions.FindAsync(sessionId);
            if (session == null)
            {
                return NotFound(new { error = "Diagnosis session not found" });
            }

            var versionDocuments = await _diagnosisService.GetAllVersionsAsync(sessionId);
            var versions = await _context.DiagnosisVersions
                .Where(v => v.DiagnosisSessionId == sessionId)
                .OrderBy(v => v.VersionNumber)
                .ToListAsync();

            var responses = versions.Select(v =>
            {
                var doc = versionDocuments.FirstOrDefault(d => d.Id == v.MongoDocumentId);
                return new DiagnosisVersionResponse
                {
                    Id = v.Id,
                    DiagnosisSessionId = v.DiagnosisSessionId,
                    VersionNumber = v.VersionNumber,
                    MongoDocumentId = v.MongoDocumentId,
                    DoctorNotes = v.DoctorNotes,
                    ImageCount = v.ImageCount,
                    AiModelUsed = v.AiModelUsed,
                    AiConfidence = v.AiConfidence,
                    CapturedImages = doc?.CapturedImages ?? new List<Models.MongoDB.CapturedImageData>(),
                    ExtractedData = doc?.ExtractedData ?? new Models.MongoDB.ExtractedDiagnosisData(),
                    AiSuggestions = doc?.AiSuggestions,
                    CreatedAt = v.CreatedAt
                };
            }).ToList();

            return Ok(responses);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving versions for session {SessionId}", sessionId);
            return StatusCode(500, new { error = "Failed to retrieve diagnosis versions" });
        }
    }

    /// <summary>
    /// Get specific version by version number
    /// </summary>
    [HttpGet("sessions/{sessionId}/versions/{versionNumber}")]
    [ProducesResponseType(typeof(DiagnosisVersionResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetDiagnosisVersion(long sessionId, int versionNumber)
    {
        try
        {
            var version = await _context.DiagnosisVersions
                .FirstOrDefaultAsync(v => v.DiagnosisSessionId == sessionId && v.VersionNumber == versionNumber);

            if (version == null)
            {
                return NotFound(new { error = "Diagnosis version not found" });
            }

            var versionDocuments = await _diagnosisService.GetAllVersionsAsync(sessionId);
            var doc = versionDocuments.FirstOrDefault(d => d.Id == version.MongoDocumentId);

            var response = new DiagnosisVersionResponse
            {
                Id = version.Id,
                DiagnosisSessionId = version.DiagnosisSessionId,
                VersionNumber = version.VersionNumber,
                MongoDocumentId = version.MongoDocumentId,
                DoctorNotes = version.DoctorNotes,
                ImageCount = version.ImageCount,
                AiModelUsed = version.AiModelUsed,
                AiConfidence = version.AiConfidence,
                CapturedImages = doc?.CapturedImages ?? new List<Models.MongoDB.CapturedImageData>(),
                ExtractedData = doc?.ExtractedData ?? new Models.MongoDB.ExtractedDiagnosisData(),
                AiSuggestions = doc?.AiSuggestions,
                CreatedAt = version.CreatedAt
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving version {VersionNumber} for session {SessionId}", 
                versionNumber, sessionId);
            return StatusCode(500, new { error = "Failed to retrieve diagnosis version" });
        }
    }

    /// <summary>
    /// Complete/finalize a diagnosis session
    /// </summary>
    [HttpPost("sessions/{sessionId}/complete")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> CompleteDiagnosisSession(long sessionId)
    {
        try
        {
            var userId = GetUserId();
            var success = await _diagnosisService.CompleteDiagnosisSessionAsync(sessionId, userId);

            if (!success)
            {
                return NotFound(new { error = "Diagnosis session not found" });
            }

            return Ok(new { message = "Diagnosis session completed successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error completing diagnosis session {SessionId}", sessionId);
            return StatusCode(500, new { error = "Failed to complete diagnosis session" });
        }
    }

    /// <summary>
    /// Get all diagnosis sessions for a consultation
    /// </summary>
    [HttpGet("consultations/{consultationId}/sessions")]
    [ProducesResponseType(typeof(List<DiagnosisSessionResponse>), 200)]
    public async Task<IActionResult> GetConsultationDiagnosisSessions(long consultationId)
    {
        try
        {
            var sessions = await _context.DiagnosisSessions
                .Where(s => s.ConsultationId == consultationId)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            var responses = sessions.Select(s => new DiagnosisSessionResponse
            {
                Id = s.Id,
                ConsultationId = s.ConsultationId,
                MongoDocumentId = s.MongoDocumentId,
                CurrentVersion = s.CurrentVersion,
                Status = s.Status,
                IsHipaaCompliant = s.IsHipaaCompliant,
                CreatedAt = s.CreatedAt,
                UpdatedAt = s.UpdatedAt
            }).ToList();

            return Ok(responses);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving diagnosis sessions for consultation {ConsultationId}", consultationId);
            return StatusCode(500, new { error = "Failed to retrieve diagnosis sessions" });
        }
    }

    private long GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!long.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedAccessException("Invalid user token");
        }
        return userId;
    }
}
