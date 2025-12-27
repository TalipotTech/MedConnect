using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Text.Json.Serialization;

namespace MedConnect.API.Models.MongoDB;

/// <summary>
/// Comparison document for dual-model AI diagnosis (Gemini vs Claude)
/// Stores results from both models for quality comparison and consensus building
/// </summary>
[BsonIgnoreExtraElements]
public class DiagnosisComparisonDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    [JsonPropertyName("_id")]
    public string? Id { get; set; }

    [BsonElement("diagnosis_version_id")]
    [JsonPropertyName("diagnosis_version_id")]
    public long DiagnosisVersionId { get; set; }

    [BsonElement("consultation_id")]
    [JsonPropertyName("consultation_id")]
    public long ConsultationId { get; set; }

    [BsonElement("gemini_suggestions")]
    [JsonPropertyName("gemini_suggestions")]
    public AiDiagnosisSuggestions? GeminiSuggestions { get; set; }

    [BsonElement("claude_suggestions")]
    [JsonPropertyName("claude_suggestions")]
    public AiDiagnosisSuggestions? ClaudeSuggestions { get; set; }

    [BsonElement("comparison_analysis")]
    [JsonPropertyName("comparison_analysis")]
    public ComparisonAnalysis? ComparisonAnalysis { get; set; }

    [BsonElement("created_at")]
    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; }

    [BsonElement("comparison_status")]
    [JsonPropertyName("comparison_status")]
    public string ComparisonStatus { get; set; } = "completed"; // pending, completed, error
}

/// <summary>
/// Detailed comparison analysis between two AI models
/// </summary>
[BsonIgnoreExtraElements]
public class ComparisonAnalysis
{
    [BsonElement("consensus_diagnoses")]
    [JsonPropertyName("consensus_diagnoses")]
    public List<ConsensusDiagnosis> ConsensusDiagnoses { get; set; } = new();

    [BsonElement("disagreement_areas")]
    [JsonPropertyName("disagreement_areas")]
    public List<DisagreementArea> DisagreementAreas { get; set; } = new();

    [BsonElement("medicine_consensus")]
    [JsonPropertyName("medicine_consensus")]
    public List<MedicineConsensus> MedicineConsensus { get; set; } = new();

    [BsonElement("test_consensus")]
    [JsonPropertyName("test_consensus")]
    public List<TestConsensus> TestConsensus { get; set; } = new();

    [BsonElement("overall_agreement_score")]
    [JsonPropertyName("overall_agreement_score")]
    public double OverallAgreementScore { get; set; } // 0.0 - 1.0

    [BsonElement("confidence_comparison")]
    [JsonPropertyName("confidence_comparison")]
    public ConfidenceComparison? ConfidenceComparison { get; set; }

    [BsonElement("recommendation_summary")]
    [JsonPropertyName("recommendation_summary")]
    public string? RecommendationSummary { get; set; }

    [BsonElement("clinical_decision_support")]
    [JsonPropertyName("clinical_decision_support")]
    public string? ClinicalDecisionSupport { get; set; }
}

/// <summary>
/// Diagnosis agreed upon by both models
/// </summary>
[BsonIgnoreExtraElements]
public class ConsensusDiagnosis
{
    [BsonElement("diagnosis_name")]
    [JsonPropertyName("diagnosis_name")]
    public string DiagnosisName { get; set; } = string.Empty;

    [BsonElement("icd_10_code")]
    [JsonPropertyName("icd_10_code")]
    public string? Icd10Code { get; set; }

    [BsonElement("gemini_confidence")]
    [JsonPropertyName("gemini_confidence")]
    public string? GeminiConfidence { get; set; }

    [BsonElement("claude_confidence")]
    [JsonPropertyName("claude_confidence")]
    public string? ClaudeConfidence { get; set; }

    [BsonElement("consensus_strength")]
    [JsonPropertyName("consensus_strength")]
    public string ConsensusStrength { get; set; } = "moderate"; // strong, moderate, weak

    [BsonElement("combined_reasoning")]
    [JsonPropertyName("combined_reasoning")]
    public string? CombinedReasoning { get; set; }
}

