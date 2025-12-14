namespace MedConnect.API.Services;

/// <summary>
/// Interface for OCR result caching to avoid duplicate processing
/// </summary>
public interface IOcrCacheService
{
    /// <summary>
    /// Get cached OCR result by image hash
    /// </summary>
    Task<T?> GetCachedResultAsync<T>(string imageHash) where T : class;
    
    /// <summary>
    /// Cache OCR result with image hash
    /// </summary>
    Task SetCachedResultAsync<T>(string imageHash, T result, TimeSpan? expiration = null) where T : class;
    
    /// <summary>
    /// Compute SHA-256 hash of image bytes
    /// </summary>
    string ComputeImageHash(byte[] imageBytes);
    
    /// <summary>
    /// Check if result exists in cache
    /// </summary>
    Task<bool> ExistsAsync(string imageHash);
    
    /// <summary>
    /// Remove cached result
    /// </summary>
    Task RemoveAsync(string imageHash);
    
    /// <summary>
    /// Clear all cached results
    /// </summary>
    Task ClearAllAsync();
}
