using MedConnect.API.Services;
using MedConnect.API.Data;
using MedConnect.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;

namespace MedConnect.API.Controllers;

[ApiController]
[Route("api/[controller]")]
//[Authorize] // Commented out for testing
public class OcrRefinementController : ControllerBase
{
    private readonly IGeminiOcrService _geminiOcrService;
    private readonly ICloudStorageService _cloudStorageService;
    private readonly IMongoCollection<OcrRefinement> _refinementsCollection;
    private readonly IMongoCollection<RegionExtraction> _regionExtractionsCollection;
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
        _regionExtractionsCollection = mongoDatabase.GetCollection<RegionExtraction>("region_extractions");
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
    /// Extract OCR data from a selected region of the image
    /// </summary>
    [HttpPost("extract-region")]
    [ProducesResponseType(typeof(RegionExtractionResponse), 200)]
    public async Task<IActionResult> ExtractRegion([FromBody] ExtractRegionRequest request)
    {
        try
        {
            _logger.LogInformation("Extracting region from consultation {ConsultationId}: ({X}, {Y}) {Width}x{Height}", 
                request.ConsultationId, request.Region.X, request.Region.Y, request.Region.Width, request.Region.Height);

            // Extract the image path from the GCS URL
            var uri = new Uri(request.ImageUrl);
            var imagePath = uri.AbsolutePath.TrimStart('/');
            
            if (imagePath.StartsWith("medconnect-images-dev/"))
            {
                imagePath = imagePath.Substring("medconnect-images-dev/".Length);
            }

            // Download the full image
            var imageBytes = await _cloudStorageService.DownloadImageByPathAsync(imagePath);
            
            if (imageBytes == null)
            {
                _logger.LogError("Failed to download image from GCS: {ImagePath}", imagePath);
                return StatusCode(500, new { error = "Failed to download image from storage" });
            }

            // Crop the image to the selected region using basic image processing
            byte[] croppedImageBytes;
            try
            {
                using var originalImage = SixLabors.ImageSharp.Image.Load(imageBytes);
                
                _logger.LogInformation("Original image size: {Width}x{Height}", originalImage.Width, originalImage.Height);
                _logger.LogInformation("Requested crop region FROM FLUTTER: ({X}, {Y}) {Width}x{Height}", 
                    request.Region.X, request.Region.Y, request.Region.Width, request.Region.Height);
                
                // Flutter sends coordinates relative to displayed image (maxHeight=400, BoxFit.contain)
                // Calculate the displayed image size
                const int maxDisplayHeight = 400;
                double displayScale = 1.0;
                int displayedWidth = originalImage.Width;
                int displayedHeight = originalImage.Height;
                
                if (originalImage.Height > maxDisplayHeight)
                {
                    displayScale = (double)maxDisplayHeight / originalImage.Height;
                    displayedWidth = (int)(originalImage.Width * displayScale);
                    displayedHeight = maxDisplayHeight;
                }
                
                _logger.LogInformation("Calculated displayed size: {DisplayWidth}x{DisplayHeight} (scale: {Scale:F3})", 
                    displayedWidth, displayedHeight, displayScale);
                
                // Scale coordinates from displayed size to original size
                var scaleFactor = 1.0 / displayScale;
                var x = (int)(request.Region.X * scaleFactor);
                var y = (int)(request.Region.Y * scaleFactor);
                var width = (int)(request.Region.Width * scaleFactor);
                var height = (int)(request.Region.Height * scaleFactor);
                
                // Ensure region is within image bounds
                x = Math.Max(0, Math.Min(x, originalImage.Width - 1));
                y = Math.Max(0, Math.Min(y, originalImage.Height - 1));
                width = Math.Max(1, Math.Min(width, originalImage.Width - x));
                height = Math.Max(1, Math.Min(height, originalImage.Height - y));

                _logger.LogInformation("Scaled crop region: ({X}, {Y}) {Width}x{Height}", x, y, width, height);

                var cropRectangle = new SixLabors.ImageSharp.Rectangle(x, y, width, height);
                originalImage.Mutate(img => img.Crop(cropRectangle));

                // Moderate upscaling for better OCR (not too aggressive)
                const int targetMinDimension = 600; // Single minimum for either dimension
                var needsUpscaling = originalImage.Width < targetMinDimension || originalImage.Height < targetMinDimension;
                
                if (needsUpscaling)
                {
                    // Use the smaller dimension to calculate scale
                    var minDim = Math.Min(originalImage.Width, originalImage.Height);
                    var scale = (double)targetMinDimension / minDim;
                    
                    // Cap maximum scale to avoid excessive blur
                    scale = Math.Min(scale, 3.0);
                    
                    var newWidth = (int)(originalImage.Width * scale);
                    var newHeight = (int)(originalImage.Height * scale);
                    
                    _logger.LogInformation("Upscaling from {OrigWidth}x{OrigHeight} to {NewWidth}x{NewHeight} (scale: {Scale:F2}x)", 
                        originalImage.Width, originalImage.Height, newWidth, newHeight, scale);
                    
                    // Use Lanczos3 resampler for high-quality upscaling
                    originalImage.Mutate(img => img.Resize(new SixLabors.ImageSharp.Processing.ResizeOptions
                    {
                        Size = new SixLabors.ImageSharp.Size(newWidth, newHeight),
                        Sampler = KnownResamplers.Lanczos3,
                        Mode = ResizeMode.Stretch
                    }));
                }
                
                // Light enhancement for better OCR (don't over-process)
                originalImage.Mutate(img => img
                    .GaussianSharpen(0.8f)  // Gentle sharpening
                    .Contrast(1.1f));       // Slight contrast boost

                using var ms = new MemoryStream();
                originalImage.SaveAsJpeg(ms, new SixLabors.ImageSharp.Formats.Jpeg.JpegEncoder { Quality = 95 });
                croppedImageBytes = ms.ToArray();

                // Save debug image to verify what's being sent to Vertex AI
                var debugPath = Path.Combine("logs", "region-extractions");
                Directory.CreateDirectory(debugPath);
                var debugFileName = $"region_{request.ConsultationId}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.jpg";
                var debugFullPath = Path.Combine(debugPath, debugFileName);
                await System.IO.File.WriteAllBytesAsync(debugFullPath, croppedImageBytes);
                _logger.LogInformation("💾 Saved processed region to: {DebugPath}", debugFullPath);

                _logger.LogInformation("Image cropped to region: {Width}x{Height} at ({X}, {Y}), final size: {FinalWidth}x{FinalHeight}, bytes: {ByteCount}", 
                    width, height, x, y, originalImage.Width, originalImage.Height, croppedImageBytes.Length);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to crop image");
                return StatusCode(500, new { error = "Failed to crop image", details = ex.Message });
            }

            // Extract data from the cropped region
            _logger.LogInformation("Sending {ByteCount} byte cropped image to Vertex AI gemini-2.5-flash for OCR", croppedImageBytes.Length);
            
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var result = await _geminiOcrService.ExtractConsultationDataAsync(
                croppedImageBytes, 
                "image/jpeg",
                model: "gemini-2.5-flash");
            stopwatch.Stop();

            _logger.LogInformation("Vertex AI returned result with confidence: {Confidence}, clinical_notes present: {HasNotes}", 
                result.OcrConfidence, 
                !string.IsNullOrEmpty(result.ClinicalNotes));
            
            if (string.IsNullOrEmpty(result.ClinicalNotes) && string.IsNullOrEmpty(result.ChiefComplaint))
            {
                _logger.LogWarning("⚠️ Vertex AI returned empty extraction for region. Result: {@Result}", result);
            }
            else
            {
                _logger.LogInformation("✅ Successfully extracted data: ChiefComplaint='{Complaint}', ClinicalNotes length={NotesLength}", 
                    result.ChiefComplaint ?? "null", 
                    result.ClinicalNotes?.Length ?? 0);
            }

            // Estimate token usage
            var estimatedInputTokens = 1500;
            var estimatedOutputTokens = 1000;

            // Save to MongoDB
            var extraction = new RegionExtraction
            {
                ConsultationId = request.ConsultationId,
                OriginalImageUrl = request.ImageUrl,
                Region = new BsonDocument
                {
                    { "x", request.Region.X },
                    { "y", request.Region.Y },
                    { "width", request.Region.Width },
                    { "height", request.Region.Height }
                },
                ExtractedData = BsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(result)),
                ModelUsed = "gemini-2.5-flash",
                ConfidenceScore = result.OcrConfidence ?? 0.0,
                TokenUsage = new BsonDocument
                {
                    { "inputTokens", estimatedInputTokens },
                    { "outputTokens", estimatedOutputTokens },
                    { "totalTokens", estimatedInputTokens + estimatedOutputTokens },
                    { "estimatedCostUSD", (double)CalculateCost(estimatedInputTokens, estimatedOutputTokens, isPro: false) }
                },
                ProcessingTimeMs = stopwatch.ElapsedMilliseconds,
                ExtractedBy = User?.Identity?.Name ?? "system",
                Notes = $"Region extraction: {request.Region.Width}x{request.Region.Height} at ({request.Region.X}, {request.Region.Y})",
                CreatedAt = DateTime.UtcNow
            };

            await _regionExtractionsCollection.InsertOneAsync(extraction);
            _logger.LogInformation("Saved region extraction to MongoDB with ID: {ExtractionId}", extraction.Id);

            return Ok(new RegionExtractionResponse
            {
                Success = true,
                ExtractedData = result,
                ProcessingTimeMs = stopwatch.ElapsedMilliseconds,
                Region = request.Region,
                Timestamp = DateTime.UtcNow,
                ExtractionId = extraction.Id
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting region for consultation {ConsultationId}", request.ConsultationId);
            return StatusCode(500, new { error = "Failed to extract region", details = ex.Message });
        }
    }

    /// <summary>
    /// Get region extraction history for a consultation
    /// </summary>
    [HttpGet("region-history/{consultationId}")]
    [ProducesResponseType(typeof(List<RegionExtractionHistoryItem>), 200)]
    public async Task<IActionResult> GetRegionExtractionHistory(long consultationId)
    {
        try
        {
            var extractions = await _regionExtractionsCollection
                .Find(r => r.ConsultationId == consultationId)
                .SortByDescending(r => r.CreatedAt)
                .ToListAsync();
            
            var history = extractions.Select(r => new RegionExtractionHistoryItem
            {
                Id = r.Id ?? string.Empty,
                Region = r.Region.ToDictionary(),
                ModelUsed = r.ModelUsed,
                ConfidenceScore = r.ConfidenceScore,
                ProcessingTimeMs = r.ProcessingTimeMs,
                ExtractedBy = r.ExtractedBy ?? "system",
                Notes = r.Notes,
                CreatedAt = r.CreatedAt,
                TokenUsage = r.TokenUsage.ToDictionary(),
                ExtractedData = System.Text.Json.JsonSerializer.Deserialize<object>(r.ExtractedData.ToJson())
            }).ToList();
            
            return Ok(history);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving region extraction history for consultation {ConsultationId}", consultationId);
            return StatusCode(500, new { error = "Failed to retrieve region extraction history" });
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

public class ExtractRegionRequest
{
    public long ConsultationId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public ImageRegion Region { get; set; } = new();
}

public class ImageRegion
{
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
}

public class RegionExtractionResponse
{
    public bool Success { get; set; }
    public object? ExtractedData { get; set; }
    public long ProcessingTimeMs { get; set; }
    public ImageRegion Region { get; set; } = new();
    public DateTime Timestamp { get; set; }
    public string? ExtractionId { get; set; }
}

public class RegionExtractionHistoryItem
{
    public string Id { get; set; } = string.Empty;
    public Dictionary<string, object>? Region { get; set; }
    public string ModelUsed { get; set; } = string.Empty;
    public double ConfidenceScore { get; set; }
    public long ProcessingTimeMs { get; set; }
    public string ExtractedBy { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public Dictionary<string, object>? TokenUsage { get; set; }
    public object? ExtractedData { get; set; }
}
