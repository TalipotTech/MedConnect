using MedConnect.API.DTOs;
using MedConnect.API.Models;
using MedConnect.API.Models.MongoDB;
using MedConnect.API.Data;
using MongoDB.Driver;
using Microsoft.EntityFrameworkCore;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using MedConnect.API.Services.Storage;

namespace MedConnect.API.Services.Doctor;

/// <summary>
/// Doctor-specific prescription service
/// OCR: configured Gemini flash model (scan) and pro model (refinement), VertexAI:FlashModel / ProModel - same as pharmacy
/// Medicine Info: configured advanced model (Prescriptions:EnhancedMedicineModel, via the enhanced medicine endpoint)
/// </summary>
public interface IDoctorPrescriptionService
{
    Task<ScannedPrescriptionResponse> ProcessDoctorScanAsync(long doctorId, long patientId, long? consultationId, byte[] imageBytes, string contentType);
    Task<ScannedPrescriptionResponse> GetPrescriptionByIdAsync(string prescriptionId);
    Task<List<ScannedPrescriptionListItemDto>> GetDoctorPrescriptionsAsync(long doctorId);
    Task<List<ScannedPrescriptionListItemDto>> GetPatientDoctorScansAsync(long patientId);
    Task<ScannedPrescriptionResponse> RefinePrescriptionAsync(string prescriptionId, RefineRegionRequest refineRequest);
}

public class DoctorPrescriptionService : IDoctorPrescriptionService
{
    private readonly IGeminiOcrService _ocrService;
    private readonly IGeminiApiClient _geminiClient;
    private readonly IFileStorage _storageService;
    private readonly IMedicineInfoService _medicineService;
    private readonly IMongoDatabase _mongoDatabase;
    private readonly MedConnectDbContext _context;
    private readonly ILogger<DoctorPrescriptionService> _logger;
    private readonly IMongoCollection<PrescriptionDocument> _prescriptions;

    public DoctorPrescriptionService(
        IGeminiOcrService ocrService,
        IGeminiApiClient geminiClient,
        IFileStorage storageService,
        IMedicineInfoService medicineService,
        IMongoDatabase mongoDatabase,
        MedConnectDbContext context,
        ILogger<DoctorPrescriptionService> logger)
    {
        _ocrService = ocrService;
        _geminiClient = geminiClient;
        _storageService = storageService;
        _medicineService = medicineService;
        _mongoDatabase = mongoDatabase;
        _context = context;
        _logger = logger;
        _prescriptions = _mongoDatabase.GetCollection<PrescriptionDocument>("doctor_prescriptions");
    }

    public async Task<ScannedPrescriptionResponse> ProcessDoctorScanAsync(
        long doctorId,
        long patientId,
        long? consultationId,
        byte[] imageBytes,
        string contentType)
    {
        try
        {
            _logger.LogInformation("Processing doctor prescription scan - Doctor: {DoctorId}, Patient: {PatientId}", 
                doctorId, patientId);

            // Get patient details
            var patient = await _context.Patients.FindAsync(patientId);
            if (patient == null)
            {
                throw new ArgumentException($"Patient with ID {patientId} not found");
            }

            // Get doctor details
            var doctor = await _context.Doctors
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.Id == doctorId);
            
            if (doctor == null)
            {
                throw new ArgumentException($"Doctor with ID {doctorId} not found");
            }

            // Upload image to Cloud Storage (using 'prescriptions' folder for consistency)
            var imageUrl = await _storageService.UploadAsync(imageBytes, contentType, "prescriptions");
            _logger.LogInformation("Uploaded doctor prescription image to: {ImageUrl}", imageUrl);

            // Extract data using the configured Gemini flash model (same as pharmacy workflow)
            var ocrData = await _ocrService.ExtractPrescriptionDataAsync(imageBytes, contentType, _geminiClient.FlashModel);
            _logger.LogInformation("OCR extraction completed with {Model}, found {Count} medicines",
                _geminiClient.FlashModel, ocrData.Medicines?.Count ?? 0);

            // Parse medicines
            var medicines = ParseMedicinesFromOcr(ocrData);

            // Create prescription document
            var prescription = new PrescriptionDocument
            {
                PatientId = patientId,
                DoctorId = doctorId,
                ConsultationId = consultationId,
                ScanType = "doctor",
                ImageUrl = imageUrl,
                OcrData = MapToOcrDocument(ocrData, patient.FullName, doctor.FullName),
                Medicines = medicines,
                Status = "completed", // Doctor scans are immediately completed
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _prescriptions.InsertOneAsync(prescription);
            _logger.LogInformation("Doctor prescription saved with ID: {PrescriptionId}", prescription.Id);

            // Enrich medicines with enhanced analysis asynchronously (configured advanced model)
            _ = Task.Run(async () =>
            {
                try
                {
                    int? patientAge = null;
                    if (patient.DateOfBirth.HasValue)
                    {
                        patientAge = DateTime.Today.Year - patient.DateOfBirth.Value.Year;
                    }
                    else if (int.TryParse(prescription.OcrData.PatientAge, out var age))
                    {
                        patientAge = age;
                    }

                    var enrichedMedicines = await _medicineService.EnrichMedicinesAsync(
                        medicines,
                        patientAge);

                    var update = Builders<PrescriptionDocument>.Update
                        .Set(p => p.Medicines, enrichedMedicines)
                        .Set(p => p.UpdatedAt, DateTime.UtcNow);

                    await _prescriptions.UpdateOneAsync(p => p.Id == prescription.Id, update);
                    _logger.LogInformation("Medicines enriched for doctor prescription {PrescriptionId}", prescription.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to enrich medicines for doctor prescription {PrescriptionId}", 
                        prescription.Id);
                }
            });

            return MapToResponse(prescription);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing doctor prescription scan");
            throw;
        }
    }

