using Microsoft.Extensions.Caching.Memory;

namespace MedConnect.API.Services;

public interface IClaudeUsageMonitorService
{
    Task<ClaudeUsageStats> GetUsageStatsAsync();
    void RecordUsage(int inputTokens, int outputTokens, string model);
    Task ResetStatsAsync();
}

public class ClaudeUsageMonitorService : IClaudeUsageMonitorService
{
    private readonly IMemoryCache _cache;
    private readonly ILogger<ClaudeUsageMonitorService> _logger;
    private const string USAGE_CACHE_KEY = "claude_usage_stats";
    
    // Pricing per million tokens (current tiers verified 2026-08-17; older rows kept so historical usage still prices)
    private static readonly Dictionary<string, (decimal input, decimal output)> ModelPricing = new()
    {
        { "claude-haiku-4-5", (1.00m, 5.00m) },                // current Haiku tier
        { "claude-sonnet-4-6", (3.00m, 15.00m) },              // current Sonnet tier
        { "claude-opus-5-5", (4.00m, 20.00m) },                // current Opus tier
        { "claude-opus-4-8", (5.00m, 25.00m) },                // previous Opus tier
        { "claude-3-5-sonnet-20240620", (3.00m, 15.00m) },     // $3 input, $15 output per 1M tokens
        { "claude-3-5-sonnet-20241022", (3.00m, 15.00m) },     // $3 input, $15 output per 1M tokens
        { "claude-3-5-haiku-20241022", (1.00m, 5.00m) },       // $1 input, $5 output per 1M tokens
        { "claude-3-haiku-20240307", (0.25m, 1.25m) },         // $0.25 input, $1.25 output per 1M tokens
        { "claude-3-sonnet-20240229", (3.00m, 15.00m) },       // $3 input, $15 output per 1M tokens
        { "claude-3-opus-20240229", (15.00m, 75.00m) },        // Legacy pricing
    };

    public ClaudeUsageMonitorService(
        IMemoryCache cache,
        ILogger<ClaudeUsageMonitorService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public Task<ClaudeUsageStats> GetUsageStatsAsync()
    {
        var stats = _cache.GetOrCreate(USAGE_CACHE_KEY, entry =>
        {
            entry.SlidingExpiration = TimeSpan.FromDays(30);
            return new ClaudeUsageStats
            {
                StartDate = DateTime.UtcNow,
                LastUpdated = DateTime.UtcNow
            };
        });

        return Task.FromResult(stats!);
    }

    public void RecordUsage(int inputTokens, int outputTokens, string model)
    {
        var stats = _cache.GetOrCreate(USAGE_CACHE_KEY, entry =>
        {
            entry.SlidingExpiration = TimeSpan.FromDays(30);
            return new ClaudeUsageStats
            {
                StartDate = DateTime.UtcNow,
                LastUpdated = DateTime.UtcNow
            };
        })!;

        stats.TotalInputTokens += inputTokens;
        stats.TotalOutputTokens += outputTokens;
        stats.TotalRequests += 1;
        stats.LastUpdated = DateTime.UtcNow;

        // Calculate costs
        if (ModelPricing.TryGetValue(model, out var pricing))
        {
            var inputCost = (inputTokens / 1_000_000m) * pricing.input;
            var outputCost = (outputTokens / 1_000_000m) * pricing.output;
            stats.EstimatedCostUSD += inputCost + outputCost;
        }

        // Track model usage
        if (!stats.ModelUsage.ContainsKey(model))
        {
            stats.ModelUsage[model] = new ModelUsageInfo
            {
                ModelName = model,
                RequestCount = 0,
                InputTokens = 0,
                OutputTokens = 0
            };
        }

        stats.ModelUsage[model].RequestCount++;
        stats.ModelUsage[model].InputTokens += inputTokens;
        stats.ModelUsage[model].OutputTokens += outputTokens;

        _cache.Set(USAGE_CACHE_KEY, stats, TimeSpan.FromDays(30));

        _logger.LogDebug(
            "Recorded Claude usage: {Model}, {InputTokens} input, {OutputTokens} output, ${Cost:F4}",
            model, inputTokens, outputTokens, stats.EstimatedCostUSD);
    }

    public Task ResetStatsAsync()
    {
        _cache.Remove(USAGE_CACHE_KEY);
        _logger.LogInformation("Claude usage statistics reset");
        return Task.CompletedTask;
    }
}

public class ClaudeUsageStats
{
    public DateTime StartDate { get; set; }
    public DateTime LastUpdated { get; set; }
    public long TotalInputTokens { get; set; }
    public long TotalOutputTokens { get; set; }
    public long TotalRequests { get; set; }
    public decimal EstimatedCostUSD { get; set; }
    public Dictionary<string, ModelUsageInfo> ModelUsage { get; set; } = new();
    
    public long TotalTokens => TotalInputTokens + TotalOutputTokens;
    public int DaysTracked => (int)(DateTime.UtcNow - StartDate).TotalDays;
    public decimal AverageCostPerRequest => TotalRequests > 0 ? EstimatedCostUSD / TotalRequests : 0;
}

public class ModelUsageInfo
{
    public string ModelName { get; set; } = string.Empty;
    public int RequestCount { get; set; }
    public long InputTokens { get; set; }
    public long OutputTokens { get; set; }
    public long TotalTokens => InputTokens + OutputTokens;
}
