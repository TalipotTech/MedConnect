using MedConnect.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MedConnect.API.Services.Storage;

namespace MedConnect.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OcrController : ControllerBase
{
    private readonly IGeminiOcrService _geminiOcrService;
    private readonly IFileStorage _cloudStorageService;
    private readonly IOcrCacheService _cacheService;
    private readonly IExportService _exportService;
    private readonly IModelSelectionService _modelSelectionService;
    private readonly ILogger<OcrController> _logger;
    
    public OcrController(
        IGeminiOcrService geminiOcrService,
        IFileStorage cloudStorageService,
        IOcrCacheService cacheService,
        IExportService exportService,
        IModelSelectionService modelSelectionService,
        ILogger<OcrController> logger)
    {
        _geminiOcrService = geminiOcrService;
        _cloudStorageService = cloudStorageService;
        _cacheService = cacheService;
        _exportService = exportService;
        _modelSelectionService = modelSelectionService;
        _logger = logger;
    }
    
    /// <summary>
    /// Extract structured data from consultation note image
    /// </summary>
    [HttpPost("consultation")]
    [Authorize(Roles = "Doctor,Admin")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(OcrResultResponse<ConsultationExtractedData>), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> ExtractConsultationData([FromForm] IFormFile image)
    {
        try
        {
            if (image == null || image.Length == 0)
            {
                return BadRequest(new { error = "No image file provided" });
            }
            
            // Validate file type (check both ContentType and file extension)
            var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png", "image/webp", "application/octet-stream" };
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var fileExtension = Path.GetExtension(image.FileName).ToLower();
            
            if (!allowedTypes.Contains(image.ContentType.ToLower()) && !allowedExtensions.Contains(fileExtension))
            {
                return BadRequest(new { error = "Invalid file type. Only JPEG, PNG, and WebP images are allowed." });
            }
            
            // Override content type based on file extension if needed
            var contentType = image.ContentType;
            if (contentType == "application/octet-stream" || string.IsNullOrEmpty(contentType))
            {
                contentType = fileExtension switch
                {
                    ".jpg" or ".jpeg" => "image/jpeg",
                    ".png" => "image/png",
                    ".webp" => "image/webp",
                    _ => "image/jpeg"
                };
            }
            
            // Validate file size (10MB max)
            if (image.Length > 10 * 1024 * 1024)
            {
                return BadRequest(new { error = "File size exceeds 10MB limit" });
            }
            
            _logger.LogInformation("Processing consultation note OCR for file: {FileName} ({Size} bytes)", 
                image.FileName, image.Length);
            
            // Read image bytes
            byte[] imageBytes;
            using (var ms = new MemoryStream())
            {
                await image.CopyToAsync(ms);
                imageBytes = ms.ToArray();
            }
            
            // Compute image hash for caching
            var imageHash = _cacheService.ComputeImageHash(imageBytes);
            _logger.LogInformation("Processing consultation image with hash: {Hash}", imageHash.Substring(0, 16));
            
            // Check cache first
            var cachedResult = await _cacheService.GetCachedResultAsync<OcrResultResponse<ConsultationExtractedData>>(imageHash);
            if (cachedResult != null)
            {
                _logger.LogInformation("Returning cached consultation result (saved processing time)");
                cachedResult.FromCache = true;
                return Ok(cachedResult);
            }
            
            // Upload to Cloud Storage (optional, for audit trail)
            string? imageUrl = null;
            try
            {
                imageUrl = await _cloudStorageService.UploadAsync(
                    imageBytes, 
                    contentType, 
                    "consultations");
                _logger.LogInformation("Image uploaded to: {ImageUrl}", imageUrl);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to upload image to Cloud Storage, continuing with OCR");
            }
            
            // Select optimal model based on image complexity
            var selectedModel = await _modelSelectionService.SelectOptimalModelAsync(imageBytes, "consultation");
            
            // Extract data using Gemini with selected model
            var extractedData = await _geminiOcrService.ExtractConsultationDataAsync(
                imageBytes,
                contentType,
                selectedModel);
            
            var response = new OcrResultResponse<ConsultationExtractedData>
            {
                Success = true,
                Data = extractedData,
                ImageUrl = imageUrl,
                ImageHash = imageHash,
                ProcessedAt = DateTime.UtcNow
            };
            
            // Cache the result for future requests
            await _cacheService.SetCachedResultAsync(imageHash, response);
            
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing consultation OCR");
            return StatusCode(500, new { error = "Failed to process image", details = ex.Message });
        }
    }
    
    /// <summary>
    /// Extract structured data from lab result image
    /// </summary>
    [HttpPost("lab-result")]
    [Authorize(Roles = "Doctor,Admin")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(OcrResultResponse<LabResultExtractedData>), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> ExtractLabResultData([FromForm] IFormFile image)
    {
        try
        {
            if (image == null || image.Length == 0)
            {
                return BadRequest(new { error = "No image file provided" });
            }
            
            var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png", "image/webp", "application/octet-stream" };
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var fileExtension = Path.GetExtension(image.FileName).ToLower();
            
            if (!allowedTypes.Contains(image.ContentType.ToLower()) && !allowedExtensions.Contains(fileExtension))
            {
                return BadRequest(new { error = "Invalid file type" });
            }
            
            var contentType = image.ContentType;
            if (contentType == "application/octet-stream" || string.IsNullOrEmpty(contentType))
            {
                contentType = fileExtension switch
                {
                    ".jpg" or ".jpeg" => "image/jpeg",
                    ".png" => "image/png",
                    ".webp" => "image/webp",
                    _ => "image/jpeg"
                };
            }
            
            if (image.Length > 10 * 1024 * 1024)
            {
                return BadRequest(new { error = "File size exceeds 10MB limit" });
            }
            
            _logger.LogInformation("Processing lab result OCR for file: {FileName}", image.FileName);
            
            byte[] imageBytes;
            using (var ms = new MemoryStream())
            {
                await image.CopyToAsync(ms);
                imageBytes = ms.ToArray();
            }
            
            // Compute image hash for caching
            var imageHash = _cacheService.ComputeImageHash(imageBytes);
            _logger.LogInformation("Processing lab result image with hash: {Hash}", imageHash.Substring(0, 16));
            
            // Check cache first
            var cachedResult = await _cacheService.GetCachedResultAsync<OcrResultResponse<LabResultExtractedData>>(imageHash);
            if (cachedResult != null)
            {
                _logger.LogInformation("Returning cached lab result (saved processing time)");
                cachedResult.FromCache = true;
                return Ok(cachedResult);
            }
            
            string? imageUrl = null;
            try
            {
                imageUrl = await _cloudStorageService.UploadAsync(
                    imageBytes, 
                    contentType, 
                    "lab-results");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to upload image to Cloud Storage");
            }
            
            // Select optimal model based on image complexity
            var selectedModel = await _modelSelectionService.SelectOptimalModelAsync(imageBytes, "lab-result");
            
            var extractedData = await _geminiOcrService.ExtractLabResultDataAsync(
                imageBytes, 
                contentType,
                selectedModel);
            
            var response = new OcrResultResponse<LabResultExtractedData>
            {
                Success = true,
                Data = extractedData,
                ImageUrl = imageUrl,
                ImageHash = imageHash,
                ProcessedAt = DateTime.UtcNow
            };
            
            // Cache the result
            await _cacheService.SetCachedResultAsync(imageHash, response);
            
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing lab result OCR");
            return StatusCode(500, new { error = "Failed to process image", details = ex.Message });
        }
    }
    
    /// <summary>
    /// Extract structured data from prescription image
    /// </summary>
    [HttpPost("prescription")]
    [Authorize(Roles = "Doctor,Admin,Pharmacy")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(OcrResultResponse<PrescriptionExtractedData>), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> ExtractPrescriptionData([FromForm] IFormFile image)
    {
        try
        {
            if (image == null || image.Length == 0)
            {
                return BadRequest(new { error = "No image file provided" });
            }
            
            var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png", "image/webp", "application/octet-stream" };
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var fileExtension = Path.GetExtension(image.FileName).ToLower();
            
            if (!allowedTypes.Contains(image.ContentType.ToLower()) && !allowedExtensions.Contains(fileExtension))
            {
                return BadRequest(new { error = "Invalid file type" });
            }
            
            var contentType = image.ContentType;
            if (contentType == "application/octet-stream" || string.IsNullOrEmpty(contentType))
            {
                contentType = fileExtension switch
                {
                    ".jpg" or ".jpeg" => "image/jpeg",
                    ".png" => "image/png",
                    ".webp" => "image/webp",
                    _ => "image/jpeg"
                };
            }
            
            if (image.Length > 10 * 1024 * 1024)
            {
                return BadRequest(new { error = "File size exceeds 10MB limit" });
            }
            
            _logger.LogInformation("Processing prescription OCR for file: {FileName}", image.FileName);
            
            byte[] imageBytes;
            using (var ms = new MemoryStream())
            {
                await image.CopyToAsync(ms);
                imageBytes = ms.ToArray();
            }
            
            // Compute image hash for caching
            var imageHash = _cacheService.ComputeImageHash(imageBytes);
            _logger.LogInformation("Processing prescription image with hash: {Hash}", imageHash.Substring(0, 16));
            
            // Check cache first
            var cachedResult = await _cacheService.GetCachedResultAsync<OcrResultResponse<PrescriptionExtractedData>>(imageHash);
            if (cachedResult != null)
            {
                _logger.LogInformation("Returning cached prescription result (saved processing time)");
                cachedResult.FromCache = true;
                return Ok(cachedResult);
            }
            
            string? imageUrl = null;
            try
            {
                imageUrl = await _cloudStorageService.UploadAsync(
                    imageBytes, 
                    contentType, 
                    "prescriptions");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to upload image to Cloud Storage");
            }
            
            // Select optimal model based on image complexity
            var selectedModel = await _modelSelectionService.SelectOptimalModelAsync(imageBytes, "prescription");
            
            var extractedData = await _geminiOcrService.ExtractPrescriptionDataAsync(
                imageBytes, 
                contentType,
                selectedModel);
            
            var response = new OcrResultResponse<PrescriptionExtractedData>
            {
                Success = true,
                Data = extractedData,
                ImageUrl = imageUrl,
                ImageHash = imageHash,
                ProcessedAt = DateTime.UtcNow
            };
            
            // Cache the result
            await _cacheService.SetCachedResultAsync(imageHash, response);
            
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing prescription OCR");
            return StatusCode(500, new { error = "Failed to process image", details = ex.Message });
        }
    }
    
    /// <summary>
    /// Batch process multiple consultation images in one request
    /// </summary>
    [HttpPost("batch/consultation")]
    [Authorize(Roles = "Doctor,Admin")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(BatchOcrResponse<ConsultationExtractedData>), 200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> BatchExtractConsultationData([FromForm] List<IFormFile> images)
    {
        if (images == null || images.Count == 0)
        {
            return BadRequest(new { error = "No images provided" });
        }
        
        if (images.Count > 10)
        {
            return BadRequest(new { error = "Maximum 10 images per batch request" });
        }
        
        _logger.LogInformation("Processing batch consultation OCR: {Count} images", images.Count);
        
        var tasks = images.Select(async (image, index) =>
        {
            try
            {
                if (image.Length > 10 * 1024 * 1024)
                {
                    return new OcrResultResponse<ConsultationExtractedData>
                    {
                        Success = false,
                        Data = null,
                        ProcessedAt = DateTime.UtcNow
                    };
                }
                
                byte[] imageBytes;
                using (var ms = new MemoryStream())
                {
                    await image.CopyToAsync(ms);
                    imageBytes = ms.ToArray();
                }
                
                var imageHash = _cacheService.ComputeImageHash(imageBytes);
                
                // Check cache
                var cachedResult = await _cacheService.GetCachedResultAsync<OcrResultResponse<ConsultationExtractedData>>(imageHash);
                if (cachedResult != null)
                {
                    _logger.LogInformation("Batch item {Index}: Cache HIT", index);
                    cachedResult.FromCache = true;
                    return cachedResult;
                }
                
                var contentType = image.ContentType == "application/octet-stream" 
                    ? "image/jpeg" 
                    : image.ContentType;
                
                // Select optimal model
                var selectedModel = await _modelSelectionService.SelectOptimalModelAsync(imageBytes, "consultation");
                
                var extractedData = await _geminiOcrService.ExtractConsultationDataAsync(imageBytes, contentType, selectedModel);
                
                var response = new OcrResultResponse<ConsultationExtractedData>
                {
                    Success = true,
                    Data = extractedData,
                    ImageHash = imageHash,
                    ProcessedAt = DateTime.UtcNow
                };
                
                await _cacheService.SetCachedResultAsync(imageHash, response);
                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Batch item {Index}: Processing failed", index);
                return new OcrResultResponse<ConsultationExtractedData>
                {
                    Success = false,
                    Data = null,
                    ProcessedAt = DateTime.UtcNow
                };
            }
        });
        
        var results = await Task.WhenAll(tasks);
        
        return Ok(new BatchOcrResponse<ConsultationExtractedData>
        {
            TotalImages = images.Count,
            SuccessCount = results.Count(r => r.Success),
            FailureCount = results.Count(r => !r.Success),
            CacheHits = results.Count(r => r.FromCache),
            Results = results.ToList(),
            ProcessedAt = DateTime.UtcNow
        });
    }
    
    /// <summary>
    /// Batch process multiple lab result images
    /// </summary>
    [HttpPost("batch/lab-result")]
    [Authorize(Roles = "Doctor,Admin")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(BatchOcrResponse<LabResultExtractedData>), 200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> BatchExtractLabResultData([FromForm] List<IFormFile> images)
    {
        if (images == null || images.Count == 0)
        {
            return BadRequest(new { error = "No images provided" });
        }
        
        if (images.Count > 10)
        {
            return BadRequest(new { error = "Maximum 10 images per batch request" });
        }
        
        _logger.LogInformation("Processing batch lab result OCR: {Count} images", images.Count);
        
        var tasks = images.Select(async (image, index) =>
        {
            try
            {
                if (image.Length > 10 * 1024 * 1024)
                {
                    return new OcrResultResponse<LabResultExtractedData>
                    {
                        Success = false,
                        Data = null,
                        ProcessedAt = DateTime.UtcNow
                    };
                }
                
                byte[] imageBytes;
                using (var ms = new MemoryStream())
                {
                    await image.CopyToAsync(ms);
                    imageBytes = ms.ToArray();
                }
                
                var imageHash = _cacheService.ComputeImageHash(imageBytes);
                
                var cachedResult = await _cacheService.GetCachedResultAsync<OcrResultResponse<LabResultExtractedData>>(imageHash);
                if (cachedResult != null)
                {
                    _logger.LogInformation("Batch item {Index}: Cache HIT", index);
                    cachedResult.FromCache = true;
                    return cachedResult;
                }
                
                var contentType = image.ContentType == "application/octet-stream" 
                    ? "image/jpeg" 
                    : image.ContentType;
                
                // Select optimal model
                var selectedModel = await _modelSelectionService.SelectOptimalModelAsync(imageBytes, "lab-result");
                
                var extractedData = await _geminiOcrService.ExtractLabResultDataAsync(imageBytes, contentType, selectedModel);
                
                var response = new OcrResultResponse<LabResultExtractedData>
                {
                    Success = true,
                    Data = extractedData,
                    ImageHash = imageHash,
                    ProcessedAt = DateTime.UtcNow
                };
                
                await _cacheService.SetCachedResultAsync(imageHash, response);
                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Batch item {Index}: Processing failed", index);
                return new OcrResultResponse<LabResultExtractedData>
                {
                    Success = false,
                    Data = null,
                    ProcessedAt = DateTime.UtcNow
                };
            }
        });
        
        var results = await Task.WhenAll(tasks);
        
        return Ok(new BatchOcrResponse<LabResultExtractedData>
        {
            TotalImages = images.Count,
            SuccessCount = results.Count(r => r.Success),
            FailureCount = results.Count(r => !r.Success),
            CacheHits = results.Count(r => r.FromCache),
            Results = results.ToList(),
            ProcessedAt = DateTime.UtcNow
        });
    }
    
    /// <summary>
    /// Batch process multiple prescription images
    /// </summary>
    [HttpPost("batch/prescription")]
    [Authorize(Roles = "Doctor,Admin,Pharmacy")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(BatchOcrResponse<PrescriptionExtractedData>), 200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> BatchExtractPrescriptionData([FromForm] List<IFormFile> images)
    {
        if (images == null || images.Count == 0)
        {
            return BadRequest(new { error = "No images provided" });
        }
        
        if (images.Count > 10)
        {
            return BadRequest(new { error = "Maximum 10 images per batch request" });
        }
        
        _logger.LogInformation("Processing batch prescription OCR: {Count} images", images.Count);
        
        var tasks = images.Select(async (image, index) =>
        {
            try
            {
                if (image.Length > 10 * 1024 * 1024)
                {
                    return new OcrResultResponse<PrescriptionExtractedData>
                    {
                        Success = false,
                        Data = null,
                        ProcessedAt = DateTime.UtcNow
                    };
                }
                
                byte[] imageBytes;
                using (var ms = new MemoryStream())
                {
                    await image.CopyToAsync(ms);
                    imageBytes = ms.ToArray();
                }
                
                var imageHash = _cacheService.ComputeImageHash(imageBytes);
                
                var cachedResult = await _cacheService.GetCachedResultAsync<OcrResultResponse<PrescriptionExtractedData>>(imageHash);
                if (cachedResult != null)
                {
                    _logger.LogInformation("Batch item {Index}: Cache HIT", index);
                    cachedResult.FromCache = true;
                    return cachedResult;
                }
                
                var contentType = image.ContentType == "application/octet-stream" 
                    ? "image/jpeg" 
                    : image.ContentType;
                
                // Select optimal model
                var selectedModel = await _modelSelectionService.SelectOptimalModelAsync(imageBytes, "prescription");
                
                var extractedData = await _geminiOcrService.ExtractPrescriptionDataAsync(imageBytes, contentType, selectedModel);
                
                var response = new OcrResultResponse<PrescriptionExtractedData>
                {
                    Success = true,
                    Data = extractedData,
                    ImageHash = imageHash,
                    ProcessedAt = DateTime.UtcNow
                };
                
                await _cacheService.SetCachedResultAsync(imageHash, response);
                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Batch item {Index}: Processing failed", index);
                return new OcrResultResponse<PrescriptionExtractedData>
                {
                    Success = false,
                    Data = null,
                    ProcessedAt = DateTime.UtcNow
                };
            }
        });
        
        var results = await Task.WhenAll(tasks);
        
        return Ok(new BatchOcrResponse<PrescriptionExtractedData>
        {
            TotalImages = images.Count,
            SuccessCount = results.Count(r => r.Success),
            FailureCount = results.Count(r => !r.Success),
            CacheHits = results.Count(r => r.FromCache),
            Results = results.ToList(),
            ProcessedAt = DateTime.UtcNow
        });
    }
    
    /// <summary>
    /// Export consultation result to PDF by image hash
    /// </summary>
    [HttpGet("export/consultation/{imageHash}/pdf")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> ExportConsultationToPdf(string imageHash)
    {
        try
        {
            var cachedResult = await _cacheService.GetCachedResultAsync<OcrResultResponse<ConsultationExtractedData>>(imageHash);
            if (cachedResult?.Data == null)
            {
                return NotFound(new { error = "OCR result not found. Please process the image first." });
            }
            
            var pdfBytes = await _exportService.ExportConsultationToPdfAsync(cachedResult.Data, cachedResult.ImageUrl);
            return File(pdfBytes, "text/html", $"consultation_{imageHash.Substring(0, 8)}.html");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting consultation to PDF");
            return StatusCode(500, new { error = "Export failed" });
        }
    }
    
    /// <summary>
    /// Export lab result to PDF by image hash
    /// </summary>
    [HttpGet("export/lab-result/{imageHash}/pdf")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> ExportLabResultToPdf(string imageHash)
    {
        try
        {
            var cachedResult = await _cacheService.GetCachedResultAsync<OcrResultResponse<LabResultExtractedData>>(imageHash);
            if (cachedResult?.Data == null)
            {
                return NotFound(new { error = "OCR result not found. Please process the image first." });
            }
            
            var pdfBytes = await _exportService.ExportLabResultToPdfAsync(cachedResult.Data, cachedResult.ImageUrl);
            return File(pdfBytes, "text/html", $"lab_result_{imageHash.Substring(0, 8)}.html");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting lab result to PDF");
            return StatusCode(500, new { error = "Export failed" });
        }
    }
    
    /// <summary>
    /// Export prescription to PDF by image hash
    /// </summary>
    [HttpGet("export/prescription/{imageHash}/pdf")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> ExportPrescriptionToPdf(string imageHash)
    {
        try
        {
            var cachedResult = await _cacheService.GetCachedResultAsync<OcrResultResponse<PrescriptionExtractedData>>(imageHash);
            if (cachedResult?.Data == null)
            {
                return NotFound(new { error = "OCR result not found. Please process the image first." });
            }
            
            var pdfBytes = await _exportService.ExportPrescriptionToPdfAsync(cachedResult.Data, cachedResult.ImageUrl);
            return File(pdfBytes, "text/html", $"prescription_{imageHash.Substring(0, 8)}.html");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting prescription to PDF");
            return StatusCode(500, new { error = "Export failed" });
        }
    }
    
    /// <summary>
    /// Export consultation result to HL7 FHIR format by image hash
    /// </summary>
    [HttpGet("export/consultation/{imageHash}/fhir")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> ExportConsultationToFhir(string imageHash)
    {
        try
        {
            var cachedResult = await _cacheService.GetCachedResultAsync<OcrResultResponse<ConsultationExtractedData>>(imageHash);
            if (cachedResult?.Data == null)
            {
                return NotFound(new { error = "OCR result not found. Please process the image first." });
            }
            
            var fhirJson = await _exportService.ExportConsultationToFhirAsync(cachedResult.Data);
            return Content(fhirJson, "application/fhir+json");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting consultation to FHIR");
            return StatusCode(500, new { error = "Export failed" });
        }
    }
    
    /// <summary>
    /// Export lab result to HL7 FHIR format by image hash
    /// </summary>
    [HttpGet("export/lab-result/{imageHash}/fhir")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> ExportLabResultToFhir(string imageHash)
    {
        try
        {
            var cachedResult = await _cacheService.GetCachedResultAsync<OcrResultResponse<LabResultExtractedData>>(imageHash);
            if (cachedResult?.Data == null)
            {
                return NotFound(new { error = "OCR result not found. Please process the image first." });
            }
            
            var fhirJson = await _exportService.ExportLabResultToFhirAsync(cachedResult.Data);
            return Content(fhirJson, "application/fhir+json");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting lab result to FHIR");
            return StatusCode(500, new { error = "Export failed" });
        }
    }
    
    /// <summary>
    /// Export prescription to HL7 FHIR format by image hash
    /// </summary>
    [HttpGet("export/prescription/{imageHash}/fhir")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> ExportPrescriptionToFhir(string imageHash)
    {
        try
        {
            var cachedResult = await _cacheService.GetCachedResultAsync<OcrResultResponse<PrescriptionExtractedData>>(imageHash);
            if (cachedResult?.Data == null)
            {
                return NotFound(new { error = "OCR result not found. Please process the image first." });
            }
            
            var fhirJson = await _exportService.ExportPrescriptionToFhirAsync(cachedResult.Data);
            return Content(fhirJson, "application/fhir+json");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting prescription to FHIR");
            return StatusCode(500, new { error = "Export failed" });
        }
    }
    
    /// <summary>
    /// Health check endpoint for OCR service
    /// </summary>
    [HttpGet("health")]
    [ProducesResponseType(200)]
    public IActionResult HealthCheck()
    {
        return Ok(new
        {
            status = "healthy",
            service = "Gemini OCR",
            timestamp = DateTime.UtcNow,
            features = new[]
            {
                "consultation_extraction",
                "lab_result_extraction",
                "prescription_extraction",
                "batch_processing",
                "response_caching",
                "pdf_export",
                "fhir_export"
            }
        });
    }
}

public class OcrResultResponse<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string? ImageUrl { get; set; }
    public string? ImageHash { get; set; }
    public bool FromCache { get; set; }
    public DateTime ProcessedAt { get; set; }
}

public class BatchOcrResponse<T>
{
    public int TotalImages { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public int CacheHits { get; set; }
    public List<OcrResultResponse<T>> Results { get; set; } = new();
    public DateTime ProcessedAt { get; set; }
}
