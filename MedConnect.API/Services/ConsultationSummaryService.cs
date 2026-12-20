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

    /// <summary>The latest health-state analysis of a patient (with Stale set), or null.</summary>
    Task<PatientHealthStateDocument?> GetPatientStateAsync(long patientId);

    /// <summary>Analyses everything read for the patient: current health state and immediate actions.</summary>
    Task<PatientHealthStateDocument> GeneratePatientStateAsync(long patientId, long userId);
}

public class ConsultationSummaryService : IConsultationSummaryService
{
    private const int MaxOtherRecords = 5;
    private const int MaxRecordChars = 6000;
    private const int MaxPatientRecords = 10;
    private const int MaxPatientPrescriptions = 5;

    private readonly MedConnectDbContext _context;
    private readonly IMongoDatabase _mongodb;
    private readonly IGeminiApiClient _gemini;
    private readonly ILogger<ConsultationSummaryService> _logger;
    private readonly IMongoCollection<ConsultationSummaryDocument> _summaries;
    private readonly IMongoCollection<PatientHealthStateDocument> _healthStates;
    private readonly IMongoCollection<PrescriptionDocument> _prescriptions;
    private readonly IMongoCollection<PrescriptionDocument> _doctorPrescriptions;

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
        _healthStates = mongodb.GetCollection<PatientHealthStateDocument>("patient_health_states");
        _prescriptions = mongodb.GetCollection<PrescriptionDocument>("prescriptions");
        _doctorPrescriptions = mongodb.GetCollection<PrescriptionDocument>("doctor_prescriptions");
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
        var summary = ParseJson<ConsultationSummary>(response, "AI summary");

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

    public async Task<PatientHealthStateDocument?> GetPatientStateAsync(long patientId)
    {
        var state = await _healthStates.Find(s => s.PatientId == patientId)
            .SortByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync();
        if (state == null) return null;

        var since = state.CreatedAt;
        var phone = await _context.Patients.Where(p => p.Id == patientId).Select(p => p.Phone).FirstOrDefaultAsync();
        var last10 = IPatientLookupService.NormalizePhone(phone);
        state.Stale =
            await _context.Consultations.AnyAsync(c => c.PatientId == patientId && c.CreatedAt > since)
            || (last10 != null && await _context.ProviderPrescriptions.AnyAsync(pp =>
                pp.PatientPhoneNo != null && pp.PatientPhoneNo.EndsWith(last10) && pp.CreatedAt > since))
            || await _prescriptions.Find(d => d.PatientId == patientId && d.CreatedAt > since).AnyAsync()
            || await _doctorPrescriptions.Find(d => d.PatientId == patientId && d.CreatedAt > since).AnyAsync()
            || await _mongodb.GetCollection<BsonDocument>("ocr_refinements")
                .Find(Builders<BsonDocument>.Filter.Gt("createdAt", since)
                      & Builders<BsonDocument>.Filter.In("consultationId",
                          await _context.Consultations.Where(c => c.PatientId == patientId).Select(c => c.Id).ToListAsync()))
                .AnyAsync();
        return state;
    }

    public async Task<PatientHealthStateDocument> GeneratePatientStateAsync(long patientId, long userId)
    {
        var patient = await _context.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == patientId)
                      ?? throw new KeyNotFoundException($"Patient {patientId} not found");

        // Consultation notes, lab and scan reports, newest first.
        var consultations = await _context.Consultations
            .Where(c => c.PatientId == patientId)
            .OrderByDescending(c => c.CreatedAt)
            .Take(MaxPatientRecords)
            .Select(c => new { c.Id, c.MongoDocumentId, c.CreatedAt })
            .ToListAsync();
        var records = new List<(HealthStateSource Source, BsonDocument Reading)>();
        foreach (var c in consultations)
        {
            var (reading, _) = await LoadReadingAsync(c.Id, c.MongoDocumentId);
            if (reading == null) continue;
            var doc = reading.GetValue("source_document", BsonNull.Value) as BsonDocument;
            records.Add((new HealthStateSource
            {
                Kind = "record",
                Title = Text(doc, "document_title"),
                Facility = Text(doc, "facility_name"),
                Date = Text(doc, "document_date") ?? c.CreatedAt.ToString("yyyy-MM-dd")
            }, reading));
        }

        var prescriptions = await LoadPrescriptionsAsync(patient);
        if (records.Count == 0 && prescriptions.Count == 0)
            throw new InvalidOperationException("There are no records for this patient yet. Add a consultation, report or prescription first.");

        var prompt = BuildPatientStatePrompt(patient, records, prescriptions);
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

