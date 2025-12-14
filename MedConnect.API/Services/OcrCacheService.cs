using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

namespace MedConnect.API.Services;

/// <summary>
/// In-memory caching service for OCR results using SHA-256 hashing
/// For production, consider Redis or distributed cache
/// </summary>
public class OcrCacheService : IOcrCacheService
{
    private readonly IMemoryCache _cache;
    private readonly ILogger<OcrCacheService> _logger;
    private readonly TimeSpan _defaultExpiration;
    
    public OcrCacheService(
        IMemoryCache cache,
        ILogger<OcrCacheService> logger,
        IConfiguration configuration)
    {
        _cache = cache;
        _logger = logger;
        
        // Default cache expiration: 24 hours (configurable)
        var expirationHours = configuration.GetValue<int>("OCRCache:ExpirationHours", 24);
        _defaultExpiration = TimeSpan.FromHours(expirationHours);
    }
    
    public async Task<T?> GetCachedResultAsync<T>(string imageHash) where T : class
    {
        try
        {
            var cacheKey = $"ocr:{imageHash}";
            
            if (_cache.TryGetValue(cacheKey, out string? cachedJson) && !string.IsNullOrEmpty(cachedJson))
            {
                _logger.LogInformation("Cache HIT for image hash: {Hash}", imageHash.Substring(0, 16));
                var result = JsonSerializer.Deserialize<T>(cachedJson);
                return result;
            }
            
            _logger.LogInformation("Cache MISS for image hash: {Hash}", imageHash.Substring(0, 16));
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving cached result for hash: {Hash}", imageHash);
            return null;
        }
    }
    
    public async Task SetCachedResultAsync<T>(string imageHash, T result, TimeSpan? expiration = null) where T : class
    {
        try
        {
            var cacheKey = $"ocr:{imageHash}";
            var json = JsonSerializer.Serialize(result);
            
            var cacheOptions = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = expiration ?? _defaultExpiration,
                SlidingExpiration = TimeSpan.FromHours(6) // Refresh if accessed within 6 hours
            };
            
            _cache.Set(cacheKey, json, cacheOptions);
            
            _logger.LogInformation("Cached OCR result for hash: {Hash}, expires in {Expiration}", 
                imageHash.Substring(0, 16), 
                (expiration ?? _defaultExpiration).TotalHours);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error caching result for hash: {Hash}", imageHash);
        }
        
        await Task.CompletedTask;
    }
    
    public string ComputeImageHash(byte[] imageBytes)
    {
        using var sha256 = SHA256.Create();
        var hashBytes = sha256.ComputeHash(imageBytes);
        
        // Convert to hex string
        var sb = new StringBuilder();
        foreach (var b in hashBytes)
        {
            sb.Append(b.ToString("x2"));
        }
        
        return sb.ToString();
    }
    
    public async Task<bool> ExistsAsync(string imageHash)
    {
        var cacheKey = $"ocr:{imageHash}";
        var exists = _cache.TryGetValue(cacheKey, out _);
        return await Task.FromResult(exists);
    }
    
    public async Task RemoveAsync(string imageHash)
    {
        var cacheKey = $"ocr:{imageHash}";
        _cache.Remove(cacheKey);
        _logger.LogInformation("Removed cached result for hash: {Hash}", imageHash.Substring(0, 16));
        await Task.CompletedTask;
    }
    
    public async Task ClearAllAsync()
    {
        // Note: MemoryCache doesn't have a built-in clear all method
        // For production with Redis, implement proper cache clearing
        _logger.LogWarning("ClearAllAsync called - MemoryCache doesn't support clear all");
        await Task.CompletedTask;
    }
}
