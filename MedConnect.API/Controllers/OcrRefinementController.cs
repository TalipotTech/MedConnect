using MedConnect.API.Services;
using MedConnect.API.Data;
using MedConnect.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;

namespace MedConnect.API.Controllers;

[ApiController]
[Route("api/[controller]")]
//[Authorize] // Commented out for testing
public class OcrRefinementController : ControllerBase
{
    private readonly IGeminiOcrService _geminiOcrService;
    private readonly ICloudStorageService _cloudStorageService;
    private readonly IMongoCollection<OcrRefinement> _refinementsCollection;
    private readonly ILogger<OcrRefinementController> _logger;

    public OcrRefinementController(
        IGeminiOcrService geminiOcrService,
        ICloudStorageService cloudStorageService,
        IMongoDatabase mongoDatabase,
        ILogger<OcrRefinementController> logger)
    {
        _geminiOcrService = geminiOcrService;
        _cloudStorageService = cloudStorageService;
        _refinementsCollection = mongoDatabase.GetCollection<OcrRefinement>("ocr_refinements");
        _logger = logger;
    }

    /// <summary>
    /// Refine OCR extraction using Gemini Pro model
    /// </summary>
    [HttpPost("refine")]
    [ProducesResponseType(typeof(OcrRefinementResponse), 200)]
    public async Task<IActionResult> RefineWithPro([FromBody] RefineOcrRequest request)
    {
        try
        {
            _logger.LogInformation("Refining OCR with Gemini Pro for consultation {ConsultationId}", request.ConsultationId);

            // Extract the image path from the GCS URL
            var uri = new Uri(request.ImageUrl);
            var imagePath = uri.AbsolutePath.TrimStart('/');
            
            // Remove bucket name from path if present
            if (imagePath.StartsWith("medconnect-images-dev/"))
            {
                imagePath = imagePath.Substring("medconnect-images-dev/".Length);
            }

            _logger.LogInformation("Downloading image from GCS: {ImagePath}", imagePath);
            
            // Download the image from Google Cloud Storage using authenticated service
            var imageBytes = await _cloudStorageService.DownloadImageByPathAsync(imagePath);
            
            if (imageBytes == null)
            {
                _logger.LogError("Failed to download image from GCS: {ImagePath}", imagePath);
                return StatusCode(500, new { error = "Failed to download image from storage" });
            }

            // Process with Gemini Pro (force Pro model)
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var result = await _geminiOcrService.ExtractConsultationDataAsync(
                imageBytes, 
                "image/jpeg", 
                model: "gemini-2.5-pro");
            stopwatch.Stop();

            // Estimate token usage based on typical Pro model usage
            var estimatedInputTokens = 2000;
            var estimatedOutputTokens = 1500;
            
            // Save refinement to history (don't override original)
            var refinement = new OcrRefinement
            {
                ConsultationId = request.ConsultationId,
                OriginalImageUrl = request.ImageUrl,
                ModelUsed = "gemini-2.5-pro",
                RefinedData = BsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(result)),
                ConfidenceScore = result.OcrConfidence ?? 0.0,
                TokenUsage = new BsonDocument
                {
                    { "inputTokens", estimatedInputTokens },
                    { "outputTokens", estimatedOutputTokens },
                    { "totalTokens", estimatedInputTokens + estimatedOutputTokens },
                    { "estimatedCostUSD", (double)CalculateCost(estimatedInputTokens, estimatedOutputTokens, isPro: true) }
                },
                ProcessingTimeMs = stopwatch.ElapsedMilliseconds,
                RefinedBy = User?.Identity?.Name ?? "system",
                RefinementNotes = "Refined with Gemini Pro for improved accuracy",
                CreatedAt = DateTime.UtcNow
            };
            
            await _refinementsCollection.InsertOneAsync(refinement);
            _logger.LogInformation("Saved refinement to history with ID: {RefinementId}", refinement.Id);

            return Ok(new OcrRefinementResponse
            {
                Success = true,
                RefinedData = result,
                Model = "gemini-2.5-pro",
                TokenUsage = new TokenUsageInfo
                {
                    InputTokens = estimatedInputTokens,
                    OutputTokens = estimatedOutputTokens,
                    TotalTokens = estimatedInputTokens + estimatedOutputTokens,
                    EstimatedCostUSD = CalculateCost(estimatedInputTokens, estimatedOutputTokens, isPro: true)
                },
                ProcessingTimeMs = stopwatch.ElapsedMilliseconds,
                Timestamp = DateTime.UtcNow,
                RefinementId = refinement.Id
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error refining OCR for consultation {ConsultationId}", request.ConsultationId);
            return StatusCode(500, new { error = "Failed to refine OCR extraction", details = ex.Message });
        }
    }

    /// <summary>
    /// Get refinement history for a consultation
    /// </summary>
    [HttpGet("history/{consultationId}")]
    [ProducesResponseType(typeof(List<RefinementHistoryItem>), 200)]
    public async Task<IActionResult> GetRefinementHistory(long consultationId)
    {
        try
        {
            var refinements = await _refinementsCollection
                .Find(r => r.ConsultationId == consultationId)
                .SortByDescending(r => r.CreatedAt)
                .ToListAsync();
            
            var history = refinements.Select(r => new RefinementHistoryItem
            {
                Id = r.Id ?? string.Empty,
                ModelUsed = r.ModelUsed,
                ConfidenceScore = r.ConfidenceScore,
                ProcessingTimeMs = r.ProcessingTimeMs,
                RefinedBy = r.RefinedBy ?? "system",
                RefinementNotes = r.RefinementNotes,
                CreatedAt = r.CreatedAt,
                TokenUsage = r.TokenUsage.ToDictionary(),
                RefinedData = System.Text.Json.JsonSerializer.Deserialize<object>(r.RefinedData.ToJson())
            }).ToList();
            
            return Ok(history);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving refinement history for consultation {ConsultationId}", consultationId);
            return StatusCode(500, new { error = "Failed to retrieve refinement history" });
        }
    }
    
    /// <summary>
    /// Get token usage details for a consultation
    /// </summary>
    [HttpGet("usage/{consultationId}")]
    [ProducesResponseType(typeof(TokenUsageResponse), 200)]
    public IActionResult GetTokenUsage(long consultationId)
    {
        // This would query from MongoDB or a separate usage tracking table
        // For now, return estimated values based on typical usage
        return Ok(new TokenUsageResponse
        {
            ConsultationId = consultationId,
            Model = "gemini-2.5-flash",
            InputTokens = 2500,
            OutputTokens = 800,
            TotalTokens = 3300,
            EstimatedCostUSD = CalculateCost(2500, 800, isPro: false),
            ProcessedAt = DateTime.UtcNow
        });
    }

    private decimal CalculateCost(int inputTokens, int outputTokens, bool isPro)
    {
        // Vertex AI pricing (approximate as of 2024)
        // Flash: $0.0001875 per 1K input tokens, $0.00075 per 1K output tokens
        // Pro: $0.00125 per 1K input tokens, $0.005 per 1K output tokens
        
        decimal inputCostPer1K = isPro ? 0.00125m : 0.0001875m;
        decimal outputCostPer1K = isPro ? 0.005m : 0.00075m;

        decimal inputCost = (inputTokens / 1000m) * inputCostPer1K;
        decimal outputCost = (outputTokens / 1000m) * outputCostPer1K;

        return Math.Round(inputCost + outputCost, 6);
    }
}

public class RefineOcrRequest
{
    public long ConsultationId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
}

public class OcrRefinementResponse
{
    public bool Success { get; set; }
    public object? RefinedData { get; set; }
    public string Model { get; set; } = string.Empty;
    public TokenUsageInfo TokenUsage { get; set; } = new();
    public long ProcessingTimeMs { get; set; }
    public DateTime Timestamp { get; set; }
    public string? RefinementId { get; set; }
}

public class RefinementHistoryItem
{
    public string Id { get; set; } = string.Empty;
    public string ModelUsed { get; set; } = string.Empty;
    public double ConfidenceScore { get; set; }
    public long ProcessingTimeMs { get; set; }
    public string RefinedBy { get; set; } = string.Empty;
    public string? RefinementNotes { get; set; }
    public DateTime CreatedAt { get; set; }
    public Dictionary<string, object>? TokenUsage { get; set; }
    public object? RefinedData { get; set; }
}

public class TokenUsageInfo
{
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
    public int TotalTokens { get; set; }
    public decimal EstimatedCostUSD { get; set; }
}

public class TokenUsageResponse
{
    public long ConsultationId { get; set; }
    public string Model { get; set; } = string.Empty;
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
    public int TotalTokens { get; set; }
    public decimal EstimatedCostUSD { get; set; }
    public DateTime ProcessedAt { get; set; }
}