    public async Task<ScannedPrescriptionResponse> GetPrescriptionByIdAsync(string prescriptionId)
    {
        var prescription = await _prescriptions
            .Find(p => p.Id == prescriptionId)
            .FirstOrDefaultAsync();

        if (prescription == null)
        {
            throw new ArgumentException($"Prescription with ID {prescriptionId} not found");
        }

        return MapToResponse(prescription);
    }

    public async Task<List<ScannedPrescriptionListItemDto>> GetDoctorPrescriptionsAsync(long doctorId)
    {
        _logger.LogInformation("Fetching prescriptions for doctor {DoctorId}", doctorId);

        var prescriptions = await _prescriptions
            .Find(p => p.DoctorId == doctorId)
            .SortByDescending(p => p.CreatedAt)
            .ToListAsync();

        _logger.LogInformation("Found {Count} prescriptions for doctor {DoctorId}", 
            prescriptions.Count, doctorId);

        return prescriptions.Select(p => new ScannedPrescriptionListItemDto
        {
            Id = p.Id!,
            DoctorName = p.OcrData.DoctorName,
            PrescriptionDate = p.OcrData.PrescriptionDate,
            MedicineCount = p.Medicines.Count,
            Status = p.Status,
            ImageUrl = p.ImageUrl ?? "",
            CreatedAt = p.CreatedAt
        }).ToList();
    }

    /// <summary>Doctor scans of one patient (any doctor), newest first; the patient's Prescriptions list shows them.</summary>
    public async Task<List<ScannedPrescriptionListItemDto>> GetPatientDoctorScansAsync(long patientId)
    {
        var prescriptions = await _prescriptions
            .Find(p => p.PatientId == patientId)
            .SortByDescending(p => p.CreatedAt)
            .ToListAsync();

        return prescriptions.Select(p => new ScannedPrescriptionListItemDto
        {
            Id = p.Id!,
            DoctorName = p.OcrData.DoctorName,
            PrescriptionDate = p.OcrData.PrescriptionDate,
            MedicineCount = p.Medicines.Count,
            Status = p.Status,
            ImageUrl = p.ImageUrl ?? "",
            CreatedAt = p.CreatedAt
        }).ToList();
    }

