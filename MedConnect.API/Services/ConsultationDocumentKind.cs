using System.Text.RegularExpressions;

namespace MedConnect.API.Services;

/// <summary>
/// What kind of document a consultation record is. Patients bring lab reports and scan reports
/// as well as doctor's notes; all are added through New Consultation.
/// </summary>
public static class ConsultationDocumentKind
{
    public const string LabReport = "lab_report";

    private static readonly string[] Known =
        { "consultation", LabReport, "imaging_report", "discharge_summary", "prescription", "other" };

    // Titles of lab reports, for records read before the document type was kept.
    private static readonly Regex LabTitle = new(
        @"\b(lab|laborator\w*|blood|ha?emogram|cbc|esr|crp|lipid|thyroid|tft|lft|kft|rft|liver function|renal function|kidney function|urine|urinalysis|stool|glucose|sugar|hba1c|bio\s?chem\w*|patholog\w*|ha?ematolog\w*|serolog\w*|culture|electrolytes?|creatinine|vitamin|test report)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>The model's document_type as one of the known values, or null.</summary>
    public static string? Normalize(string? documentType)
    {
        if (string.IsNullOrWhiteSpace(documentType)) return null;
        var value = documentType.Trim().ToLowerInvariant().Replace(' ', '_').Replace('-', '_');
        if (value is "lab" or "lab_result" or "lab_results" or "laboratory_report") value = LabReport;
        return Known.Contains(value) ? value : "other";
    }

    /// <summary>A lab report: by the stored type, else (older records) by its title.</summary>
    public static bool IsLabReport(string? documentType, string? documentTitle) =>
        Normalize(documentType) is { } type
            ? type == LabReport
            : documentTitle != null && LabTitle.IsMatch(documentTitle);
}
