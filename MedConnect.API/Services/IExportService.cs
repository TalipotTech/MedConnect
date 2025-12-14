namespace MedConnect.API.Services;

/// <summary>
/// Service interface for exporting OCR data to various formats
/// </summary>
public interface IExportService
{
    /// <summary>
    /// Export consultation data to PDF
    /// </summary>
    Task<byte[]> ExportConsultationToPdfAsync(ConsultationExtractedData data, string? imageUrl = null);
    
    /// <summary>
    /// Export lab result data to PDF
    /// </summary>
    Task<byte[]> ExportLabResultToPdfAsync(LabResultExtractedData data, string? imageUrl = null);
    
    /// <summary>
    /// Export prescription data to PDF
    /// </summary>
    Task<byte[]> ExportPrescriptionToPdfAsync(PrescriptionExtractedData data, string? imageUrl = null);
    
    /// <summary>
    /// Export consultation data to HL7 FHIR format
    /// </summary>
    Task<string> ExportConsultationToFhirAsync(ConsultationExtractedData data);
    
    /// <summary>
    /// Export lab result data to HL7 FHIR format
    /// </summary>
    Task<string> ExportLabResultToFhirAsync(LabResultExtractedData data);
    
    /// <summary>
    /// Export prescription data to HL7 FHIR format
    /// </summary>
    Task<string> ExportPrescriptionToFhirAsync(PrescriptionExtractedData data);
}