    public async Task<ScannedPrescriptionResponse> RefinePrescriptionAsync(
        string prescriptionId,
        RefineRegionRequest refineRequest)
    {
        try
        {
            _logger.LogInformation("Starting prescription refinement for {PrescriptionId}", 
                prescriptionId);

            // Get existing prescription
            var prescription = await _prescriptions
                .Find(p => p.Id == prescriptionId)
                .FirstOrDefaultAsync();

            if (prescription == null)
            {
                throw new ArgumentException($"Prescription not found: {prescriptionId}");
            }

            // Download original image
            _logger.LogInformation("Downloading prescription image from: {ImageUrl}", prescription.ImageUrl);
            var fullImageBytes = await _storageService.DownloadAsync(prescription.ImageUrl!);

            if (fullImageBytes == null || fullImageBytes.Length == 0)
            {
                throw new InvalidOperationException($"Failed to download image from {prescription.ImageUrl}");
            }

            byte[] imageToProcess;
            string? croppedImageUrl = null;
            bool isRegionRefinement = refineRequest.Region != null &&
                                       (refineRequest.Region.Width > 0 && refineRequest.Region.Height > 0);

            if (isRegionRefinement)
            {
                // Crop the image
                _logger.LogInformation("Cropping image to region: X={X}, Y={Y}, W={Width}, H={Height}",
                    refineRequest.Region!.X, refineRequest.Region.Y,
                    refineRequest.Region.Width, refineRequest.Region.Height);

                using var image = Image.Load(fullImageBytes);
                // Phone photos are often stored sideways with an EXIF rotation tag. The app shows them
                // upright and sends the region in upright pixels, so turn the pixels upright first.
                image.Mutate(ctx => ctx.AutoOrient());

                var x = (int)Math.Max(0, Math.Min(refineRequest.Region.X, image.Width));
                var y = (int)Math.Max(0, Math.Min(refineRequest.Region.Y, image.Height));
                var width = (int)Math.Max(1, Math.Min(refineRequest.Region.Width, image.Width - x));
                var height = (int)Math.Max(1, Math.Min(refineRequest.Region.Height, image.Height - y));

                var cropRect = new Rectangle(x, y, width, height);
                image.Mutate(ctx => ctx.Crop(cropRect));

                using var ms = new MemoryStream();
                await image.SaveAsJpegAsync(ms);
                imageToProcess = ms.ToArray();

                // Upload cropped image
                croppedImageUrl = await _storageService.UploadAsync(
                    imageToProcess, 
                    "image/jpeg", 
                    "prescriptions");

                _logger.LogInformation("Cropped image uploaded to: {CroppedImageUrl}", croppedImageUrl);
            }
            else
            {
                _logger.LogInformation("Processing whole image (no region specified)");
                imageToProcess = fullImageBytes;
            }

            // Extract with the configured Gemini pro model (refinement model - same as pharmacy)
            var model = refineRequest.UseGeminiPro ? _geminiClient.ProModel : _geminiClient.FlashModel;
            _logger.LogInformation("Calling OCR service with model: {Model}, Image size: {Size} bytes", model, imageToProcess.Length);
            
            var refinedOcrData = await _ocrService.ExtractPrescriptionDataAsync(imageToProcess, "image/jpeg", model);

            _logger.LogInformation("OCR refinement completed. Medicines found: {Count}",
                refinedOcrData.Medicines?.Count ?? 0);

            // Store refinement in history
            var refinementHistory = prescription.OcrData.RefinementHistory ?? new List<Dictionary<string, object>>();

            var refinedMedicines = refinedOcrData.Medicines?.Select(m => new Dictionary<string, object>
            {
                ["brandName"] = m.BrandName ?? string.Empty,
                ["drugName"] = m.DrugName ?? string.Empty,
                ["dosage"] = m.Strength ?? string.Empty,
                ["frequency"] = m.Frequency ?? string.Empty,
                ["instructions"] = m.Instructions ?? string.Empty
            }).ToList() ?? new List<Dictionary<string, object>>();

            var historyEntry = new Dictionary<string, object>
            {
                ["timestamp"] = DateTime.UtcNow.ToString("o"),
                ["model"] = model,
                ["refinementType"] = isRegionRefinement ? "selection" : "wholeImage",
                ["extractedMedicines"] = refinedMedicines,
                ["notes"] = isRegionRefinement
                    ? $"Refined selected region using {model}"
                    : $"Refined whole image using {model}"
            };

            if (isRegionRefinement && !string.IsNullOrEmpty(croppedImageUrl))
            {
                historyEntry["region"] = new Dictionary<string, object>
                {
                    ["x"] = refineRequest.Region!.X,
                    ["y"] = refineRequest.Region.Y,
                    ["width"] = refineRequest.Region.Width,
                    ["height"] = refineRequest.Region.Height
                };

                try
                {
                    var signedUrl = _storageService.GetPublicOrProxyUrl(croppedImageUrl, expirationMinutes: 7 * 24 * 60);
                    historyEntry["croppedImageUrl"] = signedUrl;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to generate signed URL, using regular URL");
                    historyEntry["croppedImageUrl"] = croppedImageUrl;
                }
            }

            refinementHistory.Add(historyEntry);

            // Update prescription with refinement history only
            prescription.OcrData.RefinementHistory = refinementHistory;
            var update = Builders<PrescriptionDocument>.Update
                .Set(p => p.OcrData.RefinementHistory, refinementHistory)
                .Set(p => p.UpdatedAt, DateTime.UtcNow);

            await _prescriptions.UpdateOneAsync(p => p.Id == prescriptionId, update);

            _logger.LogInformation("Prescription refinement completed for {PrescriptionId}", prescriptionId);

            return await GetPrescriptionByIdAsync(prescriptionId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error refining doctor prescription {PrescriptionId}", prescriptionId);
            throw;
        }
    }

    // Private helper methods

    private async Task<dynamic> ExtractPrescriptionWithClaudeAsync(byte[] imageBytes, string contentType)
    {
        // Convert image to base64
        var base64Image = Convert.ToBase64String(imageBytes);
        var mediaType = contentType.Split('/')[1]; // e.g., "jpeg", "png"

        var prompt = @"You are an expert medical prescription analyzer. Extract ALL information from this prescription image with high accuracy.

Return a JSON object with this EXACT structure:
{
  ""DocumentType"": ""prescription"" or ""lab_result"" or ""medical_report"",
  ""DoctorInfo"": {
    ""Name"": ""Dr. [Full Name]"",
    ""HospitalName"": ""[Hospital/Clinic Name]"",
    ""Department"": ""[Department]"",
    ""SignatureLegible"": true/false
  },
  ""PatientInfo"": {
    ""Name"": ""[Patient Name]"",
    ""Age"": ""[Age]"",
    ""Gender"": ""Male"" or ""Female"" or ""Other"",
    ""DateOfVisit"": ""DD/MM/YYYY""
  },
  ""Diagnosis"": [""diagnosis1"", ""diagnosis2""],
  ""Medicines"": [
    {
      ""BrandName"": ""[Brand Name]"",
      ""DrugName"": ""[Generic Name]"",
      ""Form"": ""Tablet"" or ""Capsule"" or ""Syrup"" or ""Injection"" etc.,
      ""Strength"": ""[e.g., 500mg, 5ml]"",
      ""Frequency"": ""[e.g., Twice daily, TID, BD]"",
      ""Duration"": ""[e.g., 5 days, 1 week]"",
      ""Timing"": ""[Before food, After food, Empty stomach]"",
      ""Instructions"": ""[Any special instructions]""
    }
  ],
  ""LabTestsRequested"": [""test1"", ""test2""],
  ""AdditionalInstructions"": ""[Diet, lifestyle, follow-up advice]"",
  ""ConfidenceNotes"": ""[Any unclear text or low confidence areas]"",
  ""OcrQuality"": ""high"" or ""medium"" or ""low""
}

Important:
- Extract EXACT medicine names as written
- Capture both brand name AND generic name if visible
- Include ALL dosing details (strength, frequency, duration, timing)
- Extract diagnosis, lab tests, and additional instructions
- Note any unclear or ambiguous text in ConfidenceNotes
- Return ONLY valid JSON, no markdown formatting";

        // This method is deprecated - we now use Gemini OCR
        throw new NotImplementedException("ExtractPrescriptionWithClaudeAsync is no longer used. Use GeminiOcrService instead.");
    }

    private List<MedicineDocument> ParseMedicinesFromOcr(dynamic ocrData)
    {
        var medicines = new List<MedicineDocument>();

        try
        {
            if (ocrData.Medicines != null)
            {
                foreach (var med in ocrData.Medicines)
                {
                    medicines.Add(new MedicineDocument
                    {
                        Name = med.BrandName ?? med.DrugName ?? "Unknown",
                        GenericName = med.DrugName,
                        Dosage = med.Strength,
                        Frequency = med.Frequency,
                        Duration = med.Duration,
                        Instructions = med.Instructions,
                        Timing = med.Timing
                    });
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing medicines from OCR data");
        }

        return medicines;
    }

    private OcrDataDocument MapToOcrDocument(dynamic ocrData, string? patientName, string? doctorName = null)
    {
        var doc = new OcrDataDocument
        {
            RawText = "",
            Confidence = 0.90,
            Notes = ocrData.AdditionalInstructions,
            DocumentType = ocrData.DocumentType,
            ConfidenceNotes = ocrData.ConfidenceNotes,
            OcrQuality = ocrData.OcrQuality
        };

        // Doctor information
        if (ocrData.DoctorInfo != null)
        {
            doc.DoctorInfo = new DoctorInfoDocument
            {
                Name = ocrData.DoctorInfo.Name ?? doctorName,
                HospitalName = ocrData.DoctorInfo.HospitalName,
                Department = ocrData.DoctorInfo.Department,
                SignatureLegible = ocrData.DoctorInfo.SignatureLegible
            };
            doc.DoctorName = ocrData.DoctorInfo.Name ?? doctorName;
            doc.HospitalName = ocrData.DoctorInfo.HospitalName;
            doc.Department = ocrData.DoctorInfo.Department;
        }
        else
        {
            doc.DoctorName = doctorName;
        }

        // Patient information
        if (ocrData.PatientInfo != null)
        {
            doc.PatientInfo = new PatientInfoDocument
            {
                Name = ocrData.PatientInfo.Name ?? patientName,
                Age = ocrData.PatientInfo.Age,
                Gender = ocrData.PatientInfo.Gender,
                DateOfVisit = ocrData.PatientInfo.DateOfVisit
            };
            doc.PatientName = ocrData.PatientInfo.Name ?? patientName;
            doc.PatientAge = ocrData.PatientInfo.Age;
            doc.PatientGender = ocrData.PatientInfo.Gender;
            doc.PrescriptionDate = ocrData.PatientInfo.DateOfVisit;
        }
        else
        {
            doc.PatientName = patientName;
        }

        // Diagnosis
        if (ocrData.Diagnosis != null && ocrData.Diagnosis is IEnumerable<string>)
        {
            doc.DiagnosisList = new List<string>(ocrData.Diagnosis);
            doc.Diagnosis = string.Join(", ", ocrData.Diagnosis);
        }

        // Lab tests
        if (ocrData.LabTestsRequested != null && ocrData.LabTestsRequested is IEnumerable<string>)
        {
            doc.LabTestsRequested = new List<string>(ocrData.LabTestsRequested);
        }

        return doc;
    }

    private ScannedPrescriptionResponse MapToResponse(PrescriptionDocument prescription)
    {
        return new ScannedPrescriptionResponse
        {
            Id = prescription.Id!,
            PrescriptionId = prescription.PrescriptionId,
            ImageUrl = prescription.ImageUrl ?? "",
            OcrData = new OcrDataDto
            {
                DoctorName = prescription.OcrData.DoctorName,
                PatientName = prescription.OcrData.PatientName,
                PatientAge = prescription.OcrData.PatientAge,
                PatientGender = prescription.OcrData.PatientGender,
                PrescriptionDate = prescription.OcrData.PrescriptionDate,
                Diagnosis = prescription.OcrData.Diagnosis,
                Confidence = prescription.OcrData.Confidence,
                DocumentType = prescription.OcrData.DocumentType,
                DoctorInfo = prescription.OcrData.DoctorInfo != null ? new DTOs.DoctorInfoDto
                {
                    Name = prescription.OcrData.DoctorInfo.Name,
                    HospitalName = prescription.OcrData.DoctorInfo.HospitalName,
                    Department = prescription.OcrData.DoctorInfo.Department,
                    SignatureLegible = prescription.OcrData.DoctorInfo.SignatureLegible
                } : null,
                PatientInfo = prescription.OcrData.PatientInfo != null ? new DTOs.PatientInfoDto
                {
                    Name = prescription.OcrData.PatientInfo.Name,
                    Age = prescription.OcrData.PatientInfo.Age,
                    Gender = prescription.OcrData.PatientInfo.Gender,
                    DateOfVisit = prescription.OcrData.PatientInfo.DateOfVisit
                } : null,
                DiagnosisList = prescription.OcrData.DiagnosisList,
                LabTestsRequested = prescription.OcrData.LabTestsRequested,
                ConfidenceNotes = prescription.OcrData.ConfidenceNotes,
                OcrQuality = prescription.OcrData.OcrQuality,
                HospitalName = prescription.OcrData.HospitalName,
                Department = prescription.OcrData.Department,
                RefinementHistory = prescription.OcrData.RefinementHistory
            },
            Medicines = prescription.Medicines.Select(m => new MedicineDto
            {
                Name = m.Name,
                GenericName = m.GenericName,
                Dosage = m.Dosage,
                Frequency = m.Frequency,
                Duration = m.Duration,
                Instructions = m.Instructions,
                Timing = m.Timing,

                AiEnriched = m.AiEnriched
            }).ToList(),
            Status = prescription.Status,
            CreatedAt = prescription.CreatedAt
        };
    }
}
