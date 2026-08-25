using Google.Cloud.Storage.V1;

namespace MedConnect.API.Services.Storage;

/// <summary>
/// IFileStorage over Google Cloud Storage — the pre-Phase-3 CloudStorageService logic
/// preserved verbatim (public-ACL attempt with uniform-access fallback on upload,
/// signed URLs for viewing), selectable again with Storage:Provider=GCS on GCP.
/// </summary>
public class GcsStorage : IFileStorage
{
    private readonly StorageClient _storageClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GcsStorage> _logger;
    private readonly string _bucketName;

    public GcsStorage(
        StorageClient storageClient,
        IConfiguration configuration,
        ILogger<GcsStorage> logger)
    {
        _storageClient = storageClient;
        _configuration = configuration;
        _logger = logger;

        _bucketName = configuration["GCP:BucketName"] ?? throw new Exception("GCP:BucketName not configured");
    }

    public async Task<string> UploadAsync(byte[] bytes, string contentType, string folder)
    {
        try
        {
            var fileName = $"{folder}/{Guid.NewGuid()}{FileStorageDefaults.ExtensionFor(contentType)}";

            _logger.LogInformation("Uploading image to GCS: {FileName}", fileName);

            // Try to upload with public ACL first (for refinement images)
            var makePublic = folder == "refinements";

            try
            {
                var options = makePublic
                    ? new UploadObjectOptions { PredefinedAcl = PredefinedObjectAcl.PublicRead }
                    : null;

                await _storageClient.UploadObjectAsync(
                    bucket: _bucketName,
                    objectName: fileName,
                    contentType: contentType,
                    source: new MemoryStream(bytes),
                    options: options);

                var publicUrl = $"https://storage.googleapis.com/{_bucketName}/{fileName}";
                _logger.LogInformation("Image uploaded successfully with ACL: {Url}", publicUrl);
                return publicUrl;
            }
            catch (Google.GoogleApiException ex) when (ex.Message.Contains("uniform bucket-level access"))
            {
                // Bucket uses uniform access, retry without ACL
                _logger.LogWarning("Bucket uses uniform access, uploading without ACL");

                await _storageClient.UploadObjectAsync(
                    bucket: _bucketName,
                    objectName: fileName,
                    contentType: contentType,
                    source: new MemoryStream(bytes));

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

    public async Task<Stream?> OpenReadAsync(string pathOrUrl)
    {
        var bytes = await DownloadAsync(pathOrUrl);
        return bytes == null ? null : new MemoryStream(bytes);
    }

    public async Task<byte[]?> DownloadAsync(string pathOrUrl)
    {
        try
        {
            var objectPath = ObjectPath(pathOrUrl);

            using var ms = new MemoryStream();
            await _storageClient.DownloadObjectAsync(_bucketName, objectPath, ms);

            return ms.ToArray();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading image from GCS: {Url}", pathOrUrl);
            return null;
        }
    }

    public async Task DeleteAsync(string pathOrUrl)
    {
        try
        {
            var objectPath = ObjectPath(pathOrUrl);
            await _storageClient.DeleteObjectAsync(_bucketName, objectPath);

            _logger.LogInformation("Image deleted: {FileName}", objectPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting image from GCS: {Url}", pathOrUrl);
        }
    }

    public async Task<bool> ExistsAsync(string pathOrUrl)
    {
        try
        {
            await _storageClient.GetObjectAsync(_bucketName, ObjectPath(pathOrUrl));
            return true;
        }
        catch (Google.GoogleApiException ex) when (ex.HttpStatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    public string GetPublicOrProxyUrl(string pathOrUrl, int expirationMinutes = 60)
    {
        try
        {
            var fileName = ObjectPath(pathOrUrl);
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
            _logger.LogError(ex, "Error generating signed URL for {Url}", pathOrUrl);
            throw;
        }
    }

    private string ObjectPath(string pathOrUrl) =>
        FileStorageDefaults.NormalizeToObjectPath(pathOrUrl, _bucketName);
}
