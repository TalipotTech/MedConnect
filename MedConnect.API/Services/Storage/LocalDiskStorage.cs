namespace MedConnect.API.Services.Storage;

/// <summary>
/// IFileStorage on the local filesystem, rooted at Storage:LocalPath
/// (default ./data/uploads under the content root; on Railway this is the mounted
/// volume path). URLs are RELATIVE proxy paths (/api/images/file/{path}) so records
/// survive domain changes; clients resolve them against their configured API base
/// (DECISIONS #19). Reads still accept the absolute URLs older records contain.
/// </summary>
public class LocalDiskStorage : IFileStorage
{
    private readonly ILogger<LocalDiskStorage> _logger;
    private readonly string _root;

    public LocalDiskStorage(
        IConfiguration configuration,
        IWebHostEnvironment environment,
        ILogger<LocalDiskStorage> logger)
    {
        _logger = logger;

        var configured = configuration["Storage:LocalPath"] ?? "./data/uploads";
        _root = Path.GetFullPath(Path.IsPathRooted(configured)
            ? configured
            : Path.Combine(environment.ContentRootPath, configured));
        Directory.CreateDirectory(_root);

        _logger.LogInformation("LocalDiskStorage rooted at {Root}", _root);
    }

    public async Task<string> UploadAsync(byte[] bytes, string contentType, string folder)
    {
        var objectPath = $"{SanitizeFolder(folder)}/{Guid.NewGuid()}{FileStorageDefaults.ExtensionFor(contentType)}";
        var fullPath = ResolveSafe(objectPath);

        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await File.WriteAllBytesAsync(fullPath, bytes);

        _logger.LogInformation("Stored {Bytes} bytes at {ObjectPath}", bytes.Length, objectPath);
        return $"{FileStorageDefaults.ProxyRoutePrefix}{objectPath}";
    }

    public Task<Stream?> OpenReadAsync(string pathOrUrl)
    {
        var fullPath = ResolveExisting(pathOrUrl);
        return Task.FromResult<Stream?>(fullPath == null ? null : File.OpenRead(fullPath));
    }

    public async Task<byte[]?> DownloadAsync(string pathOrUrl)
    {
        var fullPath = ResolveExisting(pathOrUrl);
        return fullPath == null ? null : await File.ReadAllBytesAsync(fullPath);
    }

    public Task DeleteAsync(string pathOrUrl)
    {
        var fullPath = ResolveExisting(pathOrUrl);
        if (fullPath != null)
        {
            File.Delete(fullPath);
            _logger.LogInformation("Deleted {Path}", pathOrUrl);
        }
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(string pathOrUrl) =>
        Task.FromResult(ResolveExisting(pathOrUrl) != null);

    public string GetPublicOrProxyUrl(string pathOrUrl, int expirationMinutes = 60)
    {
        var objectPath = FileStorageDefaults.NormalizeToObjectPath(pathOrUrl);
        return $"{FileStorageDefaults.ProxyRoutePrefix}{objectPath}";
    }

    private static string SanitizeFolder(string folder)
    {
        var cleaned = string.Join('/', folder
            .Replace('\\', '/')
            .Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Where(s => s != "." && s != ".."));
        return string.IsNullOrEmpty(cleaned) ? "misc" : cleaned;
    }

    /// <summary>Maps an object path onto the root, refusing anything that escapes it.</summary>
    private string ResolveSafe(string objectPath)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_root, objectPath.Replace('/', Path.DirectorySeparatorChar)));
        if (!fullPath.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
            !fullPath.Equals(_root, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Path escapes storage root: {objectPath}");
        }
        return fullPath;
    }

    private string? ResolveExisting(string pathOrUrl)
    {
        var objectPath = FileStorageDefaults.NormalizeToObjectPath(pathOrUrl);
        if (string.IsNullOrEmpty(objectPath))
            return null;

        try
        {
            var fullPath = ResolveSafe(objectPath);
            return File.Exists(fullPath) ? fullPath : null;
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Rejected unsafe storage path: {Path}", pathOrUrl);
            return null;
        }
    }
}
