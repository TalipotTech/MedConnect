using System.Text;
using System.Text.Json;
using MedConnect.API.Data;
using MedConnect.API.Models.MongoDB;
using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Driver;

namespace MedConnect.API.Services;

/// <summary>
/// AI summary for the top of a consultation: a short case summary, likely diagnoses and suggested
/// further treatment, built from what was already read from this record (the latest advanced
/// rescan when there is one) and the patient's other records. The photos are not read again.
/// Uses the configured Gemini Flash model. Names and hospital patient IDs are left out of what is sent.
/// </summary>
public interface IConsultationSummaryService
{
    Task<ConsultationSummaryDocument?> GetLatestAsync(long consultationId);
    Task<ConsultationSummaryDocument> GenerateAsync(long consultationId, long userId);
}

public class ConsultationSummaryService : IConsultationSummaryService
{
    private const int MaxOtherRecords = 5;
    private const int MaxRecordChars = 6000;

    private readonly MedConnectDbContext _context;
    private readonly IMongoDatabase _mongodb;
    private readonly IGeminiApiClient _gemini;
    private readonly ILogger<ConsultationSummaryService> _logger;
    private readonly IMongoCollection<ConsultationSummaryDocument> _summaries;

    public ConsultationSummaryService(
        MedConnectDbContext context,
        IMongoDatabase mongodb,
        IGeminiApiClient gemini,
        ILogger<ConsultationSummaryService> logger)
    {
        _context = context;
        _mongodb = mongodb;
        _gemini = gemini;
        _logger = logger;
        _summaries = mongodb.GetCollection<ConsultationSummaryDocument>("consultation_summaries");
    }

    public async Task<ConsultationSummaryDocument?> GetLatestAsync(long consultationId) =>
        await _summaries.Find(s => s.ConsultationId == consultationId)
            .SortByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync();

    public async Task<ConsultationSummaryDocument> GenerateAsync(long consultationId, long userId)
    {
        var consultation = await _context.Consultations
            .Include(c => c.Patient)
            .FirstOrDefaultAsync(c => c.Id == consultationId)
            ?? throw new KeyNotFoundException($"Consultation {consultationId} not found");

        var (current, usedRescan) = await LoadReadingAsync(consultation.Id, consultation.MongoDocumentId);
        if (current == null)
            throw new InvalidOperationException("Nothing has been read from this record yet");

        // The patient's other records, newest first (reports from other hospitals, lab results...).
        var others = await _context.Consultations
            .Where(c => c.PatientId == consultation.PatientId && c.Id != consultation.Id)
            .OrderByDescending(c => c.CreatedAt)
            .Take(MaxOtherRecords)
            .Select(c => new { c.Id, c.MongoDocumentId, c.CreatedAt })
            .ToListAsync();

        var otherReadings = new List<(SummarySourceRecord Source, BsonDocument Reading)>();
        foreach (var other in others)
        {
            var (reading, _) = await LoadReadingAsync(other.Id, other.MongoDocumentId);
            if (reading == null) continue;
            var doc = reading.GetValue("source_document", BsonNull.Value) as BsonDocument;
            otherReadings.Add((new SummarySourceRecord
            {
                ConsultationId = other.Id,
                Title = Text(doc, "document_title"),
                Facility = Text(doc, "facility_name"),
                Date = Text(doc, "document_date") ?? other.CreatedAt.ToString("yyyy-MM-dd")
            }, reading));
        }

        var prompt = BuildPrompt(consultation.Patient, current, otherReadings);
        var requestBody = new
        {
            contents = new[] { new { role = "user", parts = new[] { new { text = prompt } } } },
            generationConfig = new
            {
                temperature = 0.2,
                maxOutputTokens = 4096,
                responseMimeType = "application/json"
            }
        };

        _logger.LogInformation("Generating AI summary for consultation {ConsultationId} with {Others} other records",
            consultationId, otherReadings.Count);
        var response = await _gemini.GenerateContentAsync(_gemini.FlashModel, requestBody, TimeSpan.FromMinutes(2));
        var summary = ParseSummary(response);

        var document = new ConsultationSummaryDocument
        {
            ConsultationId = consultationId,
            PatientId = consultation.PatientId,
            Summary = summary,
            UsedAdvancedRescan = usedRescan,
            OtherRecords = otherReadings.Select(o => o.Source).ToList(),
            ModelUsed = _gemini.FlashModel,
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow
        };
        await _summaries.InsertOneAsync(document);
        return document;
    }

    /// <summary>
    /// What was read from a record: the latest advanced rescan when there is one, else the first
    /// reading; the document details are taken from the first reading when the rescan lacks them.
    /// Names and the hospital's patient ID are removed.
    /// </summary>
    private async Task<(BsonDocument? Reading, bool UsedRescan)> LoadReadingAsync(long consultationId, string mongoDocumentId)
    {
        BsonDocument? original = null;
        if (ObjectId.TryParse(mongoDocumentId, out var objectId))
        {
            var record = await _mongodb.GetCollection<BsonDocument>("consultation_records")
                .Find(Builders<BsonDocument>.Filter.Eq("_id", objectId))
                .FirstOrDefaultAsync();
            original = record?.GetValue("extracted_data", BsonNull.Value) as BsonDocument;
        }

        var refinement = await _mongodb.GetCollection<BsonDocument>("ocr_refinements")
            .Find(Builders<BsonDocument>.Filter.Eq("consultationId", consultationId))
            .Sort(Builders<BsonDocument>.Sort.Descending("createdAt"))
            .FirstOrDefaultAsync();
        var rescan = refinement?.GetValue("refinedData", BsonNull.Value) as BsonDocument;

        var chosen = (rescan ?? original)?.DeepClone().AsBsonDocument;
        if (chosen == null) return (null, false);

        if (chosen.GetValue("source_document", BsonNull.Value) is not BsonDocument
            && original?.GetValue("source_document", BsonNull.Value) is BsonDocument originalDoc)
        {
            chosen["source_document"] = originalDoc.DeepClone();
        }

        if (chosen.GetValue("patient_info", BsonNull.Value) is BsonDocument info) info.Remove("name");
        if (chosen.GetValue("source_document", BsonNull.Value) is BsonDocument source)
        {
            source.Remove("facility_patient_id");
            source.Remove("facility_address");
        }
        chosen.Remove("ocr_confidence");
        return (chosen, rescan != null);
    }

