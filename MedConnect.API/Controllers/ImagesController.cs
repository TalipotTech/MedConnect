using Microsoft.AspNetCore.Mvc;
using MedConnect.API.Services.Storage;

namespace MedConnect.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ImagesController : ControllerBase
{
    private readonly IFileStorage _storage;
    private readonly ILogger<ImagesController> _logger;

    public ImagesController(
        IFileStorage storage,
        ILogger<ImagesController> logger)
    {
        _storage = storage;
        _logger = logger;
    }

    /// <summary>
    /// Generic storage proxy — streams any stored object by its path
    /// (e.g. /api/images/file/prescriptions/abc.jpg). This is the URL shape
    /// IFileStorage.GetPublicOrProxyUrl returns; no public bucket is assumed.
    /// </summary>
    [HttpGet("file/{**path}")]
    public async Task<IActionResult> GetFile(string path)
    {
        try
        {
            var stream = await _storage.OpenReadAsync(path);
            if (stream == null)
            {
                return NotFound();
            }

            return File(stream, FileStorageDefaults.ContentTypeFor(path));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error streaming stored file: {Path}", path);
            return StatusCode(500, "Error retrieving file");
        }
    }

    // Legacy per-folder routes (pre-Phase-3 clients) — same proxy, fixed folder.

    [HttpGet("consultation/{imageId}")]
    public Task<IActionResult> GetConsultationImage(string imageId) => GetFile($"consultations/{imageId}");

    [HttpGet("prescription/{imageId}")]
    public Task<IActionResult> GetPrescriptionImage(string imageId) => GetFile($"prescriptions/{imageId}");

    [HttpGet("refinement/{imageId}")]
    public Task<IActionResult> GetRefinementImage(string imageId) => GetFile($"refinements/{imageId}");
}
