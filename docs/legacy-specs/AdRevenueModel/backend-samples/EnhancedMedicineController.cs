using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Suhamai.Api.Services;

namespace Suhamai.Api.Controllers;

/// <summary>
/// Enhanced Medicine API Controller
/// Provides comprehensive medicine information with brand details, 
/// combinations, formulary, and sponsored content for revenue generation
/// </summary>
[ApiController]
[Route("api/v1/medicine-enhanced")]
public class EnhancedMedicineController : ControllerBase
{
    private readonly EnhancedMedicineService _medicineService;
    private readonly ISponsoredContentService _sponsoredService;
    private readonly ILogger<EnhancedMedicineController> _logger;

    public EnhancedMedicineController(
        EnhancedMedicineService medicineService,
        ISponsoredContentService sponsoredService,
        ILogger<EnhancedMedicineController> logger)
    {
        _medicineService = medicineService;
        _sponsoredService = sponsoredService;
        _logger = logger;
    }

    /// <summary>
    /// Get complete medicine information with all details
    /// Includes: Basic info, brands, combinations, formulary, and sponsored content
    /// </summary>
    [HttpGet("complete/{medicineName}")]
    public async Task<ActionResult<CompleteMedicineResponse>> GetCompleteMedicineInfo(
        string medicineName,
        [FromQuery] string? userRole = null,
        [FromQuery] string? location = null,
        [FromQuery] bool includeAds = true)
    {
        try
        {
            _logger.LogInformation(
                "Complete medicine request: {Medicine} by {Role} from {Location}",
                medicineName, userRole, location);

            var userId = User.Identity?.Name;

            var options = new MedicineQueryOptions
            {
                UserRole = userRole,
                Location = location,
                UserId = userId,
                IncludeSponsoredContent = includeAds && (userRole == "doctor" || userRole == "pharmacy")
            };

            var data = await _medicineService.GetCompleteMedicineDataAsync(medicineName, options);

            return Ok(new CompleteMedicineResponse
            {
                Success = true,
                Data = data,
                Disclaimer = MEDICAL_DISCLAIMER,
                AdsDisclaimer = includeAds ? ADS_DISCLAIMER : null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting complete medicine info for {Medicine}", medicineName);
            return StatusCode(500, new { error = "Failed to get medicine information" });
        }
    }

    /// <summary>
    /// Get all brands for a generic medicine with company details
    /// </summary>
    [HttpGet("brands/{genericName}")]
    public async Task<ActionResult<BrandListApiResponse>> GetBrands(
        string genericName,
        [FromQuery] string? location = null,
        [FromQuery] string? userRole = null)
    {
        try
        {
            var brands = await _medicineService.GetBrandsAndCompaniesAsync(genericName, location);

            List<SponsoredBrand>? sponsoredBrands = null;
            if (userRole == "doctor" || userRole == "pharmacy")
            {
                sponsoredBrands = await _sponsoredService.GetSponsoredBrandsAsync(
                    genericName, userRole, location);
            }

            return Ok(new BrandListApiResponse
            {
                Success = true,
                Data = brands,
                SponsoredBrands = sponsoredBrands,
                Disclaimer = "Prices are approximate MRP and may vary."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting brands for {Generic}", genericName);
            return StatusCode(500, new { error = "Failed to get brand information" });
        }
    }

    /// <summary>
    /// Get medicine combinations (FDCs)
    /// </summary>
    [HttpGet("combinations/{medicineName}")]
    public async Task<ActionResult<CombinationApiResponse>> GetCombinations(string medicineName)
    {
        try
        {
            var combinations = await _medicineService.GetCombinationsAsync(medicineName);
            return Ok(new CombinationApiResponse
            {
                Success = true,
                Data = combinations
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting combinations for {Medicine}", medicineName);
            return StatusCode(500, new { error = "Failed to get combinations" });
        }
    }

    /// <summary>
    /// Get formulary information
    /// </summary>
    [HttpGet("formulary/{medicineName}")]
    public async Task<ActionResult<FormularyApiResponse>> GetFormulary(string medicineName)
    {
        try
        {
            var formulary = await _medicineService.GetFormularyInfoAsync(medicineName);
            return Ok(new FormularyApiResponse
            {
                Success = true,
                Data = formulary
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting formulary for {Medicine}", medicineName);
            return StatusCode(500, new { error = "Failed to get formulary" });
        }
    }

    /// <summary>
    /// Get sponsored content for doctors/pharmacies
    /// </summary>
    [HttpGet("sponsored/{medicineName}")]
    public async Task<ActionResult<SponsoredContentApiResponse>> GetSponsoredContent(
        string medicineName,
        [FromQuery] string? userRole = null)
    {
        try
        {
            if (userRole != "doctor" && userRole != "pharmacy")
            {
                return Ok(new SponsoredContentApiResponse { Success = true, Data = null });
            }

            var content = await _sponsoredService.GetAllSponsoredContentAsync(medicineName, userRole);
            return Ok(new SponsoredContentApiResponse
            {
                Success = true,
                Data = content,
                Disclaimer = ADS_DISCLAIMER
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting sponsored content");
            return StatusCode(500, new { error = "Failed to get sponsored content" });
        }
    }

    /// <summary>
    /// Track ad click for billing
    /// </summary>
    [HttpPost("track/click")]
    public async Task<ActionResult> TrackAdClick([FromBody] AdClickRequest request)
    {
        await _sponsoredService.TrackAdClickAsync(request.AdId, request.AnonymousId ?? "anonymous");
        return Ok(new { success = true });
    }

    private const string MEDICAL_DISCLAIMER = 
        "This information is for healthcare professional reference only.";

    private const string ADS_DISCLAIMER = 
        "Sponsored content is clearly marked. Suham.AI may receive compensation from featured brands.";
}

#region DTOs

public class CompleteMedicineResponse
{
    public bool Success { get; set; }
    public CompleteMedicineData? Data { get; set; }
    public string? Disclaimer { get; set; }
    public string? AdsDisclaimer { get; set; }
}

public class BrandListApiResponse
{
    public bool Success { get; set; }
    public BrandListResponse? Data { get; set; }
    public List<SponsoredBrand>? SponsoredBrands { get; set; }
    public string? Disclaimer { get; set; }
}

public class CombinationApiResponse
{
    public bool Success { get; set; }
    public CombinationListResponse? Data { get; set; }
}

public class FormularyApiResponse
{
    public bool Success { get; set; }
    public FormularyInfo? Data { get; set; }
}

public class SponsoredContentApiResponse
{
    public bool Success { get; set; }
    public SponsoredContentResponse? Data { get; set; }
    public string? Disclaimer { get; set; }
}

public class AdClickRequest
{
    public string AdId { get; set; } = "";
    public string? AnonymousId { get; set; }
}

#endregion