    private static string? Text(BsonDocument? doc, string key) =>
        doc != null && doc.TryGetValue(key, out var v) && v.IsString && !string.IsNullOrWhiteSpace(v.AsString)
            ? v.AsString.Trim()
            : null;

    private static string Json(BsonDocument reading)
    {
        var json = reading.ToJson(new JsonWriterSettings { OutputMode = JsonOutputMode.RelaxedExtendedJson });
        return json.Length <= MaxRecordChars ? json : json[..MaxRecordChars] + " …(truncated)";
    }

    private static string BuildPrompt(
        Models.Patient? patient,
        BsonDocument current,
        List<(SummarySourceRecord Source, BsonDocument Reading)> others)
    {
        var sb = new StringBuilder();
        sb.AppendLine("You are a clinical decision support assistant for doctors in India (Kerala). Your output is advisory; the treating doctor decides.");
        sb.AppendLine("Below is what was read from a patient's medical document (a consultation note, case sheet, scan report or lab report), and the patient's other recent records. The records can come from different hospitals, labs and dates.");
        sb.AppendLine();

        var demographics = new List<string>();
        if (patient?.DateOfBirth is { } dob)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var age = today.Year - dob.Year - (today < dob.AddYears(today.Year - dob.Year) ? 1 : 0);
            demographics.Add($"{age} years");
        }
        if (!string.IsNullOrWhiteSpace(patient?.Gender)) demographics.Add(patient!.Gender!);
        if (demographics.Count > 0) sb.AppendLine($"REGISTERED PATIENT: {string.Join(", ", demographics)}");
        sb.AppendLine();

        sb.AppendLine("=== THIS RECORD ===");
        sb.AppendLine(Json(current));
        sb.AppendLine();

        if (others.Count > 0)
        {
            sb.AppendLine("=== THE PATIENT'S OTHER RECORDS (newest first) ===");
            for (var i = 0; i < others.Count; i++)
            {
                var s = others[i].Source;
                sb.AppendLine($"-- Record {i + 1}: {s.Title ?? "document"}, {s.Facility ?? "facility not stated"}, {s.Date ?? "date not stated"}");
                sb.AppendLine(Json(others[i].Reading));
            }
            sb.AppendLine();
        }

        sb.AppendLine(@"Return ONLY this JSON object:
{
  ""case_summary"": ""2-4 sentences for the doctor: who the patient is (age/sex), the main problem, key findings and results from this record and, where relevant, the other records"",
  ""likely_diagnoses"": [ { ""name"": ""..."", ""confidence"": 0.0-1.0, ""reasoning"": ""one sentence"" } ],
  ""treatment_suggestions"": [ ""one line each: a concrete next step in management (medicine by generic name or class, procedure, referral, advice)"" ],
  ""tests_to_consider"": [ { ""name"": ""..."", ""priority"": ""Urgent|High|Routine"", ""reason"": ""one line"" } ],
  ""red_flags"": [ ""findings that need urgent attention, if any"" ],
  ""follow_up"": ""when to review and what to check""
}

Rules:
- Base everything on the records. Do not invent findings, values or history. Say so in case_summary when the records are too sparse to judge.
- Up to 3 likely diagnoses, most likely first. If the document already states a diagnosis or impression, include it.
- 3-6 treatment suggestions; tests only when they would change management. Don't repeat a test already reported unless it needs repeating, and say why.
- Mention when a result in another record is old or from a different episode.
- Consider diseases common in India. Plain, concise medical English. Empty lists when nothing applies.");
        return sb.ToString();
    }

    private ConsultationSummary ParseSummary(string response)
    {
        // Gemini: candidates[0].content.parts[*].text (thought parts skipped).
        var text = new StringBuilder();
        using (var doc = JsonDocument.Parse(response))
        {
            if (doc.RootElement.TryGetProperty("candidates", out var candidates) && candidates.GetArrayLength() > 0
                && candidates[0].TryGetProperty("content", out var content)
                && content.TryGetProperty("parts", out var parts))
            {
                foreach (var part in parts.EnumerateArray())
                {
                    if (part.TryGetProperty("thought", out var thought) && thought.ValueKind == JsonValueKind.True) continue;
                    if (part.TryGetProperty("text", out var t)) text.Append(t.GetString());
                }
            }
        }

        var raw = text.ToString();
        var start = raw.IndexOf('{');
        var end = raw.LastIndexOf('}');
        if (start < 0 || end <= start)
        {
            _logger.LogWarning("AI summary response had no JSON object");
            throw new InvalidOperationException("The AI summary came back empty. Try again.");
        }

        try
        {
            return JsonSerializer.Deserialize<ConsultationSummary>(raw[start..(end + 1)],
                       new JsonSerializerOptions
                       {
                           PropertyNameCaseInsensitive = true,
                           NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
                       })
                   ?? throw new InvalidOperationException("The AI summary came back empty. Try again.");
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "AI summary response was not valid JSON");
            throw new InvalidOperationException("The AI summary could not be read. Try again.");
        }
    }
}
