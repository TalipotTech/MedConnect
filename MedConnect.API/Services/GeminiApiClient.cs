using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Google.Apis.Auth.OAuth2;

namespace MedConnect.API.Services;

/// <summary>
/// Single transport for every Gemini generateContent call, switched by
/// Gemini:Mode = ApiKey | VertexAi (CLAUDE.md §3 — provider switches are config flags).
///
/// ApiKey  → https://generativelanguage.googleapis.com (free-tier key from aistudio.google.com/apikey,
///           sent via x-goog-api-key header; no GCP project or billing needed)
/// VertexAi → the original regional aiplatform.googleapis.com endpoint with ADC OAuth
///           (kept compiled so moving back to GCP is a config change)
///
/// Request/response bodies are identical between the two endpoints (same protojson:
/// contents/parts/inline_data, generationConfig, safetySettings, candidates), so
/// callers keep building requests exactly as before.
/// </summary>
public interface IGeminiApiClient
{
    /// <summary>POSTs a generateContent request; returns the raw response JSON. Throws on non-success.</summary>
    Task<string> GenerateContentAsync(string model, object requestBody, TimeSpan? timeout = null);

    /// <summary>Configured fast/OCR model (VertexAI:FlashModel — same key both modes).</summary>
    string FlashModel { get; }

    /// <summary>Configured refinement model (VertexAI:ProModel).</summary>
    string ProModel { get; }
}

public class GeminiApiClient : IGeminiApiClient
{
    public const string DefaultFlashModel = "gemini-3.7-flash";
    public const string DefaultProModel = "gemini-3.1-pro-preview";

    private readonly ILogger<GeminiApiClient> _logger;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly bool _useVertex;
    private readonly string? _apiKey;
    private readonly string? _projectId;
    private readonly string _location;

    public GeminiApiClient(
        IConfiguration configuration,
        ILogger<GeminiApiClient> logger,
        IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        _httpClientFactory = httpClientFactory;

        var mode = configuration["Gemini:Mode"] ?? "ApiKey";
        _useVertex = mode.Equals("VertexAi", StringComparison.OrdinalIgnoreCase);

        _apiKey = configuration["Gemini:ApiKey"];
        _projectId = configuration["GCP:ProjectId"];
        _location = configuration["GCP:Location"] ?? "us-central1";

        FlashModel = configuration["VertexAI:FlashModel"] ?? DefaultFlashModel;
        ProModel = configuration["VertexAI:ProModel"] ?? DefaultProModel;

        _logger.LogInformation("GeminiApiClient initialized: mode={Mode}, flash={Flash}, pro={Pro}",
            _useVertex ? "VertexAi" : "ApiKey", FlashModel, ProModel);
    }

    public string FlashModel { get; }
    public string ProModel { get; }

    public async Task<string> GenerateContentAsync(string model, object requestBody, TimeSpan? timeout = null)
    {
        var jsonRequest = JsonSerializer.Serialize(requestBody, new JsonSerializerOptions
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        });

        var httpClient = _httpClientFactory.CreateClient();
        httpClient.Timeout = timeout ?? TimeSpan.FromSeconds(120);

        string endpoint;
        if (_useVertex)
        {
            if (string.IsNullOrEmpty(_projectId))
                throw new InvalidOperationException("Gemini:Mode=VertexAi requires GCP:ProjectId");

            endpoint = $"https://{_location}-aiplatform.googleapis.com/v1/projects/{_projectId}/locations/{_location}/publishers/google/models/{model}:generateContent";
            var accessToken = await GetVertexAccessTokenAsync();
            httpClient.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
        }
        else
        {
            if (string.IsNullOrEmpty(_apiKey))
                throw new InvalidOperationException(
                    "Gemini:ApiKey not configured (get a free key at aistudio.google.com/apikey; set via user-secrets locally, Gemini__ApiKey env var deployed)");

            endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent";
            httpClient.DefaultRequestHeaders.Add("x-goog-api-key", _apiKey);
        }

        var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");
        var response = await httpClient.PostAsync(endpoint, content);
        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Gemini API error ({Mode}): {StatusCode} - {Response}",
                _useVertex ? "VertexAi" : "ApiKey", response.StatusCode, responseContent);
            throw new Exception($"Gemini API returned {response.StatusCode}: {responseContent}");
        }

        return responseContent;
    }

    private async Task<string> GetVertexAccessTokenAsync()
    {
        try
        {
            var credential = await GoogleCredential.GetApplicationDefaultAsync();

            if (credential.IsCreateScopedRequired)
            {
                credential = credential.CreateScoped("https://www.googleapis.com/auth/cloud-platform");
            }

            return await credential.UnderlyingCredential.GetAccessTokenForRequestAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to obtain access token");
            throw new Exception("Failed to authenticate with Google Cloud", ex);
        }
    }
}
