namespace MedConnect.API.Models;

/// <summary>
/// AI Model types for medicine information
/// </summary>
public enum AiModelType
{
    ClaudeHaiku,
    ClaudeSonnet,
    ClaudeOpus,
    GeminiFlash,
    GeminiPro
}

/// <summary>
/// Model configuration with token limits
/// </summary>
public class ModelConfig
{
    public string Name { get; set; } = string.Empty;
    public int MaxTokens { get; set; }
    public string Provider { get; set; } = string.Empty; // "claude" or "gemini"
    public string Description { get; set; } = string.Empty;
    public bool UseSimplifiedPrompt { get; set; } // For lower-tier models
}

/// <summary>
/// Model selection for medicine info requests
/// </summary>
public class MedicineModelSelection
{
    public AiModelType Model { get; set; } = AiModelType.ClaudeHaiku;
    public bool Enhanced { get; set; } = false;
}
