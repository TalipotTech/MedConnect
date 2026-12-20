namespace MedConnect.API.DTOs;

/// <summary>
/// Everything known about a phone number across facilities, for a doctor's patient dashboard
/// (GET api/patients/lookup?phone=...).
/// </summary>
public class PatientLookupResponse
{
    /// <summary>The phone searched for, as its last 10 digits.</summary>
    public string Phone { get; set; } = string.Empty;

    /// <summary>The registered patient with this phone, or null when none is registered yet.</summary>
    public PatientResponse? Patient { get; set; }

    /// <summary>Demographics read from scans, to pre-fill the patient form. Null when nothing was found.</summary>
    public PatientSuggestionDto? Suggested { get; set; }

    /// <summary>Vitals from the newest scan that has any (only for roles allowed to see vitals).</summary>
    public PatientLatestVitalsDto? LatestVitals { get; set; }

    /// <summary>Prescriptions from every facility and source, newest first.</summary>
    public List<PatientHistoryItemDto> Prescriptions { get; set; } = new();

    public List<PatientLabResultItemDto> LabResults { get; set; } = new();

    public List<PatientConsultationItemDto> Consultations { get; set; } = new();
}

public class PatientSuggestionDto
{
    public string? FullName { get; set; }
    /// <summary>"Male", "Female" or "Other" (the values the patient form accepts).</summary>
    public string? Gender { get; set; }
    /// <summary>Age as written on the prescription.</summary>
    public int? Age { get; set; }
    /// <summary>The visit date that age refers to.</summary>
    public string? AgeOnDate { get; set; }
    /// <summary>Visit date minus age: an estimate the doctor should check.</summary>
    public DateOnly? EstimatedDateOfBirth { get; set; }
    /// <summary>Where the details came from, e.g. "MedPlus Pharmacy scan, 18/12/2026".</summary>
    public string? Source { get; set; }
}

public class PatientLatestVitalsDto
{
    public PrescriptionVitalsDto Vitals { get; set; } = new();
    public string? VisitDate { get; set; }
    public DateTime ScannedAt { get; set; }
    public string? SourceName { get; set; }
}

public class PatientHistoryItemDto
{
    /// <summary>MongoDB id of the prescription document.</summary>
    public string Id { get; set; } = string.Empty;
    /// <summary>"facility" (pharmacy/lab scan), "self" (patient upload) or "doctor" (doctor scan) — decides which screen opens it.</summary>
    public string Kind { get; set; } = "facility";
    public string SourceName { get; set; } = string.Empty;
    public DateTime ScannedAt { get; set; }
    public string? VisitDate { get; set; }
    public string? PatientName { get; set; }
    public string? DoctorName { get; set; }
    public string? ClinicName { get; set; }
    public List<string> Diagnosis { get; set; } = new();
    public int MedicineCount { get; set; }
    public string? OcrQuality { get; set; }
    public bool HasVitals { get; set; }
}

public class PatientLabResultItemDto
{
    public long Id { get; set; }
    /// <summary>Set when the report was added through New Consultation: opens that consultation.</summary>
    public long? ConsultationId { get; set; }
    public string ResultType { get; set; } = string.Empty;
    public DateTime TestDate { get; set; }
    public string? LabName { get; set; }
}

public class PatientConsultationItemDto
{
    public long Id { get; set; }
    public string? DoctorName { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? SummaryTags { get; set; }

    /// <summary>From the document itself: which facility issued it and what it is.</summary>
    public string? FacilityName { get; set; }
    public string? DocumentTitle { get; set; }
    public string? DocumentDate { get; set; }
    /// <summary>consultation, lab_report, imaging_report, discharge_summary, prescription or other; null for older records.</summary>
    public string? DocumentType { get; set; }
}
