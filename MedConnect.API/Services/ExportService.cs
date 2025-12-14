using System.Text;
using System.Text.Json;

namespace MedConnect.API.Services;

/// <summary>
/// Export OCR data to PDF and HL7 FHIR formats
/// Note: This is a simplified implementation. For production, use QuestPDF for PDF and Hl7.Fhir.R4 for FHIR.
/// </summary>
public class ExportService : IExportService
{
    private readonly ILogger<ExportService> _logger;
    
    public ExportService(ILogger<ExportService> logger)
    {
        _logger = logger;
    }
    
    // ========================================================================
    // PDF EXPORT METHODS
    // ========================================================================
    
    public async Task<byte[]> ExportConsultationToPdfAsync(ConsultationExtractedData data, string? imageUrl = null)
    {
        // TODO: Implement using QuestPDF or iTextSharp
        // For now, return HTML-based "PDF" as proof of concept
        var html = GenerateConsultationHtml(data, imageUrl);
        return await Task.FromResult(Encoding.UTF8.GetBytes(html));
    }
    
    public async Task<byte[]> ExportLabResultToPdfAsync(LabResultExtractedData data, string? imageUrl = null)
    {
        var html = GenerateLabResultHtml(data, imageUrl);
        return await Task.FromResult(Encoding.UTF8.GetBytes(html));
    }
    
    public async Task<byte[]> ExportPrescriptionToPdfAsync(PrescriptionExtractedData data, string? imageUrl = null)
    {
        var html = GeneratePrescriptionHtml(data, imageUrl);
        return await Task.FromResult(Encoding.UTF8.GetBytes(html));
    }
    
    // ========================================================================
    // HL7 FHIR EXPORT METHODS
    // ========================================================================
    
    public async Task<string> ExportConsultationToFhirAsync(ConsultationExtractedData data)
    {
        // FHIR R4 Encounter resource
        var fhir = new
        {
            resourceType = "Encounter",
            id = Guid.NewGuid().ToString(),
            status = "finished",
            @class = new
            {
                system = "http://terminology.hl7.org/CodeSystem/v3-ActCode",
                code = "AMB",
                display = "ambulatory"
            },
            subject = new
            {
                display = data.PatientInfo?.Name ?? "Unknown Patient"
            },
            period = new
            {
                start = data.PatientInfo?.DateOfVisit ?? DateTime.UtcNow.ToString("yyyy-MM-dd")
            },
            reasonCode = data.Diagnosis?.Select(d => new
            {
                text = d
            }).ToArray(),
            extension = new object[]
            {
                new
                {
                    url = "http://medconnect.com/fhir/ocr-confidence",
                    valueDecimal = data.OcrConfidence
                },
                new
                {
                    url = "http://medconnect.com/fhir/chief-complaint",
                    valueString = data.ChiefComplaint
                }
            }
        };
        
        return await Task.FromResult(JsonSerializer.Serialize(fhir, new JsonSerializerOptions 
        { 
            WriteIndented = true 
        }));
    }
    
    public async Task<string> ExportLabResultToFhirAsync(LabResultExtractedData data)
    {
        // FHIR R4 DiagnosticReport resource
        var fhir = new
        {
            resourceType = "DiagnosticReport",
            id = Guid.NewGuid().ToString(),
            status = "final",
            code = new
            {
                text = "Laboratory Test Results"
            },
            subject = new
            {
                display = data.PatientName ?? "Unknown Patient"
            },
            effectiveDateTime = data.TestDate ?? DateTime.UtcNow.ToString("yyyy-MM-dd"),
            result = data.Parameters?.Select(r => new
            {
                type = "Observation",
                code = new { text = r.TestName },
                valueQuantity = new
                {
                    value = r.Value,
                    unit = r.Unit
                },
                referenceRange = new[]
                {
                    new
                    {
                        text = r.ReferenceRange
                    }
                }
            }).ToArray()
        };
        
        return await Task.FromResult(JsonSerializer.Serialize(fhir, new JsonSerializerOptions 
        { 
            WriteIndented = true 
        }));
    }
    
