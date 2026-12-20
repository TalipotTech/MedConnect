using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Text.Json.Serialization;

namespace MedConnect.API.Models.MongoDB;

/// <summary>
/// The AI analysis at the top of a doctor's patient dashboard: the patient's current health state
/// and the actions needed now, built from everything already read for the patient (consultation
/// notes, lab and scan reports from any facility, prescriptions). Advisory only.
/// The patient message is plain-language text meant for a WhatsApp alert later.
/// </summary>
public class PatientHealthStateDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [BsonElement("patient_id")]
    [JsonPropertyName("patient_id")]
    public long PatientId { get; set; }

    [BsonElement("state")]
    [JsonPropertyName("state")]
    public PatientHealthState State { get; set; } = new();

    /// <summary>The records the analysis was based on.</summary>
    [BsonElement("sources")]
    [JsonPropertyName("sources")]
    public List<HealthStateSource> Sources { get; set; } = new();

    [BsonElement("model_used")]
    [JsonIgnore] // not shown to users
    public string? ModelUsed { get; set; }

    [BsonElement("created_by")]
    [JsonPropertyName("created_by")]
    public long CreatedBy { get; set; }

    [BsonElement("created_at")]
    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>True when records were added after this analysis was made (worked out when read).</summary>
    [BsonIgnore]
    [JsonPropertyName("stale")]
    public bool Stale { get; set; }
}

public class PatientHealthState
{
    /// <summary>"stable", "needs_attention" or "urgent".</summary>
    [BsonElement("status")]
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [BsonElement("headline")]
    [JsonPropertyName("headline")]
    public string? Headline { get; set; }

    [BsonElement("current_state")]
    [JsonPropertyName("current_state")]
    public string? CurrentState { get; set; }

    [BsonElement("active_problems")]
    [JsonPropertyName("active_problems")]
    public List<HealthProblem> ActiveProblems { get; set; } = new();

    [BsonElement("current_medicines")]
    [JsonPropertyName("current_medicines")]
    public List<string> CurrentMedicines { get; set; } = new();

    [BsonElement("immediate_actions")]
    [JsonPropertyName("immediate_actions")]
    public List<HealthAction> ImmediateActions { get; set; } = new();

    [BsonElement("red_flags")]
    [JsonPropertyName("red_flags")]
    public List<string> RedFlags { get; set; } = new();

    [BsonElement("follow_up")]
    [JsonPropertyName("follow_up")]
    public string? FollowUp { get; set; }

    /// <summary>Short plain-language message for the patient (for a WhatsApp alert later).</summary>
    [BsonElement("patient_message")]
    [JsonPropertyName("patient_message")]
    public string? PatientMessage { get; set; }
}

public class HealthProblem
{
    [BsonElement("name")]
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>e.g. "active", "improving", "controlled", "resolved?"</summary>
    [BsonElement("status")]
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [BsonElement("since")]
    [JsonPropertyName("since")]
    public string? Since { get; set; }
}

public class HealthAction
{
    [BsonElement("action")]
    [JsonPropertyName("action")]
    public string? Action { get; set; }

    /// <summary>"Urgent", "High" or "Routine".</summary>
    [BsonElement("priority")]
    [JsonPropertyName("priority")]
    public string? Priority { get; set; }

    [BsonElement("reason")]
    [JsonPropertyName("reason")]
    public string? Reason { get; set; }
}

public class HealthStateSource
{
    /// <summary>"record" (consultation note, lab or scan report) or "prescription".</summary>
    [BsonElement("kind")]
    [JsonPropertyName("kind")]
    public string Kind { get; set; } = "record";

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