        _logger.LogInformation("Generating health state for patient {PatientId} from {Records} records and {Prescriptions} prescriptions",
            patientId, records.Count, prescriptions.Count);
        var response = await _gemini.GenerateContentAsync(_gemini.FlashModel, requestBody, TimeSpan.FromMinutes(2));
        var state = ParseJson<PatientHealthState>(response, "health state analysis");

        var document = new PatientHealthStateDocument
        {
            PatientId = patientId,
            State = state,
            Sources = records.Select(r => r.Source).Concat(prescriptions.Select(p => p.Source)).ToList(),
            ModelUsed = _gemini.FlashModel,
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow
        };
        await _healthStates.InsertOneAsync(document);
        return document;
    }

    /// <summary>
    /// The patient's newest prescriptions from every source (pharmacy scans by phone, patient
    /// uploads, doctor scans): date, diagnosis and medicines only.
    /// </summary>
    private async Task<List<(HealthStateSource Source, string Json)>> LoadPrescriptionsAsync(Models.Patient patient)
    {
        var docs = new List<(PrescriptionDocument Doc, string SourceName)>();
        try
        {
            var last10 = IPatientLookupService.NormalizePhone(patient.Phone);
            if (last10 != null)
            {
                var facility = await (
                        from pp in _context.ProviderPrescriptions.AsNoTracking()
                        where pp.PatientPhoneNo != null && pp.PatientPhoneNo.EndsWith(last10)
                        join pr in _context.Providers.AsNoTracking() on pp.ProviderId equals pr.Id into prs
                        from pr in prs.DefaultIfEmpty()
                        orderby pp.CreatedAt descending
                        select new { pp.MongoDocumentId, ProviderName = pr != null ? pr.BusinessName : null })
                    .Take(MaxPatientPrescriptions)
                    .ToListAsync();
                var ids = facility.Select(f => f.MongoDocumentId).ToList();
                var found = ids.Count == 0
                    ? new List<PrescriptionDocument>()
                    : await _prescriptions.Find(d => ids.Contains(d.Id!)).ToListAsync();
                foreach (var f in facility)
                {
                    var doc = found.FirstOrDefault(d => d.Id == f.MongoDocumentId);
                    if (doc != null) docs.Add((doc, f.ProviderName ?? "Pharmacy scan"));
                }
            }

            var own = await _prescriptions.Find(d => d.PatientId == patient.Id && d.ScanType != "provider")
                .SortByDescending(d => d.CreatedAt).Limit(MaxPatientPrescriptions).ToListAsync();
            docs.AddRange(own.Select(d => (d, "Patient upload")));
            var doctor = await _doctorPrescriptions.Find(d => d.PatientId == patient.Id)
                .SortByDescending(d => d.CreatedAt).Limit(MaxPatientPrescriptions).ToListAsync();
            docs.AddRange(doctor.Select(d => (d, "Doctor scan")));
        }
        catch (Exception ex)
        {
            // The analysis still runs on the consultation records.
            _logger.LogWarning(ex, "Could not load prescriptions for patient {PatientId}", patient.Id);
        }

        return docs
            .GroupBy(d => d.Doc.Id).Select(g => g.First())
            .OrderByDescending(d => d.Doc.CreatedAt)
            .Take(MaxPatientPrescriptions)
            .Select(d =>
            {
                var ocr = d.Doc.OcrData;
                var date = ocr.PatientInfo?.DateOfVisit ?? ocr.PrescriptionDate ?? d.Doc.CreatedAt.ToString("yyyy-MM-dd");
                var diagnosis = ocr.DiagnosisList?.Where(x => !string.IsNullOrWhiteSpace(x)).ToList() ?? new List<string>();
                if (diagnosis.Count == 0 && !string.IsNullOrWhiteSpace(ocr.Diagnosis)) diagnosis.Add(ocr.Diagnosis.Trim());
                var json = JsonSerializer.Serialize(new
                {
                    date,
                    clinic = ocr.DoctorInfo?.HospitalName,
                    diagnosis,
                    vitals = ocr.Vitals == null ? null : new
                    {
                        bp = ocr.Vitals.BloodPressure,
                        pulse = ocr.Vitals.Pulse,
                        temperature = ocr.Vitals.Temperature,
                        weight = ocr.Vitals.Weight,
                        spo2 = ocr.Vitals.SpO2
                    },
                    medicines = d.Doc.Medicines.Select(m => string.Join(" ",
                        new[] { m.Name, m.Dosage, m.Frequency, m.Duration }.Where(x => !string.IsNullOrWhiteSpace(x))))
                });
                return (new HealthStateSource
                {
                    Kind = "prescription",
                    Title = "Prescription",
                    Facility = ocr.DoctorInfo?.HospitalName ?? d.SourceName,
                    Date = date
                }, json.Length <= MaxRecordChars ? json : json[..MaxRecordChars]);
            })
            .ToList();
    }

    private static string BuildPatientStatePrompt(
        Models.Patient patient,
        List<(HealthStateSource Source, BsonDocument Reading)> records,
        List<(HealthStateSource Source, string Json)> prescriptions)
    {
        var sb = new StringBuilder();
        sb.AppendLine("You are a clinical decision support assistant for doctors in India (Kerala). Your output is advisory; the treating doctor decides.");
        sb.AppendLine("Below is everything read so far for one patient: consultation notes, lab and scan reports and prescriptions, from different hospitals, labs, pharmacies and dates.");
        sb.AppendLine($"TODAY: {DateTime.UtcNow:yyyy-MM-dd}");

        var demographics = new List<string>();
        if (patient.DateOfBirth is { } dob)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var age = today.Year - dob.Year - (today < dob.AddYears(today.Year - dob.Year) ? 1 : 0);
            demographics.Add($"{age} years");
        }
        if (!string.IsNullOrWhiteSpace(patient.Gender)) demographics.Add(patient.Gender!);
        if (!string.IsNullOrWhiteSpace(patient.BloodGroup)) demographics.Add($"blood group {patient.BloodGroup}");
        if (demographics.Count > 0) sb.AppendLine($"REGISTERED PATIENT: {string.Join(", ", demographics)}");
        sb.AppendLine();

        if (records.Count > 0)
        {
            sb.AppendLine("=== RECORDS (newest first) ===");
            for (var i = 0; i < records.Count; i++)
            {
                var s = records[i].Source;
                sb.AppendLine($"-- Record {i + 1}: {s.Title ?? "document"}, {s.Facility ?? "facility not stated"}, {s.Date ?? "date not stated"}");
                sb.AppendLine(Json(records[i].Reading));
            }
            sb.AppendLine();
        }
        if (prescriptions.Count > 0)
        {
            sb.AppendLine("=== PRESCRIPTIONS (newest first) ===");
            foreach (var p in prescriptions) sb.AppendLine(p.Json);
            sb.AppendLine();
        }

        sb.AppendLine(@"Return ONLY this JSON object:
{
  ""status"": ""stable | needs_attention | urgent"",
  ""headline"": ""one line for the doctor, e.g. 'Anaemia with low Hb on the latest report; needs review this week'"",
  ""current_state"": ""2-4 sentences: the patient's health now, putting the latest findings and results together and noting what has changed over time"",
  ""active_problems"": [ { ""name"": ""..."", ""status"": ""active | improving | controlled | resolved?"", ""since"": ""date or period if known"" } ],
  ""current_medicines"": [ ""medicine and dose from the latest prescriptions that are probably still being taken"" ],
  ""immediate_actions"": [ { ""action"": ""a concrete step for the doctor now"", ""priority"": ""Urgent|High|Routine"", ""reason"": ""one line"" } ],
  ""red_flags"": [ ""findings that need urgent attention, if any"" ],
  ""follow_up"": ""when the patient should be seen next and what to check"",
  ""patient_message"": ""2-4 short sentences in simple English for the patient, as a WhatsApp message from their doctor's clinic""
}

Rules:
- Base everything on the records. Do not invent findings, values or history. Say so when the records are too sparse or too old to judge.
- status: urgent only for findings that need care within a day or two; needs_attention when something should be reviewed or acted on; stable otherwise.
- Weigh the dates: the newest results describe the current state; say when the latest record is old.
- Up to 5 active problems and 1-5 immediate actions, most important first. Don't suggest repeating a test that was recently reported unless needed, and say why.
- Consider diseases common in India. Plain, concise medical English.
- patient_message: no name, no diagnosis stated as certain, no medicine doses, no alarming words. Say what needs attention in plain words and invite them to visit or book a review when an action is needed. If nothing is needed, a short reassurance and when to come back.
- Empty lists when nothing applies.");
        return sb.ToString();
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

    private T ParseJson<T>(string response, string what) where T : class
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
            _logger.LogWarning("{What} response had no JSON object", what);
            throw new InvalidOperationException($"The {what} came back empty. Try again.");
        }

        try
        {
            return JsonSerializer.Deserialize<T>(raw[start..(end + 1)],
                       new JsonSerializerOptions
                       {
                           PropertyNameCaseInsensitive = true,
                           NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
                       })
                   ?? throw new InvalidOperationException($"The {what} came back empty. Try again.");
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "{What} response was not valid JSON", what);
            throw new InvalidOperationException($"The {what} could not be read. Try again.");
        }
    }
}