    public async Task<string> ExportPrescriptionToFhirAsync(PrescriptionExtractedData data)
    {
        // FHIR R4 MedicationRequest resource
        var fhir = new
        {
            resourceType = "Bundle",
            type = "collection",
            entry = data.Medicines?.Select(med => new
            {
                resource = new
                {
                    resourceType = "MedicationRequest",
                    id = Guid.NewGuid().ToString(),
                    status = "active",
                    intent = "order",
                    medicationCodeableConcept = new
                    {
                        text = med.DrugName ?? med.BrandName
                    },
                    subject = new
                    {
                        display = "Patient"
                    },
                    dosageInstruction = new[]
                    {
                        new
                        {
                            text = $"{med.Strength} {med.Frequency} for {med.Duration}",
                            timing = new
                            {
                                repeat = new
                                {
                                    frequency = med.Frequency
                                }
                            },
                            doseAndRate = new[]
                            {
                                new
                                {
                                    doseQuantity = new
                                    {
                                        value = med.Strength
                                    }
                                }
                            }
                        }
                    }
                }
            }).ToArray()
        };
        
        return await Task.FromResult(JsonSerializer.Serialize(fhir, new JsonSerializerOptions 
        { 
            WriteIndented = true 
        }));
    }
    
    // ========================================================================
    // HTML GENERATION HELPERS (for PDF conversion)
    // ========================================================================
    
