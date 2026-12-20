using System.Globalization;
using System.Security.Claims;
using MedConnect.API.Data;
using MedConnect.API.DTOs;
using MedConnect.API.Models;
using MedConnect.API.Models.MongoDB;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;

namespace MedConnect.API.Services;

/// <summary>
/// Builds a doctor's view of one phone number: the registered patient (if any), prescriptions
/// scanned at any facility or uploaded by the patient or a doctor, lab results, consultations,
/// latest vitals, and demographics read from scans to pre-fill the patient form.
/// </summary>
public interface IPatientLookupService
{
    Task<PatientLookupResponse> LookupByPhoneAsync(string phone, ClaimsPrincipal user);

    /// <summary>Lab reports added through New Consultation for one patient, newest first.</summary>
    Task<List<PatientLabResultItemDto>> GetConsultationLabReportsAsync(long patientId);

    /// <summary>The last 10 digits of a phone number, or null when it has fewer than 10 digits.</summary>
    static string? NormalizePhone(string? phone)
    {
        var digits = new string((phone ?? string.Empty).Where(char.IsDigit).ToArray());
        return digits.Length < 10 ? null : digits[^10..];
    }
}

public class PatientLookupService : IPatientLookupService
{
    private const int MaxItems = 50;

    private readonly MedConnectDbContext _context;
    private readonly IMongoCollection<PrescriptionDocument> _prescriptions;
    private readonly IMongoCollection<PrescriptionDocument> _doctorPrescriptions;
    private readonly IPrescriptionVitalsPolicy _vitalsPolicy;
    private readonly IMongoCollection<ConsultationRecord> _consultationRecords;

    public PatientLookupService(MedConnectDbContext context, IMongoDatabase mongoDatabase, IPrescriptionVitalsPolicy vitalsPolicy)
    {
        _context = context;
        _prescriptions = mongoDatabase.GetCollection<PrescriptionDocument>("prescriptions");
        _doctorPrescriptions = mongoDatabase.GetCollection<PrescriptionDocument>("doctor_prescriptions");
        _vitalsPolicy = vitalsPolicy;
        _consultationRecords = mongoDatabase.GetCollection<ConsultationRecord>("consultation_records");
    }

    /// <summary>Adds the facility and document title read from each consultation's pages.</summary>
    private async Task AddSourceDocumentsAsync(List<PatientConsultationItemDto> items)
    {
        if (items.Count == 0) return;
        try
        {
            var ids = items.Select(i => i.Id).ToList();
            var records = await _consultationRecords
                .Find(Builders<ConsultationRecord>.Filter.In(r => r.ConsultationId, ids))
                .Project(r => new { r.ConsultationId, r.ExtractedData.SourceDocument, r.ExtractedData.DocumentType })
                .ToListAsync();
            var byId = records
                .GroupBy(r => r.ConsultationId)
                .ToDictionary(g => g.Key, g => g.First());
            foreach (var item in items)
            {
                if (!byId.TryGetValue(item.Id, out var record)) continue;
                item.DocumentType = ConsultationDocumentKind.Normalize(record.DocumentType);
                var doc = record.SourceDocument;
                if (doc == null) continue;
                item.FacilityName = doc.FacilityName;
                item.DocumentTitle = doc.DocumentTitle;
                item.DocumentDate = doc.DocumentDate;
            }
        }
        catch
        {
            // The list still shows without the document details.
        }
    }

    public async Task<List<PatientLabResultItemDto>> GetConsultationLabReportsAsync(long patientId) =>
        (await LoadConsultationItemsAsync(patientId))
            .Where(IsLabReport)
            .Select(ToLabResultItem)
            .OrderByDescending(l => l.TestDate)
            .ToList();

    private async Task<List<PatientConsultationItemDto>> LoadConsultationItemsAsync(long patientId)
    {
        var items = (await _context.Consultations.AsNoTracking()
                .Where(c => c.PatientId == patientId)
                .OrderByDescending(c => c.CreatedAt)
                .Take(MaxItems)
                .Select(c => new { c.Id, DoctorName = c.Doctor.FullName, c.CreatedAt, c.SummaryTags })
                .ToListAsync())
            .Select(c => new PatientConsultationItemDto
            {
                Id = c.Id,
                DoctorName = c.DoctorName,
                CreatedAt = c.CreatedAt,
                SummaryTags = c.SummaryTags.Length > 0 ? string.Join(", ", c.SummaryTags) : null
            })
            .ToList();
        await AddSourceDocumentsAsync(items);
        return items;
    }

    private static bool IsLabReport(PatientConsultationItemDto c) =>
        ConsultationDocumentKind.IsLabReport(c.DocumentType, c.DocumentTitle);

