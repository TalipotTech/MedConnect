using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MedConnect.API.Services;
using MedConnect.API.DTOs;
using MedConnect.API.Models;

namespace MedConnect.API.Controllers;

/// <summary>
/// AI Model Configuration Controller
/// Provides endpoints for model selection and configuration
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AiModelsController : ControllerBase
{
    private readonly IAiModelConfigService _modelConfigService;
    private readonly IMedicineInfoService _medicineInfoService;
    private readonly ILogger<AiModelsController> _logger;

    public AiModelsController(
        IAiModelConfigService modelConfigService,
        IMedicineInfoService medicineInfoService,
        ILogger<AiModelsController> logger)
    {
        _modelConfigService = modelConfigService;
        _medicineInfoService = medicineInfoService;
        _logger = logger;
    }

    /// <summary>
    /// Get list of available AI models
    /// </summary>
    [HttpGet("available")]
    [ProducesResponseType(typeof(List<ModelConfigDto>), 200)]
    public ActionResult<List<ModelConfigDto>> GetAvailableModels()
    {
        try
        {
            var models = _modelConfigService.GetAvailableModels();
            return Ok(models);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting available models");
            return StatusCode(500, new { error = "Failed to get available models", details = ex.Message });
        }
    }

    /// <summary>
    /// Get enhanced medicine information using specific AI model
    /// </summary>
    /// <param name="medicineName">Name of the medicine</param>
    /// <param name="model">AI model to use (haiku/sonnet/opus/gemini-flash/gemini-pro)</param>
    /// <param name="patientAge">Optional patient age for age-specific dosing</param>
    /// <param name="forceRefresh">Force refresh from AI instead of using cache</param>
    [HttpGet("medicine/{medicineName}")]
    [ProducesResponseType(typeof(Dictionary<string, object>), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<Dictionary<string, object>>> GetMedicineInfo(
        string medicineName,
        [FromQuery] string? model = null,
        [FromQuery] int? patientAge = null,
        [FromQuery] bool forceRefresh = false)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(medicineName))
            {
                return BadRequest(new { error = "Medicine name is required" });
            }

            // Parse model type
            AiModelType? modelType = null;
            if (!string.IsNullOrEmpty(model))
            {
                modelType = model.ToLower() switch
                {
                    "haiku" or "claude-haiku" => AiModelType.ClaudeHaiku,
                    "sonnet" or "claude-sonnet" => AiModelType.ClaudeSonnet,
                    "opus" or "claude-opus" => AiModelType.ClaudeOpus,
                    "gemini-flash" or "flash" => AiModelType.GeminiFlash,
                    "gemini-pro" or "pro" => AiModelType.GeminiPro,
                    _ => throw new ArgumentException($"Invalid model: {model}")
                };
            }

            _logger.LogInformation("Getting medicine info for {Medicine} using model {Model}", 
                medicineName, modelType?.ToString() ?? "default (Haiku)");

            var result = await _medicineInfoService.GetMedicineInfoWithModelAsync(
                medicineName, 
                patientAge, 
                forceRefresh,
                modelType);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid model parameter");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting medicine information");
            return StatusCode(500, new { 
                error = "Failed to get medicine information", 
                details = ex.Message 
            });
        }
    }
}
