using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using MedConnect.API.Services;

namespace MedConnect.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class ClaudeUsageController : ControllerBase
{
    private readonly IClaudeUsageMonitorService _usageMonitor;
    private readonly ILogger<ClaudeUsageController> _logger;

    public ClaudeUsageController(
        IClaudeUsageMonitorService usageMonitor,
        ILogger<ClaudeUsageController> logger)
    {
        _usageMonitor = usageMonitor;
        _logger = logger;
    }

    /// <summary>
    /// Get current Claude API usage statistics
    /// </summary>
    [HttpGet("stats")]
    public async Task<ActionResult<ClaudeUsageStatsResponse>> GetUsageStats()
    {
        try
        {
            var stats = await _usageMonitor.GetUsageStatsAsync();
            
            // You need to manually check your actual balance on Anthropic Console
            // This is just estimated spending
            var response = new ClaudeUsageStatsResponse
            {
                StartDate = stats.StartDate,
                LastUpdated = stats.LastUpdated,
                DaysTracked = stats.DaysTracked,
                TotalRequests = stats.TotalRequests,
                TotalInputTokens = stats.TotalInputTokens,
                TotalOutputTokens = stats.TotalOutputTokens,
                TotalTokens = stats.TotalTokens,
                EstimatedCostUSD = stats.EstimatedCostUSD,
                AverageCostPerRequest = stats.AverageCostPerRequest,
                ModelBreakdown = stats.ModelUsage.Values.Select(m => new ModelUsageResponse
                {
                    ModelName = m.ModelName,
                    RequestCount = m.RequestCount,
                    InputTokens = m.InputTokens,
                    OutputTokens = m.OutputTokens,
                    TotalTokens = m.TotalTokens
                }).ToList(),
                WarningMessage = stats.EstimatedCostUSD > 1.0m 
                    ? "⚠️ Estimated spending is over $1. Check your Anthropic Console for actual balance."
                    : null
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving Claude usage stats");
            return StatusCode(500, "Error retrieving usage statistics");
        }
    }

    /// <summary>
    /// Reset usage statistics (Admin only)
    /// </summary>
    [HttpPost("reset")]
    public async Task<ActionResult> ResetStats()
    {
        try
        {
            await _usageMonitor.ResetStatsAsync();
            return Ok(new { message = "Usage statistics have been reset" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error resetting Claude usage stats");
            return StatusCode(500, "Error resetting usage statistics");
        }
    }

    /// <summary>
    /// Get quick summary of usage (for dashboard widgets)
    /// </summary>
    [HttpGet("summary")]
    public async Task<ActionResult<UsageSummaryResponse>> GetUsageSummary()
    {
        try
        {
            var stats = await _usageMonitor.GetUsageStatsAsync();
            
            var summary = new UsageSummaryResponse
            {
                TotalRequests = stats.TotalRequests,
                EstimatedCost = stats.EstimatedCostUSD,
                LastUpdated = stats.LastUpdated,
                Status = stats.EstimatedCostUSD switch
                {
                    < 0.5m => "healthy",
                    < 1.0m => "warning",
                    _ => "critical"
                }
            };

            return Ok(summary);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving usage summary");
            return StatusCode(500, "Error retrieving usage summary");
        }
    }
}

public class ClaudeUsageStatsResponse
{
    public DateTime StartDate { get; set; }
    public DateTime LastUpdated { get; set; }
    public int DaysTracked { get; set; }
    public long TotalRequests { get; set; }
    public long TotalInputTokens { get; set; }
    public long TotalOutputTokens { get; set; }
    public long TotalTokens { get; set; }
    public decimal EstimatedCostUSD { get; set; }
    public decimal AverageCostPerRequest { get; set; }
    public List<ModelUsageResponse> ModelBreakdown { get; set; } = new();
    public string? WarningMessage { get; set; }
}

public class ModelUsageResponse
{
    public string ModelName { get; set; } = string.Empty;
    public int RequestCount { get; set; }
    public long InputTokens { get; set; }
    public long OutputTokens { get; set; }
    public long TotalTokens { get; set; }
}

public class UsageSummaryResponse
{
    public long TotalRequests { get; set; }
    public decimal EstimatedCost { get; set; }
    public DateTime LastUpdated { get; set; }
    public string Status { get; set; } = "healthy"; // healthy, warning, critical
}
