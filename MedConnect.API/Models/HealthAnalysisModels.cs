namespace MedConnect.API.Models;

/// <summary>
/// Health Analysis Models
/// </summary>
/// 
public class HealthInsights
{
    public string Summary { get; set; } = "";
    public List<string>? LikelyConditions { get; set; }
    public List<HealthAlert> Alerts { get; set; } = new();
    public HealthRecommendations Recommendations { get; set; } = new();
    public string? ExpectedTimeline { get; set; }
}

public class HealthAlert
{
    public string Severity { get; set; } = ""; // high, medium, low
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string? ActionRequired { get; set; }
}

public class HealthRecommendations
{
    public List<string>? Lifestyle { get; set; }
    public List<string>? Dietary { get; set; }
    public List<string>? Activity { get; set; }
    public List<string>? Sleep { get; set; }
    public List<string>? Monitoring { get; set; }
    public List<string>? SeekHelpIf { get; set; }
}