/// <summary>
/// Areas where models disagree
/// </summary>
[BsonIgnoreExtraElements]
public class DisagreementArea
{
    [BsonElement("area_type")]
    [JsonPropertyName("area_type")]
    public string AreaType { get; set; } = string.Empty; // diagnosis, medicine, test, procedure

    [BsonElement("gemini_suggestion")]
    [JsonPropertyName("gemini_suggestion")]
    public string? GeminiSuggestion { get; set; }

    [BsonElement("claude_suggestion")]
    [JsonPropertyName("claude_suggestion")]
    public string? ClaudeSuggestion { get; set; }

    [BsonElement("clinical_significance")]
    [JsonPropertyName("clinical_significance")]
    public string ClinicalSignificance { get; set; } = "moderate"; // high, moderate, low

    [BsonElement("resolution_guidance")]
    [JsonPropertyName("resolution_guidance")]
    public string? ResolutionGuidance { get; set; }
}

/// <summary>
/// Medicine recommendation consensus
/// </summary>
[BsonIgnoreExtraElements]
public class MedicineConsensus
{
    [BsonElement("medicine_name")]
    [JsonPropertyName("medicine_name")]
    public string MedicineName { get; set; } = string.Empty;

    [BsonElement("generic_name")]
    [JsonPropertyName("generic_name")]
    public string? GenericName { get; set; }

    [BsonElement("both_models_agree")]
    [JsonPropertyName("both_models_agree")]
    public bool BothModelsAgree { get; set; }

    [BsonElement("gemini_dosage")]
    [JsonPropertyName("gemini_dosage")]
    public string? GeminiDosage { get; set; }

    [BsonElement("claude_dosage")]
    [JsonPropertyName("claude_dosage")]
    public string? ClaudeDosage { get; set; }

    [BsonElement("safety_score")]
    [JsonPropertyName("safety_score")]
    public double SafetyScore { get; set; } // 0.0 - 1.0

    [BsonElement("recommendation")]
    [JsonPropertyName("recommendation")]
    public string? Recommendation { get; set; }
}

/// <summary>
/// Lab test recommendation consensus
/// </summary>
[BsonIgnoreExtraElements]
public class TestConsensus
{
    [BsonElement("test_name")]
    [JsonPropertyName("test_name")]
    public string TestName { get; set; } = string.Empty;

    [BsonElement("both_models_agree")]
    [JsonPropertyName("both_models_agree")]
    public bool BothModelsAgree { get; set; }

    [BsonElement("gemini_priority")]
    [JsonPropertyName("gemini_priority")]
    public string? GeminiPriority { get; set; }

    [BsonElement("claude_priority")]
    [JsonPropertyName("claude_priority")]
    public string? ClaudePriority { get; set; }

    [BsonElement("clinical_utility")]
    [JsonPropertyName("clinical_utility")]
    public string ClinicalUtility { get; set; } = "moderate"; // high, moderate, low

    [BsonElement("recommendation")]
    [JsonPropertyName("recommendation")]
    public string? Recommendation { get; set; }
}

/// <summary>
/// Confidence level comparison between models
/// </summary>
[BsonIgnoreExtraElements]
public class ConfidenceComparison
{
    [BsonElement("gemini_overall_confidence")]
    [JsonPropertyName("gemini_overall_confidence")]
    public double GeminiOverallConfidence { get; set; }

    [BsonElement("claude_overall_confidence")]
    [JsonPropertyName("claude_overall_confidence")]
    public double ClaudeOverallConfidence { get; set; }

    [BsonElement("confidence_delta")]
    [JsonPropertyName("confidence_delta")]
    public double ConfidenceDelta { get; set; }

    [BsonElement("higher_confidence_model")]
    [JsonPropertyName("higher_confidence_model")]
    public string? HigherConfidenceModel { get; set; } // "gemini", "claude", "equal"

    [BsonElement("interpretation")]
    [JsonPropertyName("interpretation")]
    public string? Interpretation { get; set; }
}
