using Microsoft.AspNetCore.Mvc;
using MedConnect.API.Services;

namespace MedConnect.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ImagesController : ControllerBase
{
    private readonly ICloudStorageService _cloudStorageService;
    private readonly ILogger<ImagesController> _logger;

    public ImagesController(
        ICloudStorageService cloudStorageService,
        ILogger<ImagesController> logger)
    {
        _cloudStorageService = cloudStorageService;
        _logger = logger;
    }

    [HttpGet("consultation/{imageId}")]
    public async Task<IActionResult> GetConsultationImage(string imageId)
    {
        try
        {
            var imageUrl = $"https://storage.googleapis.com/medconnect-images-dev/consultations/{imageId}";
            var imageBytes = await _cloudStorageService.DownloadImageAsync(imageUrl);

            if (imageBytes == null)
            {
                return NotFound();
            }

            // Determine content type from extension
            var extension = Path.GetExtension(imageId).ToLower();
            var contentType = extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                _ => "application/octet-stream"
            };

            return File(imageBytes, contentType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving image: {ImageId}", imageId);
            return StatusCode(500, "Error retrieving image");
        }
    }

    [HttpGet("prescription/{imageId}")]
    public async Task<IActionResult> GetPrescriptionImage(string imageId)
    {
        try
        {
            var imageUrl = $"https://storage.googleapis.com/medconnect-images-dev/prescriptions/{imageId}";
            var imageBytes = await _cloudStorageService.DownloadImageAsync(imageUrl);

            if (imageBytes == null)
            {
                return NotFound();
            }

            // Determine content type from extension
            var extension = Path.GetExtension(imageId).ToLower();
            var contentType = extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                _ => "application/octet-stream"
            };

            return File(imageBytes, contentType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving prescription image: {ImageId}", imageId);
            return StatusCode(500, "Error retrieving prescription image");
        }
    }

    [HttpGet("refinement/{imageId}")]
    public async Task<IActionResult> GetRefinementImage(string imageId)
    {
        try
        {
            var imageUrl = $"https://storage.googleapis.com/medconnect-images-dev/refinements/{imageId}";
            var imageBytes = await _cloudStorageService.DownloadImageAsync(imageUrl);

            if (imageBytes == null)
            {
                return NotFound();
            }

            // Determine content type from extension
            var extension = Path.GetExtension(imageId).ToLower();
            var contentType = extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                _ => "application/octet-stream"
            };

            return File(imageBytes, contentType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving refinement image: {ImageId}", imageId);
            return StatusCode(500, "Error retrieving refinement image");
        }
    }
}