    private string GenerateConsultationHtml(ConsultationExtractedData data, string? imageUrl)
    {
        return $@"<!DOCTYPE html>
<html>
<head>
    <meta charset='UTF-8'>
    <title>Consultation Report</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 40px; }}
        h1 {{ color: #2c3e50; border-bottom: 2px solid #3498db; }}
        .section {{ margin: 20px 0; }}
        .label {{ font-weight: bold; color: #34495e; }}
        .watermark {{ color: #95a5a6; font-size: 10px; text-align: center; margin-top: 40px; }}
    </style>
</head>
<body>
    <h1>CONSULTATION REPORT</h1>
    
    <div class='section'>
        <p class='label'>Patient Name:</p>
        <p>{data.PatientInfo?.Name ?? "N/A"}</p>
        
        <p class='label'>Age:</p>
        <p>{data.PatientInfo?.Age ?? "N/A"}</p>
        
        <p class='label'>Gender:</p>
        <p>{data.PatientInfo?.Gender ?? "N/A"}</p>
        
        <p class='label'>Date of Visit:</p>
        <p>{data.PatientInfo?.DateOfVisit ?? "N/A"}</p>
    </div>
    
    <div class='section'>
        <p class='label'>Vitals:</p>
        <p>BP: {data.Vitals?.BloodPressure ?? "N/A"} | 
           Temp: {data.Vitals?.Temperature ?? "N/A"} | 
           Pulse: {data.Vitals?.Pulse ?? "N/A"}</p>
    </div>
    
    <div class='section'>
        <p class='label'>Chief Complaint:</p>
        <p>{data.ChiefComplaint ?? "N/A"}</p>
    </div>
    
    <div class='section'>
        <p class='label'>Diagnosis:</p>
        <p>{string.Join(", ", data.Diagnosis ?? new List<string>())}</p>
    </div>
    
    <div class='section'>
        <p class='label'>Clinical Notes:</p>
        <p>{data.ClinicalNotes ?? "N/A"}</p>
    </div>
    
    <div class='watermark'>
        Generated by MedConnect OCR System | {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC
        {(imageUrl != null ? $"<br>Source: {imageUrl}" : "")}
    </div>
</body>
</html>";
    }
    
    private string GenerateLabResultHtml(LabResultExtractedData data, string? imageUrl)
    {
        var resultsHtml = string.Join("", data.Parameters?.Select(r => $@"
        <tr>
            <td>{r.TestName}</td>
            <td>{r.Value}</td>
            <td>{r.Unit}</td>
            <td>{r.ReferenceRange}</td>
        </tr>") ?? new[] { "" });
        
        return $@"<!DOCTYPE html>
<html>
<head>
    <meta charset='UTF-8'>
    <title>Lab Result Report</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 40px; }}
        h1 {{ color: #2c3e50; border-bottom: 2px solid #3498db; }}
        table {{ width: 100%; border-collapse: collapse; margin: 20px 0; }}
        th, td {{ border: 1px solid #ddd; padding: 12px; text-align: left; }}
        th {{ background-color: #3498db; color: white; }}
        .watermark {{ color: #95a5a6; font-size: 10px; text-align: center; margin-top: 40px; }}
    </style>
</head>
<body>
    <h1>LABORATORY TEST RESULTS</h1>
    
    <p><strong>Patient:</strong> {data.PatientName ?? "N/A"}</p>
    <p><strong>Test Date:</strong> {data.TestDate ?? "N/A"}</p>
    <p><strong>Lab Name:</strong> {data.LabName ?? "N/A"}</p>
    
    <table>
        <thead>
            <tr>
                <th>Test Name</th>
                <th>Value</th>
                <th>Unit</th>
                <th>Reference Range</th>
            </tr>
        </thead>
        <tbody>
            {resultsHtml}
        </tbody>
    </table>
    
    <div class='watermark'>
        Generated by MedConnect OCR System | {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC
        {(imageUrl != null ? $"<br>Source: {imageUrl}" : "")}
    </div>
</body>
</html>";
    }
    
    private string GeneratePrescriptionHtml(PrescriptionExtractedData data, string? imageUrl)
    {
        var medicationsHtml = string.Join("", data.Medicines?.Select(m => $@"
        <tr>
            <td>{m.DrugName ?? m.BrandName}</td>
            <td>{m.Strength}</td>
            <td>{m.Frequency}</td>
            <td>{m.Duration}</td>
            <td>{m.Instructions}</td>
        </tr>") ?? new[] { "" });
        
        return $@"<!DOCTYPE html>
<html>
<head>
    <meta charset='UTF-8'>
    <title>Prescription</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 40px; }}
        h1 {{ color: #2c3e50; border-bottom: 2px solid #3498db; }}
        table {{ width: 100%; border-collapse: collapse; margin: 20px 0; }}
        th, td {{ border: 1px solid #ddd; padding: 12px; text-align: left; }}
        th {{ background-color: #3498db; color: white; }}
        .watermark {{ color: #95a5a6; font-size: 10px; text-align: center; margin-top: 40px; }}
    </style>
</head>
<body>
    <h1>PRESCRIPTION</h1>
    
    <p><strong>Patient:</strong> N/A</p>
    <p><strong>Doctor:</strong> N/A</p>
    <p><strong>Date:</strong> N/A</p>
    
    <table>
        <thead>
            <tr>
                <th>Medicine</th>
                <th>Dosage</th>
                <th>Frequency</th>
                <th>Duration</th>
                <th>Instructions</th>
            </tr>
        </thead>
        <tbody>
            {medicationsHtml}
        </tbody>
    </table>
    
    <p><strong>Additional Instructions:</strong> {data.AdditionalInstructions ?? "N/A"}</p>
    <p><strong>Diet Advice:</strong> {data.DietAdvice ?? "N/A"}</p>
    <p><strong>Follow Up:</strong> {data.FollowUp ?? "N/A"}</p>
    
    <div class='watermark'>
        Generated by MedConnect OCR System | {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC
        {(imageUrl != null ? $"<br>Source: {imageUrl}" : "")}
        <br><strong>⚠️ This is a digitized copy. Verify with original prescription.</strong>
    </div>
</body>
</html>";
    }
}
