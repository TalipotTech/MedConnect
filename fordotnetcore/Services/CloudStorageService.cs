using Google.Cloud.Storage.V1;

namespace MedConnect.Api.Services;

public interface ICloudStorageService
{
    Task<string> UploadImageAsync(byte[] imageBytes, string contentType, string folder);
}

public class CloudStorageService : ICloudStorageService
{
    private readonly StorageClient _storageClient;
    private readonly string _bucketName;
    private readonly ILogger<CloudStorageService> _logger;
    
    public CloudStorageService(
        StorageClient storageClient,
        IConfiguration configuration,
        ILogger<CloudStorageService> logger)
    {
        _storageClient = storageClient;
        _bucketName = configuration["GoogleCloud:BucketName"] 
            ?? throw new InvalidOperationException("GoogleCloud:BucketName not configured");
        _logger = logger;
    }
    
    public async Task<string> UploadImageAsync(byte[] imageBytes, string contentType, string folder)
    {
        var fileName = $"{folder}/{Guid.NewGuid()}{GetFileExtension(contentType)}";
        
        _logger.LogInformation("Uploading image to gs://{Bucket}/{FileName}", _bucketName, fileName);
        
        using var stream = new MemoryStream(imageBytes);
        
        var uploadObject = await _storageClient.UploadObjectAsync(
            bucket: _bucketName,
            objectName: fileName,
            contentType: contentType,
            source: stream);
        
        // Make the object publicly readable
        await _storageClient.UpdateObjectAsync(uploadObject, new UpdateObjectOptions
        {
            PredefinedAcl = PredefinedObjectAcl.PublicRead
        });
        
        var publicUrl = $"https://storage.googleapis.com/{_bucketName}/{fileName}";
        
        _logger.LogInformation("Image uploaded successfully: {Url}", publicUrl);
        
        return publicUrl;
    }
    
    private static string GetFileExtension(string contentType) => contentType.ToLowerInvariant() switch
    {
        "image/jpeg" => ".jpg",
        "image/jpg" => ".jpg",
        "image/png" => ".png",
        "image/webp" => ".webp",
        "image/heic" => ".heic",
        "image/heif" => ".heif",
        _ => ".jpg"
    };
}
