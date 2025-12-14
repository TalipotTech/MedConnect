using Google.Cloud.Storage.V1;

namespace MedConnect.API.Services;

public interface ICloudStorageService
{
    Task<string> UploadImageAsync(byte[] imageBytes, string contentType, string folder);
    Task<byte[]?> DownloadImageAsync(string imageUrl);
    Task DeleteImageAsync(string imageUrl);
}

public class CloudStorageService : ICloudStorageService
{
    private readonly StorageClient _storageClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<CloudStorageService> _logger;
    private readonly string _bucketName;
    
    public CloudStorageService(
        StorageClient storageClient,
        IConfiguration configuration,
        ILogger<CloudStorageService> logger)
    {
        _storageClient = storageClient;
        _configuration = configuration;
        _logger = logger;
        
        _bucketName = configuration["GCP:BucketName"] ?? throw new Exception("GCP:BucketName not configured");
    }
    
    public async Task<string> UploadImageAsync(byte[] imageBytes, string contentType, string folder)
    {
        try
        {
            var fileName = $"{folder}/{Guid.NewGuid()}{GetFileExtension(contentType)}";
            
            _logger.LogInformation("Uploading image to GCS: {FileName}", fileName);
            
            var obj = await _storageClient.UploadObjectAsync(
                bucket: _bucketName,
                objectName: fileName,
                contentType: contentType,
                source: new MemoryStream(imageBytes));
            
            var publicUrl = $"https://storage.googleapis.com/{_bucketName}/{fileName}";
            
            _logger.LogInformation("Image uploaded successfully: {Url}", publicUrl);
            
            return publicUrl;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading image to GCS");
            throw;
        }
    }
    
    public async Task<byte[]?> DownloadImageAsync(string imageUrl)
    {
        try
        {
            var fileName = ExtractFileNameFromUrl(imageUrl);
            
            using var ms = new MemoryStream();
            await _storageClient.DownloadObjectAsync(_bucketName, fileName, ms);
            
            return ms.ToArray();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading image from GCS: {Url}", imageUrl);
            return null;
        }
    }
    
    public async Task DeleteImageAsync(string imageUrl)
    {
        try
        {
            var fileName = ExtractFileNameFromUrl(imageUrl);
            await _storageClient.DeleteObjectAsync(_bucketName, fileName);
            
            _logger.LogInformation("Image deleted: {FileName}", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting image from GCS: {Url}", imageUrl);
        }
    }
    
    private static string GetFileExtension(string contentType)
    {
        return contentType.ToLower() switch
        {
            "image/jpeg" or "image/jpg" => ".jpg",
            "image/png" => ".png",
            "image/gif" => ".gif",
            "image/webp" => ".webp",
            _ => ".jpg"
        };
    }
    
    private string ExtractFileNameFromUrl(string imageUrl)
    {
        var uri = new Uri(imageUrl);
        var path = uri.AbsolutePath;
        
        // Remove leading /bucket-name/
        var bucketPrefix = $"/{_bucketName}/";
        if (path.StartsWith(bucketPrefix))
        {
            return path.Substring(bucketPrefix.Length);
        }
        
        // Handle https://storage.googleapis.com/bucket/file format
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length >= 2)
        {
            return string.Join("/", segments.Skip(1));
        }
        
        return path.TrimStart('/');
    }
}
