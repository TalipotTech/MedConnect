namespace MedConnect.API.Services.Storage;

/// <summary>
/// TODO (Phase 3.2, deferred): Cloudflare R2 via its S3-compatible API.
/// Implement with AWSSDK.S3 pointed at the R2 endpoint
/// (https://{accountId}.r2.cloudflarestorage.com, config keys Storage:R2:AccountId /
/// AccessKeyId / SecretAccessKey / Bucket) when the cheap-egress option is needed.
/// Selectable via Storage:Provider=R2 — registering it today is intentional so the
/// flag round-trips; every call fails loudly rather than silently doing nothing.
/// </summary>
public class R2Storage : IFileStorage
{
    public Task<string> UploadAsync(byte[] bytes, string contentType, string folder) =>
        throw new NotImplementedException("R2Storage is not implemented yet — set Storage:Provider to Local or GCS");

    public Task<Stream?> OpenReadAsync(string pathOrUrl) =>
        throw new NotImplementedException("R2Storage is not implemented yet — set Storage:Provider to Local or GCS");

    public Task<byte[]?> DownloadAsync(string pathOrUrl) =>
        throw new NotImplementedException("R2Storage is not implemented yet — set Storage:Provider to Local or GCS");

    public Task DeleteAsync(string pathOrUrl) =>
        throw new NotImplementedException("R2Storage is not implemented yet — set Storage:Provider to Local or GCS");

    public Task<bool> ExistsAsync(string pathOrUrl) =>
        throw new NotImplementedException("R2Storage is not implemented yet — set Storage:Provider to Local or GCS");

    public string GetPublicOrProxyUrl(string pathOrUrl, int expirationMinutes = 60) =>
        throw new NotImplementedException("R2Storage is not implemented yet — set Storage:Provider to Local or GCS");
}
