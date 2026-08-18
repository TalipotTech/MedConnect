using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Suhamai.Api.Services;

namespace Suhamai.Api.Controllers;

/// <summary>
/// Ad Management Controller for Pharmaceutical Companies
/// Manages sponsored content, campaigns, billing, and analytics
/// </summary>
[ApiController]
[Route("api/v1/ads")]
[Authorize(Policy = "AdvertiserPolicy")]
public class AdManagementController : ControllerBase
{
    private readonly IMongoCollection<MedicineAd> _adsCollection;
    private readonly IMongoCollection<AdImpression> _impressionsCollection;
    private readonly IMongoCollection<AdvertiserAccount> _advertisersCollection;
    private readonly ILogger<AdManagementController> _logger;

    public AdManagementController(
        IMongoDatabase mongoDb,
        ILogger<AdManagementController> logger)
    {
        _adsCollection = mongoDb.GetCollection<MedicineAd>("medicine_ads");
        _impressionsCollection = mongoDb.GetCollection<AdImpression>("ad_impressions");
        _advertisersCollection = mongoDb.GetCollection<AdvertiserAccount>("advertisers");
        _logger = logger;
    }

    #region Campaign Management

    /// <summary>
    /// Create a new ad campaign
    /// </summary>
    [HttpPost("campaigns")]
    public async Task<ActionResult<CreateCampaignResponse>> CreateCampaign(
        [FromBody] CreateCampaignRequest request)
    {
        try
        {
            var advertiserId = User.FindFirst("companyId")?.Value;
            if (string.IsNullOrEmpty(advertiserId))
                return Unauthorized();

            // Validate advertiser has sufficient balance
            var advertiser = await _advertisersCollection
                .Find(a => a.Id == advertiserId)
                .FirstOrDefaultAsync();

            if (advertiser == null)
                return NotFound(new { error = "Advertiser account not found" });

            if (advertiser.Balance < request.TotalBudget)
                return BadRequest(new { error = "Insufficient balance", required = request.TotalBudget, available = advertiser.Balance });

            var ad = new MedicineAd
            {
                Id = Guid.NewGuid().ToString(),
                CompanyId = advertiserId,
                CompanyName = advertiser.CompanyName,
                AdType = request.AdType,
                BrandName = request.BrandName,
                TargetMedicines = request.TargetMedicines,
                TargetGenerics = request.TargetGenerics,
                TargetUserTypes = request.TargetUserTypes,
                TargetLocations = request.TargetLocations,
                Strengths = request.Strengths,
                Components = request.Components,
                Price = request.Price,
                DiscountedPrice = request.DiscountedPrice,
                PackSize = request.PackSize,
                ImageUrl = request.ImageUrl,
                ClickUrl = request.ClickUrl,
                Badge = request.Badge,
                Rating = request.Rating,
                ReviewCount = request.ReviewCount,
                Indication = request.Indication,
                OfferTitle = request.OfferTitle,
                OfferDescription = request.OfferDescription,
                DiscountPercent = request.DiscountPercent,
                PromoCode = request.PromoCode,
                ApplicableBrands = request.ApplicableBrands,
                MinOrderValue = request.MinOrderValue,
                BidAmount = request.BidAmount,
                BillingModel = request.BillingModel,
                DailyBudget = request.DailyBudget,
                TotalBudget = request.TotalBudget,
                SpentAmount = 0,
                ImpressionCount = 0,
                ClickCount = 0,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await _adsCollection.InsertOneAsync(ad);

            // Reserve budget from advertiser account
            await _advertisersCollection.UpdateOneAsync(
                a => a.Id == advertiserId,
                Builders<AdvertiserAccount>.Update
                    .Inc(a => a.Balance, -request.TotalBudget)
                    .Inc(a => a.ReservedAmount, request.TotalBudget));

            return Ok(new CreateCampaignResponse
            {
                Success = true,
                CampaignId = ad.Id,
                Message = "Campaign created successfully",
                EstimatedReach = CalculateEstimatedReach(request)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating campaign");
            return StatusCode(500, new { error = "Failed to create campaign" });
        }
    }

    /// <summary>
    /// Get all campaigns for the advertiser
    /// </summary>
    [HttpGet("campaigns")]
    public async Task<ActionResult<List<CampaignSummary>>> GetCampaigns(
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        try
        {
            var advertiserId = User.FindFirst("companyId")?.Value;
            
            var filter = Builders<MedicineAd>.Filter.Eq(a => a.CompanyId, advertiserId);
            
            if (status == "active")
                filter &= Builders<MedicineAd>.Filter.Eq(a => a.IsActive, true);
            else if (status == "paused")
                filter &= Builders<MedicineAd>.Filter.Eq(a => a.IsActive, false);
            else if (status == "completed")
                filter &= Builders<MedicineAd>.Filter.Lt(a => a.EndDate, DateTime.UtcNow);

            var campaigns = await _adsCollection
                .Find(filter)
                .SortByDescending(a => a.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Limit(pageSize)
                .ToListAsync();

            var summaries = campaigns.Select(c => new CampaignSummary
            {
                CampaignId = c.Id,
                BrandName = c.BrandName,
                AdType = c.AdType,
                Status = GetCampaignStatus(c),
                Impressions = c.ImpressionCount,
                Clicks = c.ClickCount,
                CTR = c.ImpressionCount > 0 ? (double)c.ClickCount / c.ImpressionCount * 100 : 0,
                SpentAmount = c.SpentAmount,
                TotalBudget = c.TotalBudget,
                RemainingBudget = c.TotalBudget - c.SpentAmount,
                StartDate = c.StartDate,
                EndDate = c.EndDate
            }).ToList();

            return Ok(summaries);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting campaigns");
            return StatusCode(500, new { error = "Failed to get campaigns" });
        }
    }

    /// <summary>
    /// Update campaign settings
    /// </summary>
    [HttpPut("campaigns/{campaignId}")]
    public async Task<ActionResult> UpdateCampaign(
        string campaignId,
        [FromBody] UpdateCampaignRequest request)
    {
        try
        {
            var advertiserId = User.FindFirst("companyId")?.Value;

            var campaign = await _adsCollection
                .Find(a => a.Id == campaignId && a.CompanyId == advertiserId)
                .FirstOrDefaultAsync();

            if (campaign == null)
                return NotFound(new { error = "Campaign not found" });

            var update = Builders<MedicineAd>.Update
                .Set(a => a.BidAmount, request.BidAmount ?? campaign.BidAmount)
                .Set(a => a.DailyBudget, request.DailyBudget ?? campaign.DailyBudget)
                .Set(a => a.EndDate, request.EndDate ?? campaign.EndDate)
                .Set(a => a.IsActive, request.IsActive ?? campaign.IsActive)
                .Set(a => a.TargetUserTypes, request.TargetUserTypes ?? campaign.TargetUserTypes)
                .Set(a => a.TargetLocations, request.TargetLocations ?? campaign.TargetLocations);

            await _adsCollection.UpdateOneAsync(a => a.Id == campaignId, update);

            return Ok(new { success = true, message = "Campaign updated" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating campaign {CampaignId}", campaignId);
            return StatusCode(500, new { error = "Failed to update campaign" });
        }
    }

    /// <summary>
    /// Pause a campaign
    /// </summary>
    [HttpPost("campaigns/{campaignId}/pause")]
    public async Task<ActionResult> PauseCampaign(string campaignId)
    {
        var advertiserId = User.FindFirst("companyId")?.Value;

        var result = await _adsCollection.UpdateOneAsync(
            a => a.Id == campaignId && a.CompanyId == advertiserId,
            Builders<MedicineAd>.Update.Set(a => a.IsActive, false));

        if (result.ModifiedCount == 0)
            return NotFound(new { error = "Campaign not found" });

        return Ok(new { success = true, message = "Campaign paused" });
    }

    /// <summary>
    /// Resume a paused campaign
    /// </summary>
    [HttpPost("campaigns/{campaignId}/resume")]
    public async Task<ActionResult> ResumeCampaign(string campaignId)
    {
        var advertiserId = User.FindFirst("companyId")?.Value;

        var result = await _adsCollection.UpdateOneAsync(
            a => a.Id == campaignId && a.CompanyId == advertiserId,
            Builders<MedicineAd>.Update.Set(a => a.IsActive, true));

        if (result.ModifiedCount == 0)
            return NotFound(new { error = "Campaign not found" });

        return Ok(new { success = true, message = "Campaign resumed" });
    }

    #endregion

    #region Analytics

    /// <summary>
    /// Get detailed analytics for a campaign
    /// </summary>
    [HttpGet("campaigns/{campaignId}/analytics")]
    public async Task<ActionResult<CampaignAnalytics>> GetCampaignAnalytics(
        string campaignId,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var advertiserId = User.FindFirst("companyId")?.Value;

            var campaign = await _adsCollection
                .Find(a => a.Id == campaignId && a.CompanyId == advertiserId)
                .FirstOrDefaultAsync();

            if (campaign == null)
                return NotFound(new { error = "Campaign not found" });

            startDate ??= campaign.StartDate;
            endDate ??= DateTime.UtcNow;

            var impressions = await _impressionsCollection
                .Find(i => i.AdId == campaignId && 
                          i.Timestamp >= startDate && 
                          i.Timestamp <= endDate)
                .ToListAsync();

            var dailyStats = impressions
                .GroupBy(i => i.Timestamp.Date)
                .Select(g => new DailyStats
                {
                    Date = g.Key,
                    Impressions = g.Count(i => i.ImpressionType == "view"),
                    Clicks = g.Count(i => i.ImpressionType == "click"),
                    Cost = g.Count(i => i.ImpressionType == "view") * campaign.BidAmount / 1000 +
                           g.Count(i => i.ImpressionType == "click") * campaign.BidAmount
                })
                .OrderBy(d => d.Date)
                .ToList();

            var userTypeBreakdown = impressions
                .GroupBy(i => i.UserType)
                .Select(g => new UserTypeStats
                {
                    UserType = g.Key,
                    Impressions = g.Count(i => i.ImpressionType == "view"),
                    Clicks = g.Count(i => i.ImpressionType == "click")
                })
                .ToList();

            return Ok(new CampaignAnalytics
            {
                CampaignId = campaignId,
                BrandName = campaign.BrandName,
                TotalImpressions = campaign.ImpressionCount,
                TotalClicks = campaign.ClickCount,
                CTR = campaign.ImpressionCount > 0 ? (double)campaign.ClickCount / campaign.ImpressionCount * 100 : 0,
                TotalSpent = campaign.SpentAmount,
                CostPerClick = campaign.ClickCount > 0 ? campaign.SpentAmount / campaign.ClickCount : 0,
                CostPerThousandImpressions = campaign.ImpressionCount > 0 ? campaign.SpentAmount / campaign.ImpressionCount * 1000 : 0,
                DailyStats = dailyStats,
                UserTypeBreakdown = userTypeBreakdown,
                TopPerformingTimes = GetTopPerformingTimes(impressions)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting campaign analytics");
            return StatusCode(500, new { error = "Failed to get analytics" });
        }
    }

    /// <summary>
    /// Get overall account analytics
    /// </summary>
    [HttpGet("analytics/overview")]
    public async Task<ActionResult<AccountAnalytics>> GetAccountAnalytics(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var advertiserId = User.FindFirst("companyId")?.Value;

            startDate ??= DateTime.UtcNow.AddDays(-30);
            endDate ??= DateTime.UtcNow;

            var campaigns = await _adsCollection
                .Find(a => a.CompanyId == advertiserId)
                .ToListAsync();

            var totalImpressions = campaigns.Sum(c => c.ImpressionCount);
            var totalClicks = campaigns.Sum(c => c.ClickCount);
            var totalSpent = campaigns.Sum(c => c.SpentAmount);

            return Ok(new AccountAnalytics
            {
                TotalCampaigns = campaigns.Count,
                ActiveCampaigns = campaigns.Count(c => c.IsActive && c.EndDate > DateTime.UtcNow),
                TotalImpressions = totalImpressions,
                TotalClicks = totalClicks,
                OverallCTR = totalImpressions > 0 ? (double)totalClicks / totalImpressions * 100 : 0,
                TotalSpent = totalSpent,
                AverageCPC = totalClicks > 0 ? totalSpent / totalClicks : 0,
                TopPerformingCampaigns = campaigns
                    .OrderByDescending(c => c.ClickCount)
                    .Take(5)
                    .Select(c => new TopCampaign
                    {
                        CampaignId = c.Id,
                        BrandName = c.BrandName,
                        Clicks = c.ClickCount,
                        CTR = c.ImpressionCount > 0 ? (double)c.ClickCount / c.ImpressionCount * 100 : 0
                    })
                    .ToList()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting account analytics");
            return StatusCode(500, new { error = "Failed to get analytics" });
        }
    }

    #endregion

    #region Billing

    /// <summary>
    /// Get billing summary
    /// </summary>
    [HttpGet("billing")]
    public async Task<ActionResult<BillingSummary>> GetBillingSummary(
        [FromQuery] int month = 0,
        [FromQuery] int year = 0)
    {
        try
        {
            var advertiserId = User.FindFirst("companyId")?.Value;

            if (month == 0) month = DateTime.UtcNow.Month;
            if (year == 0) year = DateTime.UtcNow.Year;

            var startOfMonth = new DateTime(year, month, 1);
            var endOfMonth = startOfMonth.AddMonths(1);

            var campaigns = await _adsCollection
                .Find(a => a.CompanyId == advertiserId &&
                          a.CreatedAt >= startOfMonth &&
                          a.CreatedAt < endOfMonth)
                .ToListAsync();

            var advertiser = await _advertisersCollection
                .Find(a => a.Id == advertiserId)
                .FirstOrDefaultAsync();

            return Ok(new BillingSummary
            {
                Month = month,
                Year = year,
                TotalSpent = campaigns.Sum(c => c.SpentAmount),
                TotalImpressions = campaigns.Sum(c => c.ImpressionCount),
                TotalClicks = campaigns.Sum(c => c.ClickCount),
                AccountBalance = advertiser?.Balance ?? 0,
                ReservedAmount = advertiser?.ReservedAmount ?? 0,
                CampaignBreakdown = campaigns.Select(c => new CampaignBilling
                {
                    CampaignId = c.Id,
                    BrandName = c.BrandName,
                    Impressions = c.ImpressionCount,
                    Clicks = c.ClickCount,
                    AmountSpent = c.SpentAmount
                }).ToList()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting billing summary");
            return StatusCode(500, new { error = "Failed to get billing" });
        }
    }

    /// <summary>
    /// Add funds to advertiser account
    /// </summary>
    [HttpPost("billing/add-funds")]
    public async Task<ActionResult> AddFunds([FromBody] AddFundsRequest request)
    {
        try
        {
            var advertiserId = User.FindFirst("companyId")?.Value;

            // In production, integrate with payment gateway
            // For now, just add the amount
            
            await _advertisersCollection.UpdateOneAsync(
                a => a.Id == advertiserId,
                Builders<AdvertiserAccount>.Update.Inc(a => a.Balance, request.Amount));

            return Ok(new { success = true, message = $"₹{request.Amount} added to your account" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding funds");
            return StatusCode(500, new { error = "Failed to add funds" });
        }
    }

    #endregion

    #region Private Methods

    private string GetCampaignStatus(MedicineAd campaign)
    {
        if (campaign.EndDate < DateTime.UtcNow) return "completed";
        if (!campaign.IsActive) return "paused";
        if (campaign.SpentAmount >= campaign.TotalBudget) return "budget_exhausted";
        if (campaign.StartDate > DateTime.UtcNow) return "scheduled";
        return "active";
    }

    private int CalculateEstimatedReach(CreateCampaignRequest request)
    {
        // Simple estimation based on targeting
        int baseReach = 10000;
        
        if (request.TargetUserTypes?.Contains("all") == true)
            baseReach *= 3;
        else
            baseReach *= request.TargetUserTypes?.Count ?? 1;

        if (request.TargetLocations?.Any() == true)
            baseReach = (int)(baseReach * 0.3 * request.TargetLocations.Count);

        return baseReach;
    }

    private List<string> GetTopPerformingTimes(List<AdImpression> impressions)
    {
        return impressions
            .GroupBy(i => i.Timestamp.Hour)
            .OrderByDescending(g => g.Count(i => i.ImpressionType == "click"))
            .Take(3)
            .Select(g => $"{g.Key}:00 - {g.Key + 1}:00")
            .ToList();
    }

    #endregion
}

#region Models

public class AdvertiserAccount
{
    public string Id { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string GstNumber { get; set; } = "";
    public decimal Balance { get; set; }
    public decimal ReservedAmount { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsVerified { get; set; }
}

public class CreateCampaignRequest
{
    public string AdType { get; set; } = "brand"; // brand, combination, offer
    public string BrandName { get; set; } = "";
    public List<string>? TargetMedicines { get; set; }
    public List<string>? TargetGenerics { get; set; }
    public List<string>? TargetUserTypes { get; set; } // doctor, pharmacy, patient, all
    public List<string>? TargetLocations { get; set; }
    public List<string>? Strengths { get; set; }
    public List<ComponentInfo>? Components { get; set; }
    public decimal? Price { get; set; }
    public decimal? DiscountedPrice { get; set; }
    public string? PackSize { get; set; }
    public string? ImageUrl { get; set; }
    public string? ClickUrl { get; set; }
    public string? Badge { get; set; }
    public double? Rating { get; set; }
    public int? ReviewCount { get; set; }
    public string? Indication { get; set; }
    public string? OfferTitle { get; set; }
    public string? OfferDescription { get; set; }
    public int? DiscountPercent { get; set; }
    public string? PromoCode { get; set; }
    public List<string>? ApplicableBrands { get; set; }
    public decimal? MinOrderValue { get; set; }
    public decimal BidAmount { get; set; } // Per impression (CPM) or per click (CPC)
    public string BillingModel { get; set; } = "CPM"; // CPM or CPC
    public decimal DailyBudget { get; set; }
    public decimal TotalBudget { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
}

public class CreateCampaignResponse
{
    public bool Success { get; set; }
    public string CampaignId { get; set; } = "";
    public string Message { get; set; } = "";
    public int EstimatedReach { get; set; }
}

public class UpdateCampaignRequest
{
    public decimal? BidAmount { get; set; }
    public decimal? DailyBudget { get; set; }
    public DateTime? EndDate { get; set; }
    public bool? IsActive { get; set; }
    public List<string>? TargetUserTypes { get; set; }
    public List<string>? TargetLocations { get; set; }
}

public class CampaignSummary
{
    public string CampaignId { get; set; } = "";
    public string BrandName { get; set; } = "";
    public string AdType { get; set; } = "";
    public string Status { get; set; } = "";
    public int Impressions { get; set; }
    public int Clicks { get; set; }
    public double CTR { get; set; }
    public decimal SpentAmount { get; set; }
    public decimal TotalBudget { get; set; }
    public decimal RemainingBudget { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
}

public class CampaignAnalytics
{
    public string CampaignId { get; set; } = "";
    public string BrandName { get; set; } = "";
    public int TotalImpressions { get; set; }
    public int TotalClicks { get; set; }
    public double CTR { get; set; }
    public decimal TotalSpent { get; set; }
    public decimal CostPerClick { get; set; }
    public decimal CostPerThousandImpressions { get; set; }
    public List<DailyStats> DailyStats { get; set; } = new();
    public List<UserTypeStats> UserTypeBreakdown { get; set; } = new();
    public List<string> TopPerformingTimes { get; set; } = new();
}

public class DailyStats
{
    public DateTime Date { get; set; }
    public int Impressions { get; set; }
    public int Clicks { get; set; }
    public decimal Cost { get; set; }
}

public class UserTypeStats
{
    public string UserType { get; set; } = "";
    public int Impressions { get; set; }
    public int Clicks { get; set; }
}

public class AccountAnalytics
{
    public int TotalCampaigns { get; set; }
    public int ActiveCampaigns { get; set; }
    public int TotalImpressions { get; set; }
    public int TotalClicks { get; set; }
    public double OverallCTR { get; set; }
    public decimal TotalSpent { get; set; }
    public decimal AverageCPC { get; set; }
    public List<TopCampaign> TopPerformingCampaigns { get; set; } = new();
}

public class TopCampaign
{
    public string CampaignId { get; set; } = "";
    public string BrandName { get; set; } = "";
    public int Clicks { get; set; }
    public double CTR { get; set; }
}

public class BillingSummary
{
    public int Month { get; set; }
    public int Year { get; set; }
    public decimal TotalSpent { get; set; }
    public int TotalImpressions { get; set; }
    public int TotalClicks { get; set; }
    public decimal AccountBalance { get; set; }
    public decimal ReservedAmount { get; set; }
    public List<CampaignBilling> CampaignBreakdown { get; set; } = new();
}

public class CampaignBilling
{
    public string CampaignId { get; set; } = "";
    public string BrandName { get; set; } = "";
    public int Impressions { get; set; }
    public int Clicks { get; set; }
    public decimal AmountSpent { get; set; }
}

public class AddFundsRequest
{
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = ""; // upi, card, netbanking
}

#endregion
