using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Text.Json.Serialization;

namespace MedConnect.API.Models.MongoDB;

/// <summary>
/// The AI summary shown at the top of a consultation: what the record says, likely diagnoses and
/// suggested next steps. Built from the stored reading of this record and the patient's other
/// records (reports from other hospitals and labs), so it never re-reads the photos. Advisory only.
/// </summary>
public class ConsultationSummaryDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [BsonElement("consultation_id")]
    [JsonPropertyName("consultation_id")]
    public long ConsultationId { get; set; }

    [BsonElement("patient_id")]
    [JsonPropertyName("patient_id")]
    public long PatientId { get; set; }

    [BsonElement("summary")]
    [JsonPropertyName("summary")]
    public ConsultationSummary Summary { get; set; } = new();

    /// <summary>True when the latest advanced rescan was used instead of the first reading.</summary>
    [BsonElement("used_advanced_rescan")]
    [JsonPropertyName("used_advanced_rescan")]
    public bool UsedAdvancedRescan { get; set; }

    /// <summary>The patient's other records the summary also considered.</summary>
    [BsonElement("other_records")]
    [JsonPropertyName("other_records")]
    public List<SummarySourceRecord> OtherRecords { get; set; } = new();

    [BsonElement("model_used")]
    [JsonIgnore] // not shown to users
    public string? ModelUsed { get; set; }

    [BsonElement("created_by")]
    [JsonPropertyName("created_by")]
    public long CreatedBy { get; set; }

    [BsonElement("created_at")]
    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class ConsultationSummary
{
    [BsonElement("case_summary")]
    [JsonPropertyName("case_summary")]
    public string? CaseSummary { get; set; }

    [BsonElement("likely_diagnoses")]
    [JsonPropertyName("likely_diagnoses")]
    public List<SummaryDiagnosis> LikelyDiagnoses { get; set; } = new();

    [BsonElement("treatment_suggestions")]
    [JsonPropertyName("treatment_suggestions")]
    public List<string> TreatmentSuggestions { get; set; } = new();

    [BsonElement("tests_to_consider")]
    [JsonPropertyName("tests_to_consider")]
    public List<SummaryTest> TestsToConsider { get; set; } = new();

    [BsonElement("red_flags")]
    [JsonPropertyName("red_flags")]
    public List<string> RedFlags { get; set; } = new();

    [BsonElement("follow_up")]
    [JsonPropertyName("follow_up")]
    public string? FollowUp { get; set; }
}

public class SummaryDiagnosis
{
    [BsonElement("name")]
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [BsonElement("confidence")]
    [JsonPropertyName("confidence")]
    public double? Confidence { get; set; }

    [BsonElement("reasoning")]
    [JsonPropertyName("reasoning")]
    public string? Reasoning { get; set; }
}

public class SummaryTest
{
    [BsonElement("name")]
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [BsonElement("priority")]
    [JsonPropertyName("priority")]
    public string? Priority { get; set; }

    [BsonElement("reason")]
    [JsonPropertyName("reason")]
    public string? Reason { get; set; }
}

public class SummarySourceRecord
{
    [BsonElement("consultation_id")]
    [JsonPropertyName("consultation_id")]
    public long ConsultationId { get; set; }

    [BsonElement("title")]
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [BsonElement("facility")]
    [JsonPropertyName("facility")]
    public string? Facility { get; set; }

    [BsonElement("date")]
    [JsonPropertyName("date")]
    public string? Date { get; set; }
}