    private static PatientLabResultItemDto ToLabResultItem(PatientConsultationItemDto c) => new()
    {
        Id = c.Id,
        ConsultationId = c.Id,
        ResultType = c.DocumentTitle ?? "Lab report",
        TestDate = ParseDate(c.DocumentDate) is { } date
            ? DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc)
            : c.CreatedAt,
        LabName = c.FacilityName
    };

    public async Task<PatientLookupResponse> LookupByPhoneAsync(string phone, ClaimsPrincipal user)
    {
        var last10 = IPatientLookupService.NormalizePhone(phone)
                     ?? throw new ArgumentException("Enter a phone number with at least 10 digits", nameof(phone));
        var response = new PatientLookupResponse { Phone = last10 };

        // 1. Registered patient (phones are stored as typed: "9876543211" or "+919876543211").
        var patient = await _context.Patients.AsNoTracking()
            .Where(p => p.Phone.EndsWith(last10))
            .OrderBy(p => p.Id)
            .FirstOrDefaultAsync();
        if (patient != null) response.Patient = PatientResponse.FromEntity(patient);

        // 2. Facility scans (pharmacy etc.) saved against this phone.
        var facilityRows = await (
                from pp in _context.ProviderPrescriptions.AsNoTracking()
                where pp.PatientPhoneNo != null && pp.PatientPhoneNo.EndsWith(last10)
                join pr in _context.Providers.AsNoTracking() on pp.ProviderId equals pr.Id into prs
                from pr in prs.DefaultIfEmpty()
                orderby pp.CreatedAt descending
                select new
                {
                    pp.MongoDocumentId,
                    pp.PatientName,
                    pp.DoctorName,
                    pp.ClinicName,
                    pp.Status,
                    pp.CreatedAt,
                    ProviderName = pr != null ? pr.BusinessName : null
                })
            .Take(MaxItems)
            .ToListAsync();

        var facilityIds = facilityRows.Select(r => r.MongoDocumentId).ToList();
        var facilityDocs = facilityIds.Count == 0
            ? new Dictionary<string, PrescriptionDocument>()
            : (await _prescriptions.Find(d => facilityIds.Contains(d.Id!)).ToListAsync()).ToDictionary(d => d.Id!);

        var items = new List<(PatientHistoryItemDto Item, PrescriptionDocument Doc, string? ConfirmedName)>();
        foreach (var row in facilityRows)
        {
            if (!facilityDocs.TryGetValue(row.MongoDocumentId, out var doc)) continue;
            var saved = row.Status == "Saved";
            var item = ToItem(doc, "facility", row.ProviderName ?? "Facility scan", row.CreatedAt);
            // Names the pharmacist confirmed win over what the scan read.
            if (saved)
            {
                item.PatientName = row.PatientName ?? item.PatientName;
                item.DoctorName = row.DoctorName ?? item.DoctorName;
                item.ClinicName = row.ClinicName ?? item.ClinicName;
            }
            items.Add((item, doc, saved ? row.PatientName : null));
        }

        // 3. Prescriptions linked to the registered patient: patient uploads and doctor scans.
        if (patient != null)
        {
            var selfDocs = await _prescriptions
                .Find(d => d.PatientId == patient.Id && d.ScanType != "provider")
                .SortByDescending(d => d.CreatedAt).Limit(MaxItems).ToListAsync();
            items.AddRange(selfDocs.Select(d => (ToItem(d, "self", "Patient upload", d.CreatedAt), d, (string?)null)));

            var doctorDocs = await _doctorPrescriptions
                .Find(d => d.PatientId == patient.Id)
                .SortByDescending(d => d.CreatedAt).Limit(MaxItems).ToListAsync();
            items.AddRange(doctorDocs.Select(d => (ToItem(d, "doctor", "Doctor scan", d.CreatedAt), d, (string?)null)));

            response.LabResults = await _context.LabResults.AsNoTracking()
                .Where(l => l.PatientId == patient.Id)
                .OrderByDescending(l => l.TestDate)
                .Take(MaxItems)
                .Select(l => new PatientLabResultItemDto
                {
                    Id = l.Id,
                    ResultType = l.ResultType,
                    TestDate = l.TestDate,
                    LabName = l.Lab != null ? l.Lab.Name : null
                })
                .ToListAsync();

            response.Consultations = await LoadConsultationItemsAsync(patient.Id);

            // Lab reports added through New Consultation are listed with the lab results.
            var labReports = response.Consultations.Where(IsLabReport).ToList();
            if (labReports.Count > 0)
            {
                response.Consultations = response.Consultations.Except(labReports).ToList();
                response.LabResults = response.LabResults
                    .Concat(labReports.Select(ToLabResultItem))
                    .OrderByDescending(l => l.TestDate)
                    .ToList();
            }
        }

        items = items.OrderByDescending(i => i.Item.ScannedAt).ToList();
        response.Prescriptions = items.Select(i => i.Item).ToList();

        // 4. Latest vitals, for roles allowed to see them.
        if (_vitalsPolicy.CanSeeVitals(user, patient?.Id ?? 0))
        {
            var withVitals = items.FirstOrDefault(i => HasVitals(i.Doc.OcrData.Vitals));
            if (withVitals.Doc != null)
            {
                var v = withVitals.Doc.OcrData.Vitals!;
                response.LatestVitals = new PatientLatestVitalsDto
                {
                    Vitals = new PrescriptionVitalsDto
                    {
                        BloodPressure = v.BloodPressure,
                        Pulse = v.Pulse,
                        Temperature = v.Temperature,
                        Weight = v.Weight,
                        SpO2 = v.SpO2
                    },
                    VisitDate = withVitals.Item.VisitDate,
                    ScannedAt = withVitals.Item.ScannedAt,
                    SourceName = withVitals.Item.SourceName
                };
            }
        }
        else
        {
            foreach (var item in response.Prescriptions) item.HasVitals = false;
        }

        // 5. Demographics to pre-fill the patient form: the newest scan that names the patient.
        response.Suggested = Suggest(items.Select(i => (i.Item, i.Doc, i.ConfirmedName)));
        return response;
    }

    private static PatientHistoryItemDto ToItem(PrescriptionDocument doc, string kind, string sourceName, DateTime scannedAt)
    {
        var ocr = doc.OcrData;
        var diagnosis = ocr.DiagnosisList?.Where(d => !string.IsNullOrWhiteSpace(d)).ToList() ?? new List<string>();
        if (diagnosis.Count == 0 && !string.IsNullOrWhiteSpace(ocr.Diagnosis)) diagnosis.Add(ocr.Diagnosis.Trim());

        return new PatientHistoryItemDto
        {
            Id = doc.Id!,
            Kind = kind,
            SourceName = sourceName,
            ScannedAt = scannedAt,
            VisitDate = ocr.PatientInfo?.DateOfVisit ?? ocr.PrescriptionDate,
            PatientName = PrescriptionScanService.CleanName(ocr.PatientInfo?.Name ?? ocr.PatientName, 100),
            DoctorName = PrescriptionScanService.CleanName(ocr.DoctorInfo?.Name ?? ocr.DoctorName, 100),
            ClinicName = PrescriptionScanService.CleanName(ocr.DoctorInfo?.HospitalName, 200),
            Diagnosis = diagnosis,
            MedicineCount = doc.Medicines.Count,
            OcrQuality = ocr.OcrQuality,
            HasVitals = HasVitals(ocr.Vitals)
        };
    }

    private static bool HasVitals(PrescriptionVitalsDocument? v) =>
        v != null && new[] { v.BloodPressure, v.Pulse, v.Temperature, v.Weight, v.SpO2 }.Any(x => !string.IsNullOrWhiteSpace(x));

    private static PatientSuggestionDto? Suggest(IEnumerable<(PatientHistoryItemDto Item, PrescriptionDocument Doc, string? ConfirmedName)> items)
    {
        foreach (var (item, doc, confirmedName) in items)
        {
            var name = confirmedName ?? item.PatientName;
            if (name == null) continue;

            var ocr = doc.OcrData;
            var suggestion = new PatientSuggestionDto
            {
                FullName = name,
                Gender = NormalizeGender(ocr.PatientInfo?.Gender ?? ocr.PatientGender),
                Source = $"{item.SourceName} scan, {item.ScannedAt.ToLocalTime():dd/MM/yyyy}"
            };

            var ageText = ocr.PatientInfo?.Age ?? ocr.PatientAge;
            // First number in the age text: "44", "44 yrs", "44Y" → 44.
            var ageMatch = System.Text.RegularExpressions.Regex.Match(ageText ?? string.Empty, @"\d+");
            if (ageMatch.Success && int.TryParse(ageMatch.Value, out var age) && age is > 0 and < 120)
            {
                suggestion.Age = age;
                suggestion.AgeOnDate = item.VisitDate;
                var onDate = ParseDate(item.VisitDate) ?? DateOnly.FromDateTime(item.ScannedAt);
                suggestion.EstimatedDateOfBirth = onDate.AddYears(-age);
            }
            return suggestion;
        }
        return null;
    }

    private static string? NormalizeGender(string? gender)
    {
        var g = gender?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(g)) return null;
        if (g is "m" or "male" or "man" or "boy") return "Male";
        if (g is "f" or "female" or "woman" or "girl") return "Female";
        return g.StartsWith("male") ? "Male" : g.StartsWith("female") ? "Female" : null;
    }

    private static DateOnly? ParseDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        string[] formats = { "yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "d-M-yyyy", "dd.MM.yyyy", "dd/MM/yy", "d/M/yy" };
        return DateOnly.TryParseExact(value.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d
            : null;
    }
}
