using Google.Cloud.Storage.V1;

namespace MedConnect.API.Services;

public interface ICloudStorageService
{
    Task<string> UploadImageAsync(byte[] imageBytes, string contentType, string folder);
    Task<byte[]?> DownloadImageAsync(string imageUrl);
    Task<byte[]?> DownloadImageByPathAsync(string objectPath);
    Task DeleteImageAsync(string imageUrl);
    string GetSignedUrl(string imageUrl, int expirationMinutes = 60);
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
            
            // Try to upload with public ACL first (for refinement images)
            var makePublic = folder == "refinements";
            
            try
            {
                var options = makePublic 
                    ? new UploadObjectOptions { PredefinedAcl = PredefinedObjectAcl.PublicRead }
                    : null;
                
                var obj = await _storageClient.UploadObjectAsync(
                    bucket: _bucketName,
                    objectName: fileName,
                    contentType: contentType,
                    source: new MemoryStream(imageBytes),
                    options: options);
                
                var publicUrl = $"https://storage.googleapis.com/{_bucketName}/{fileName}";
                _logger.LogInformation("Image uploaded successfully with ACL: {Url}", publicUrl);
                return publicUrl;
            }
            catch (Google.GoogleApiException ex) when (ex.Message.Contains("uniform bucket-level access"))
            {
                // Bucket uses uniform access, retry without ACL
                _logger.LogWarning("Bucket uses uniform access, uploading without ACL");
                
                var obj = await _storageClient.UploadObjectAsync(
                    bucket: _bucketName,
                    objectName: fileName,
                    contentType: contentType,
                    source: new MemoryStream(imageBytes));
                
                var publicUrl = $"https://storage.googleapis.com/{_bucketName}/{fileName}";
                _logger.LogInformation("Image uploaded successfully (uniform access): {Url}", publicUrl);
                return publicUrl;
            }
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
    
    public async Task<byte[]?> DownloadImageByPathAsync(string objectPath)
    {
        try
        {
            _logger.LogInformation("Downloading from GCS bucket {Bucket}, path: {Path}", _bucketName, objectPath);
            
            using var ms = new MemoryStream();
            await _storageClient.DownloadObjectAsync(_bucketName, objectPath, ms);
            
            return ms.ToArray();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading image from GCS path: {Path}", objectPath);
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
    
    public string GetSignedUrl(string imageUrl, int expirationMinutes = 60)
    {
        try
        {
            var fileName = ExtractFileNameFromUrl(imageUrl);
            _logger.LogInformation("Generating signed URL for file: {FileName}", fileName);
            
            UrlSigner urlSigner;
            
            // Try to use service account key file if available (local development)
            var keyPath = _configuration["GCP:ServiceAccountKeyPath"];
            if (!string.IsNullOrEmpty(keyPath))
            {
                if (!Path.IsPathRooted(keyPath))
                {
                    keyPath = Path.Combine(Directory.GetCurrentDirectory(), keyPath);
                }
                
                if (File.Exists(keyPath))
                {
                    _logger.LogInformation("Using service account key from file: {KeyPath}", keyPath);
                    urlSigner = UrlSigner.FromCredentialFile(keyPath);
                }
                else
                {
                    _logger.LogWarning("Service account key file not found at: {KeyPath}, using Application Default Credentials", keyPath);
                    urlSigner = UrlSigner.FromCredential(Google.Apis.Auth.OAuth2.GoogleCredential.GetApplicationDefault());
                }
            }
            else
            {
                // Use Application Default Credentials (works in App Engine)
                _logger.LogInformation("Using Application Default Credentials for signed URL");
                urlSigner = UrlSigner.FromCredential(Google.Apis.Auth.OAuth2.GoogleCredential.GetApplicationDefault());
            }
            
            var signedUrl = urlSigner.Sign(
                _bucketName,
                fileName,
                TimeSpan.FromMinutes(expirationMinutes),
                HttpMethod.Get);
            
            _logger.LogInformation("Successfully generated signed URL: {Url}", signedUrl.Substring(0, Math.Min(100, signedUrl.Length)));
            return signedUrl;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating signed URL for {Url}", imageUrl);
            throw;
        }
    }
}
