namespace MedConnect.API.Services.Storage;

/// <summary>
/// Pluggable file storage behind Storage:Provider = Local | GCS | R2 (CLAUDE.md §3).
/// No public-bucket assumption: viewable URLs go through the /api/images/file proxy
/// unless a provider can do better (GCS returns signed URLs, preserving old behavior).
///
/// Methods accept either a storage object path ("prescriptions/abc.jpg") or any URL a
/// previous upload returned (proxy URL, historical storage.googleapis.com URL) — each
/// implementation normalizes to its object path, so records written before the
/// migration keep resolving.
/// </summary>
public interface IFileStorage
{
    /// <summary>Stores the bytes under {folder}/{guid}{ext} and returns the URL to persist in records (renderable by clients).</summary>
    Task<string> UploadAsync(byte[] bytes, string contentType, string folder);

    /// <summary>Opens the object for streaming (the proxy endpoint uses this). Null if not found.</summary>
    Task<Stream?> OpenReadAsync(string pathOrUrl);

    /// <summary>Reads the whole object (OCR and refinement pipelines work on byte[]). Null if not found.</summary>
    Task<byte[]?> DownloadAsync(string pathOrUrl);

    Task DeleteAsync(string pathOrUrl);

    Task<bool> ExistsAsync(string pathOrUrl);

    /// <summary>
    /// URL a client can render: the /api/images/file proxy path (Local), or a
    /// time-limited signed URL where the provider supports it (GCS).
    /// </summary>
    string GetPublicOrProxyUrl(string pathOrUrl, int expirationMinutes = 60);
}

public static class FileStorageDefaults
{
    /// <summary>Route prefix of the proxy endpoint in ImagesController.</summary>
    public const string ProxyRoutePrefix = "/api/images/file/";

    public static string ExtensionFor(string contentType) => contentType.ToLower() switch
    {
        "image/jpeg" or "image/jpg" => ".jpg",
        "image/png" => ".png",
        "image/gif" => ".gif",
        "image/webp" => ".webp",
        "application/pdf" => ".pdf",
        _ => ".jpg"
    };

    public static string ContentTypeFor(string path) => Path.GetExtension(path).ToLower() switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        ".pdf" => "application/pdf",
        _ => "application/octet-stream"
    };

    /// <summary>
    /// Reduces any accepted input (object path, proxy URL, storage.googleapis.com URL)
    /// to a storage object path like "prescriptions/abc.jpg".
    /// </summary>
    public static string NormalizeToObjectPath(string pathOrUrl, string? gcsBucketName = null)
    {
        if (string.IsNullOrWhiteSpace(pathOrUrl))
            return string.Empty;

        var value = pathOrUrl.Trim();

        if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(value);
            var path = Uri.UnescapeDataString(uri.AbsolutePath);

            var proxyIdx = path.IndexOf(ProxyRoutePrefix, StringComparison.OrdinalIgnoreCase);
            if (proxyIdx >= 0)
                return path[(proxyIdx + ProxyRoutePrefix.Length)..];

            // https://storage.googleapis.com/{bucket}/{object} (also signed-URL form)
            if (!string.IsNullOrEmpty(gcsBucketName))
            {
                var bucketPrefix = $"/{gcsBucketName}/";
                if (path.StartsWith(bucketPrefix))
                    return path[bucketPrefix.Length..];
            }

            var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            return segments.Length >= 2 && uri.Host.Contains("storage.googleapis.com")
                ? string.Join("/", segments.Skip(1))   // skip bucket segment
                : path.TrimStart('/');
        }

        // Relative proxy path or plain object path
        if (value.StartsWith(ProxyRoutePrefix, StringComparison.OrdinalIgnoreCase))
            return value[ProxyRoutePrefix.Length..];

        return value.TrimStart('/');
    }
}
