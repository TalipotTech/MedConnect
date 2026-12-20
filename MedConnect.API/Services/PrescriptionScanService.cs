using MedConnect.API.DTOs;
using MedConnect.API.Models;
using MedConnect.API.Models.MongoDB;
using MedConnect.API.Data;
using MedConnect.API.Repositories;
using MongoDB.Driver;
using Microsoft.EntityFrameworkCore;
using Dapper;
using System.Data;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using MedConnect.API.Services.Storage;

namespace MedConnect.API.Services;

public interface IPrescriptionScanService
{
    Task<ScannedPrescriptionResponse> ProcessProviderScanAsync(int providerId, string patientPhone, string? patientName, string? doctorName, string? clinicName, string? medicineForWhom, byte[] imageBytes, string contentType);
    Task<ScannedPrescriptionResponse> ProcessPatientScanAsync(long patientId, long? doctorId, long? consultationId, byte[] imageBytes, string contentType);
    Task<ScannedPrescriptionResponse> GetPrescriptionByIdAsync(string id);
    Task<ScannedPrescriptionResponse> GetPrescriptionBySqlIdAsync(long prescriptionId);
    Task<List<ScannedPrescriptionListItemDto>> GetPatientPrescriptionsAsync(long patientId);
    Task<List<ProviderPrescriptionListDto>> GetProviderPrescriptionsAsync(int providerId);
    Task<ShareScannedPrescriptionResponse> SharePrescriptionAsync(string prescriptionId, List<int> providerIds, string? notes);
    Task<bool> UpdatePrescriptionStatusAsync(string prescriptionId, int providerId, string status, string? notes);
    Task<ProviderPrescriptionDetailsDto?> SaveProviderPrescriptionDetailsAsync(string prescriptionId, int providerId, SaveProviderPrescriptionDetailsRequest request);
    Task<List<ScanQualitySummaryDto>?> GetRescansAsync(string prescriptionId);
    Task<ScannedPrescriptionResponse> RefinePrescriptionOcrAsync(string prescriptionId, RefineRegionRequest refineRequest);
}

public class PrescriptionScanService : IPrescriptionScanService
{
    private readonly IGeminiOcrService _ocrService;
    private readonly IGeminiApiClient _geminiClient;
    private readonly IFileStorage _storageService;
    private readonly IMedicineInfoService _medicineService;
    private readonly IProviderRepository _providerRepository;
    private readonly IMongoDatabase _mongoDatabase;
    private readonly IPrescriptionService _prescriptionService;
    private readonly IPatientService _patientService;
    private readonly MedConnectDbContext _context;
    private readonly ILogger<PrescriptionScanService> _logger;
    private readonly IMongoCollection<PrescriptionDocument> _prescriptions;

    public PrescriptionScanService(
        IGeminiOcrService ocrService,
        IGeminiApiClient geminiClient,
        IFileStorage storageService,
        IMedicineInfoService medicineService,
        IProviderRepository providerRepository,
        IMongoDatabase mongoDatabase,
        IPrescriptionService prescriptionService,
        IPatientService patientService,
        MedConnectDbContext context,
        ILogger<PrescriptionScanService> logger)
    {
        _ocrService = ocrService;
        _geminiClient = geminiClient;
        _storageService = storageService;
        _medicineService = medicineService;
        _providerRepository = providerRepository;
        _mongoDatabase = mongoDatabase;
        _prescriptionService = prescriptionService;
        _patientService = patientService;
        _context = context;
        _logger = logger;
        _prescriptions = _mongoDatabase.GetCollection<PrescriptionDocument>("prescriptions");
    }

    public async Task<ScannedPrescriptionResponse> ProcessProviderScanAsync(
        int providerId, 
        string patientPhone, 
        string? patientName,
        string? doctorName,
        string? clinicName,
        string? medicineForWhom,
        byte[] imageBytes, 
        string contentType)
    {
        try
        {
            _logger.LogInformation("Processing provider scan from {ProviderId} for patient {PatientPhone}",
                providerId, patientPhone);

            // Upload + OCR run first so names read from the image can fill fields the pharmacist left blank.
            // Step 1: Upload image to storage
            var imageUrl = await _storageService.UploadAsync(imageBytes, contentType, "prescriptions");

            // Step 2: Extract data using Gemini OCR
            var ocrData = await _ocrService.ExtractPrescriptionDataAsync(imageBytes, contentType);
            _logger.LogInformation("OCR extraction completed, found {Count} medicines", ocrData.Medicines?.Count ?? 0);

            // Typed values win; otherwise use what the OCR read (placeholders like "Unknown (illegible)" count as blank).
            var typedPatientName = CleanName(patientName, 100);
            var effectivePatientName = typedPatientName ?? CleanName(ocrData.PatientInfo?.Name, 100);
            var effectiveDoctorName = CleanName(doctorName, 100) ?? CleanName(ocrData.DoctorInfo?.Name, 100);
            var effectiveClinicName = CleanName(clinicName, 200) ?? CleanName(ocrData.DoctorInfo?.HospitalName, 200);

            // Step 3: Check if patient exists, create if not
            var patient = await _patientService.FindByPhoneAsync(patientPhone);
            if (patient == null)
            {
                _logger.LogInformation("Patient with phone {Phone} not found, creating new patient", patientPhone);
                patient = await _patientService.CreatePatientAsync(new CreatePatientRequest
                {
                    Phone = patientPhone,
                    FullName = effectivePatientName ?? "Unknown",
                    DateOfBirth = null,
                    Gender = null
                });
                _logger.LogInformation("Created new patient with ID {PatientId}", patient.Id);
            }
            else
            {
                _logger.LogInformation("Found existing patient with ID {PatientId}", patient.Id);
            }

            // Step 4: Generate MongoDB ID
            var tempMongoId = MongoDB.Bson.ObjectId.GenerateNewId().ToString();

            // Step 5: Save OCR JSON data to JsonDocs table
            var ocrJsonString = System.Text.Json.JsonSerializer.Serialize(ocrData);
            var jsonDoc = new OcrJsonDocument
            {
                Log = ocrJsonString,
                JsonDocumentId = tempMongoId // Link to MongoDB document
            };
            _context.JsonDocuments.Add(jsonDoc);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Saved OCR JSON to JsonDocs with ID {JsonDocId}", jsonDoc.Id);

            // Step 6: Create the provider prescription row (EF Core, provider-neutral).
            // Previously the SQL Server-only stored procedure dbo.UpsertProviderPrescriptions via Dapper
            // (script kept in database/); it does not exist on Postgres. For a new row it was a plain
            // INSERT returning the identity — exactly this. DECISIONS #26.
            var providerPrescription = new ProviderPrescription
            {
                ConsultationId = null,
                PatientId = patient.Id,
                DoctorId = null,
                DoctorName = effectiveDoctorName,
                // The name on this prescription (typed, else read) — the phone's existing patient may differ
                // (e.g. medicine for a family member); fall back to the patient record.
                PatientName = effectivePatientName ?? patient.FullName,
                PatientPhoneNo = patientPhone,
                ClinicId = null,
                ClinicName = effectiveClinicName,
                MedicineForWhom = medicineForWhom ?? "self",
                MongoDocumentId = tempMongoId,
                JsonDocsId = jsonDoc.Id,
                Status = "Created",
                CreatedAt = DateTime.UtcNow,
                ProviderId = providerId
            };
            _context.ProviderPrescriptions.Add(providerPrescription);
            await _context.SaveChangesAsync();
            long providerPrescriptionId = providerPrescription.Id;
            _logger.LogInformation("Created provider prescription with ID {PrescriptionId}", providerPrescriptionId);

            // Step 7: Parse medicines from OCR data
            var medicines = ParseMedicinesFromOcr(ocrData);

            // Step 8: Create MongoDB prescription document with SQL reference
            var mongoDocument = new PrescriptionDocument
            {
                Id = tempMongoId,
                PrescriptionId = providerPrescriptionId, // Reference to provider_prescriptions table
                PatientId = patient.Id,
                ProviderId = providerId,
                ScanType = "provider",
                ImageUrl = imageUrl,
                OcrData = MapToOcrDocument(ocrData, patient.FullName, doctorName, clinicName),
                Medicines = medicines,
                Status = "pending",
                OcrRawJson = ocrJsonString,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _prescriptions.InsertOneAsync(mongoDocument);
            _logger.LogInformation("Saved MongoDB document with ID {MongoId} linked to provider prescription ID {SqlId}", 
                mongoDocument.Id, providerPrescriptionId);

            // Step 7: Enrich medicines with AI (async, don't wait)
            _ = Task.Run(async () =>
            {
                try
                {
                    int? patientAge = null;
                    if (int.TryParse(mongoDocument.OcrData.PatientAge, out var age))
                    {
                        patientAge = age;
                    }
                    
                    var enrichedMedicines = await _medicineService.EnrichMedicinesAsync(
                        medicines, 
                        patientAge);
                    
                    var update = Builders<PrescriptionDocument>.Update
                        .Set(p => p.Medicines, enrichedMedicines)
                        .Set(p => p.UpdatedAt, DateTime.UtcNow);
                    
                    await _prescriptions.UpdateOneAsync(p => p.Id == mongoDocument.Id, update);
                    _logger.LogInformation("Medicines enriched for prescription {PrescriptionId}", mongoDocument.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to enrich medicines for prescription {PrescriptionId}", mongoDocument.Id);
                }
            });

            var response = MapToResponse(mongoDocument);
            response.ProviderDetails = MapToDetails(providerPrescription);
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing provider scan");
            throw;
        }
    }

    public async Task<ProviderPrescriptionDetailsDto?> SaveProviderPrescriptionDetailsAsync(
        string prescriptionId, int providerId, SaveProviderPrescriptionDetailsRequest request)
    {
        // prescriptionId is the Mongo id the app holds; the row must belong to the same provider.
        var row = await _context.ProviderPrescriptions
            .FirstOrDefaultAsync(p => p.MongoDocumentId == prescriptionId && p.ProviderId == providerId);
        if (row == null) return null;

        row.PatientName = CleanName(request.PatientName, 100) ?? row.PatientName;
        row.DoctorName = CleanName(request.DoctorName, 100);
        row.ClinicName = CleanName(request.ClinicName, 200);
        if (request.MedicineForWhom is "self" or "others")
            row.MedicineForWhom = request.MedicineForWhom;
        row.Status = "Saved";
        await _context.SaveChangesAsync();

        // Keep the Mongo document (what the details screen shows) in step with the confirmed values:
        // the flat fields and the nested patient_info / doctor_info the details screen reads.
        var document = await _prescriptions.Find(p => p.Id == prescriptionId).FirstOrDefaultAsync();
        if (document != null)
        {
            var patientInfo = document.OcrData.PatientInfo ?? new PatientInfoDocument();
            patientInfo.Name = row.PatientName;
            var doctorInfo = document.OcrData.DoctorInfo ?? new DoctorInfoDocument();
            doctorInfo.Name = row.DoctorName;
            doctorInfo.HospitalName = row.ClinicName;

            var update = Builders<PrescriptionDocument>.Update
                .Set(p => p.OcrData.PatientName, row.PatientName)
                .Set(p => p.OcrData.DoctorName, row.DoctorName)
                .Set(p => p.OcrData.HospitalName, row.ClinicName)
                .Set(p => p.OcrData.PatientInfo, patientInfo)
                .Set(p => p.OcrData.DoctorInfo, doctorInfo)
                .Set(p => p.UpdatedAt, DateTime.UtcNow);
            await _prescriptions.UpdateOneAsync(p => p.Id == prescriptionId, update);
        }

        _logger.LogInformation("Saved details for provider prescription {Id} (provider {ProviderId})", row.Id, providerId);
        return MapToDetails(row);
    }

    public async Task<List<ScanQualitySummaryDto>?> GetRescansAsync(string prescriptionId)
    {
        var row = await _context.ProviderPrescriptions.AsNoTracking()
            .FirstOrDefaultAsync(p => p.MongoDocumentId == prescriptionId);
        if (row == null) return null;

        // Other scans by the same provider for the same patient phone, then matched on the page contents.
        var candidates = await _context.ProviderPrescriptions.AsNoTracking()
            .Where(p => p.ProviderId == row.ProviderId && p.PatientPhoneNo == row.PatientPhoneNo && p.MongoDocumentId != null)
            .Select(p => new { MongoId = p.MongoDocumentId!, p.DoctorName, p.Status, p.CreatedAt })
            .ToListAsync();
        var ids = candidates.Select(c => c.MongoId).ToList();
        var docs = (await _prescriptions.Find(p => ids.Contains(p.Id!)).ToListAsync()).ToDictionary(d => d.Id!);
        if (!docs.TryGetValue(prescriptionId, out var current)) return null;

        var scans = candidates
            .Where(c => docs.ContainsKey(c.MongoId)
                        && (c.MongoId == prescriptionId || IsSamePrescription(current, row.DoctorName, docs[c.MongoId], c.DoctorName)))
            .OrderByDescending(c => c.CreatedAt)
            .Select(c =>
            {
                var d = docs[c.MongoId];
                return new ScanQualitySummaryDto
                {
                    Id = c.MongoId,
                    ScannedAt = c.CreatedAt,
                    Status = c.Status,
                    OcrQuality = d.OcrData.OcrQuality,
                    MedicineCount = d.Medicines.Count,
                    DiagnosisCount = d.OcrData.DiagnosisList?.Count ?? 0,
                    LabTestCount = d.OcrData.LabTestsRequested?.Count ?? 0,
                    DetailsFound = DetailsFound(d)
                };
            })
            .ToList();

        // Mark the scan(s) that read the most, but only when the scans actually differ.
        if (scans.Count > 1 && scans.Select(s => s.DetailsFound).Distinct().Count() > 1)
        {
            var max = scans.Max(s => s.DetailsFound);
            foreach (var s in scans.Where(s => s.DetailsFound == max)) s.MostDetails = true;
        }
        return scans;
    }

    /// <summary>Medicines + diagnoses + lab tests read from a scan (a rough "how much was read" marker).</summary>
    private static int DetailsFound(PrescriptionDocument d) =>
        d.Medicines.Count + (d.OcrData.DiagnosisList?.Count ?? 0) + (d.OcrData.LabTestsRequested?.Count ?? 0);

    /// <summary>
    /// Two scans (already known to share provider and patient phone) are the same prescription when
    /// the page shows the same visit date and the doctors do not conflict. A scan with no readable
    /// visit date is never matched, to avoid pairing different prescriptions of the same patient.
    /// </summary>
    private static bool IsSamePrescription(PrescriptionDocument a, string? aDoctor, PrescriptionDocument b, string? bDoctor)
    {
        var aDate = (a.OcrData.PatientInfo?.DateOfVisit ?? a.OcrData.PrescriptionDate)?.Trim();
        var bDate = (b.OcrData.PatientInfo?.DateOfVisit ?? b.OcrData.PrescriptionDate)?.Trim();
        if (string.IsNullOrEmpty(aDate) || aDate != bDate) return false;

        var aDoc = DoctorKey(aDoctor ?? a.OcrData.DoctorInfo?.Name ?? a.OcrData.DoctorName);
        var bDoc = DoctorKey(bDoctor ?? b.OcrData.DoctorInfo?.Name ?? b.OcrData.DoctorName);
        return aDoc == null || bDoc == null || aDoc == bDoc;
    }

    /// <summary>"Dr. SANTHOSH MOHAN" → "santhoshmohan"; null when unknown or an OCR placeholder.</summary>
    private static string? DoctorKey(string? name)
    {
        var cleaned = CleanName(name, 200);
        if (cleaned == null) return null;
        var letters = new string(cleaned.ToLowerInvariant().Where(char.IsLetter).ToArray());
        if (letters.StartsWith("dr")) letters = letters[2..];
        return letters.Length == 0 ? null : letters;
    }

    private static ProviderPrescriptionDetailsDto MapToDetails(ProviderPrescription row) => new()
    {
        ProviderPrescriptionId = row.Id,
        PatientPhone = row.PatientPhoneNo,
        PatientName = row.PatientName,
        DoctorName = row.DoctorName,
        ClinicName = row.ClinicName,
        MedicineForWhom = row.MedicineForWhom,
        Status = row.Status
    };

    /// <summary>
    /// Trimmed name, or null when blank or an OCR placeholder ("Unknown (Signature illegible)",
    /// "Not detected", "N/A"…). Truncated to the column length.
    /// </summary>
    internal static string? CleanName(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var v = value.Trim();
        var lower = v.ToLowerInvariant();
        string[] placeholders = { "unknown", "not detected", "not available", "not mentioned", "not legible",
                                  "illegible", "unreadable", "n/a", "na", "none", "null", "-" };
        if (placeholders.Any(p => lower == p || lower.StartsWith(p + " ") || lower.StartsWith(p + "(")))
            return null;
        return v.Length > maxLength ? v[..maxLength] : v;
    }

    public async Task<ScannedPrescriptionResponse> ProcessPatientScanAsync(
        long patientId, 
        long? doctorId, 
        long? consultationId, 
        byte[] imageBytes, 
        string contentType)
    {
        try
        {
            _logger.LogInformation("Processing patient scan for patient {PatientId}", patientId);

            // Upload image
            var imageUrl = await _storageService.UploadAsync(imageBytes, contentType, "prescriptions");

            // Extract data using OCR
            var ocrData = await _ocrService.ExtractPrescriptionDataAsync(imageBytes, contentType);

            // Parse medicines
            var medicines = ParseMedicinesFromOcr(ocrData);

            // Create prescription document
            var prescription = new PrescriptionDocument
            {
                PatientId = patientId,
                DoctorId = doctorId,
                ConsultationId = consultationId,
                ScanType = "patient",
                ImageUrl = imageUrl,
                OcrData = MapToOcrDocument(ocrData, null),
                Medicines = medicines,
                Status = "pending",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _prescriptions.InsertOneAsync(prescription);

            _logger.LogInformation("Patient prescription scan saved: {PrescriptionId}", prescription.Id);

            // Enrich medicines asynchronously
            _ = Task.Run(async () =>
            {
                try
                {
                    int? patientAge = null;
                    if (int.TryParse(prescription.OcrData.PatientAge, out var age))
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
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to enrich medicines for prescription {PrescriptionId}", prescription.Id);
                }
            });

            return MapToResponse(prescription);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing patient scan");
            throw;
        }
    }

    public async Task<ScannedPrescriptionResponse> GetPrescriptionByIdAsync(string id)
    {
        var prescription = await _prescriptions.Find(p => p.Id == id).FirstOrDefaultAsync();
        if (prescription == null) return null!;

        var response = MapToResponse(prescription);
        if (prescription.ScanType == "provider")
        {
            // The provider_prescriptions row holds what the pharmacist confirmed; scans saved before
            // the Mongo document was kept fully in step still carry the OCR names there.
            var row = await _context.ProviderPrescriptions.AsNoTracking()
                .FirstOrDefaultAsync(p => p.MongoDocumentId == id);
            if (row != null)
            {
                response.ProviderDetails = MapToDetails(row);
                ApplyConfirmedNames(response.OcrData, row);
            }
        }
        return response;
    }

    /// <summary>Shows the pharmacist-confirmed patient/doctor/clinic names over the OCR reading.</summary>
    private static void ApplyConfirmedNames(OcrDataDto ocr, ProviderPrescription row)
    {
        if (row.Status != "Saved") return;
        if (!string.IsNullOrWhiteSpace(row.PatientName))
        {
            ocr.PatientName = row.PatientName;
            (ocr.PatientInfo ??= new DTOs.PatientInfoDto()).Name = row.PatientName;
        }
        if (!string.IsNullOrWhiteSpace(row.DoctorName))
        {
            ocr.DoctorName = row.DoctorName;
            (ocr.DoctorInfo ??= new DTOs.DoctorInfoDto()).Name = row.DoctorName;
        }
        if (!string.IsNullOrWhiteSpace(row.ClinicName))
        {
            ocr.HospitalName = row.ClinicName;
            (ocr.DoctorInfo ??= new DTOs.DoctorInfoDto()).HospitalName = row.ClinicName;
        }
    }

    public async Task<ScannedPrescriptionResponse> GetPrescriptionBySqlIdAsync(long prescriptionId)
    {
        // Fetch from MongoDB using SQL prescription ID reference
        var prescription = await _prescriptions
            .Find(p => p.PrescriptionId == prescriptionId)
            .FirstOrDefaultAsync();
        
        return prescription != null ? MapToResponse(prescription) : null!;
    }

    public async Task<List<ScannedPrescriptionListItemDto>> GetPatientPrescriptionsAsync(long patientId)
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

    public async Task<List<ProviderPrescriptionListDto>> GetProviderPrescriptionsAsync(int providerId)
    {
        _logger.LogInformation("Fetching prescriptions for provider {ProviderId}", providerId);
        
        /* Commented out: Old MongoDB-first approach
        // Step 1: Get MongoDB prescriptions scanned BY this provider OR shared WITH this provider
        var mongoPrescriptions = await _prescriptions
            .Find(p => p.ProviderId == providerId || p.SharedWith.Any(s => s.ProviderId == providerId))
            .SortByDescending(p => p.CreatedAt)
            .ToListAsync();

        // Step 2: Get patient IDs from MongoDB
        var patientIds = mongoPrescriptions
            .Where(p => p.PatientId > 0)
            .Select(p => p.PatientId)
            .Distinct()
            .ToList();

        // Step 3: Fetch patient details from SQL Server (only needed fields to avoid CLR type issues)
        var patients = await _context.Patients
            .Where(p => patientIds.Contains(p.Id))
            .Select(p => new { p.Id, p.FullName, p.Phone })
            .ToDictionaryAsync(p => p.Id, p => p);

        // Step 4: Combine data
        return mongoPrescriptions.Select(p =>
        {
            var patientName = "Unknown";
            if (p.PatientId > 0 && patients.ContainsKey(p.PatientId))
            {
                patientName = patients[p.PatientId].FullName ?? p.OcrData.PatientName ?? "Unknown";
            }
            else if (!string.IsNullOrEmpty(p.OcrData.PatientName))
            {
                patientName = p.OcrData.PatientName;
            }

            return new ProviderPrescriptionListDto
            {
                Id = p.Id!,
                SqlPrescriptionId = p.PrescriptionId,
                PatientName = patientName,
                PrescriptionDate = p.OcrData.PrescriptionDate,
                MedicineCount = p.Medicines.Count,
                Status = p.Status,
                ReceivedAt = p.SharedWith.FirstOrDefault(s => s.ProviderId == providerId)?.SharedAt ?? p.CreatedAt
            };
        }).ToList();
        */

        // New SQL-first approach: Query provider_prescriptions table
        try
        {
            // Step 1: Query provider_prescriptions from SQL Server
            var providerPrescriptions = await _context.ProviderPrescriptions
                .Where(pp => pp.ProviderId == providerId)
                .OrderByDescending(pp => pp.CreatedAt)
                .Select(pp => new
                {
                    pp.Id,
                    pp.PatientName,
                    pp.DoctorName,
                    pp.ClinicName,
                    pp.PatientPhoneNo,
                    pp.Status,
                    pp.CreatedAt,
                    pp.MongoDocumentId,
                    pp.JsonDocsId
                })
                .ToListAsync();

            _logger.LogInformation("Found {Count} prescriptions for provider {ProviderId}", 
                providerPrescriptions.Count, providerId);

            // Step 2: Get all MongoDB document IDs to fetch in one query
            var mongoIds = providerPrescriptions
                .Where(pp => !string.IsNullOrEmpty(pp.MongoDocumentId))
                .Select(pp => pp.MongoDocumentId!)
                .ToList();

            // Step 3: Fetch all MongoDB documents at once
            var mongoDocs = new Dictionary<string, PrescriptionDocument>();
            if (mongoIds.Any())
            {
                var mongoDocuments = await _prescriptions
                    .Find(p => mongoIds.Contains(p.Id!))
                    .ToListAsync();

                mongoDocs = mongoDocuments.ToDictionary(d => d.Id!, d => d);
                _logger.LogInformation("Fetched {Count} MongoDB documents for enrichment", mongoDocs.Count);
            }

            // Step 4: Convert to DTO list with MongoDB data
            var prescriptionList = providerPrescriptions.Select(pp =>
            {
                var dto = new ProviderPrescriptionListDto
                {
                    Id = pp.MongoDocumentId ?? "",
                    SqlPrescriptionId = pp.Id,
                    PatientName = pp.PatientName ?? "Unknown",
                    PatientPhone = pp.PatientPhoneNo,
                    DoctorName = pp.DoctorName,
                    ClinicName = pp.ClinicName,
                    PrescriptionDate = null,
                    MedicineCount = 0,
                    Status = pp.Status,
                    ReceivedAt = pp.CreatedAt
                };

                // Enrich with MongoDB data if available
                if (!string.IsNullOrEmpty(pp.MongoDocumentId) && mongoDocs.TryGetValue(pp.MongoDocumentId, out var mongoDoc))
                {
                    dto.MedicineCount = mongoDoc.Medicines.Count;
                    dto.PrescriptionDate = mongoDoc.OcrData.PrescriptionDate;
                    dto.OcrQuality = mongoDoc.OcrData.OcrQuality;
                    dto.DetailsFound = DetailsFound(mongoDoc);
                    _logger.LogDebug("Enriched prescription {SqlId} with {MedicineCount} medicines from MongoDB",
                        pp.Id, mongoDoc.Medicines.Count);
                }

                return dto;
            }).ToList();

            // Step 5: count scans of the same prescription (same patient phone, visit date, doctor)
            foreach (var samePhone in providerPrescriptions
                         .Where(pp => !string.IsNullOrEmpty(pp.MongoDocumentId) && mongoDocs.ContainsKey(pp.MongoDocumentId))
                         .GroupBy(pp => pp.PatientPhoneNo))
            {
                var group = samePhone.ToList();
                if (group.Count < 2) continue;
                foreach (var pp in group)
                {
                    var count = group.Count(other => IsSamePrescription(
                        mongoDocs[pp.MongoDocumentId!], pp.DoctorName, mongoDocs[other.MongoDocumentId!], other.DoctorName));
                    var dto = prescriptionList.First(d => d.SqlPrescriptionId == pp.Id);
                    dto.ScanCount = Math.Max(1, count);
                }
            }

            return prescriptionList;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching prescriptions for provider {ProviderId}", providerId);
            throw;
        }
    }

    public async Task<ShareScannedPrescriptionResponse> SharePrescriptionAsync(
        string prescriptionId, 
        List<int> providerIds, 
        string? notes)
    {
        try
        {
            var prescription = await _prescriptions.Find(p => p.Id == prescriptionId).FirstOrDefaultAsync();
            if (prescription == null)
                throw new Exception("Prescription not found");

            var sharedProviders = new List<SharedProviderDto>();

            foreach (var providerId in providerIds)
            {
                var provider = await _providerRepository.GetByIdAsync(providerId);
                if (provider == null) continue;

                var sharedProvider = new SharedProviderDocument
                {
                    ProviderId = providerId,
                    ProviderName = provider.BusinessName,
                    ProviderType = provider.BusinessType,
                    SharedAt = DateTime.UtcNow,
                    Status = "pending",
                    Notes = notes
                };

                prescription.SharedWith.Add(sharedProvider);

                sharedProviders.Add(new SharedProviderDto
                {
                    ProviderId = providerId,
                    ProviderName = provider.BusinessName,
                    ProviderType = provider.BusinessType,
                    Status = "pending",
                    SharedAt = DateTime.UtcNow
                });
            }

            var update = Builders<PrescriptionDocument>.Update
                .Set(p => p.SharedWith, prescription.SharedWith)
                .Set(p => p.UpdatedAt, DateTime.UtcNow);

            await _prescriptions.UpdateOneAsync(p => p.Id == prescriptionId, update);

            return new ShareScannedPrescriptionResponse
            {
                PrescriptionId = prescriptionId,
                SharedWithCount = sharedProviders.Count,
                SharedWith = sharedProviders
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sharing prescription {PrescriptionId}", prescriptionId);
            throw;
        }
    }

    public async Task<bool> UpdatePrescriptionStatusAsync(
        string prescriptionId, 
        int providerId, 
        string status, 
        string? notes)
    {
        try
        {
            var prescription = await _prescriptions.Find(p => p.Id == prescriptionId).FirstOrDefaultAsync();
            if (prescription == null) return false;

            var sharedProvider = prescription.SharedWith.FirstOrDefault(s => s.ProviderId == providerId);
            if (sharedProvider != null)
            {
                sharedProvider.Status = status;
                if (notes != null) sharedProvider.Notes = notes;
            }

            if (status == "fulfilled")
                prescription.Status = "fulfilled";

            var update = Builders<PrescriptionDocument>.Update
                .Set(p => p.SharedWith, prescription.SharedWith)
                .Set(p => p.Status, prescription.Status)
                .Set(p => p.UpdatedAt, DateTime.UtcNow);

            await _prescriptions.UpdateOneAsync(p => p.Id == prescriptionId, update);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating prescription status");
            return false;
        }
    }

    private List<MedicineDocument> ParseMedicinesFromOcr(dynamic ocrData)
    {
        // Parse medicines from OCR response
        // This will depend on the OCR service response format
        var medicines = new List<MedicineDocument>();
        
        try
        {
            if (ocrData.Medicines != null)
            {
                foreach (var med in ocrData.Medicines)
                {
                    medicines.Add(new MedicineDocument
                    {
                        // Prefer brand name for display, store generic separately
                        Name = med.BrandName ?? med.DrugName ?? "Unknown",
                        GenericName = med.DrugName,
                        Dosage = med.Strength,
                        Frequency = med.Frequency,
                        Duration = med.Duration,
                        Instructions = med.Instructions,
                        Timing = med.Timing // Now included in enhanced OCR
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

    private OcrDataDocument MapToOcrDocument(dynamic ocrData, string? patientName, string? doctorName = null, string? clinicName = null)
    {
        var doc = new OcrDataDocument
        {
            RawText = "",
            Confidence = 0.85,
            Notes = ocrData.AdditionalInstructions ?? ocrData.DietAdvice,
            
            // Enhanced OCR fields
            DocumentType = ocrData.DocumentType,
            ConfidenceNotes = ocrData.ConfidenceNotes,
            OcrQuality = ocrData.OcrQuality,
        };
        
        // Doctor information (priority: enhanced doctor_info, then parameters, then legacy)
        if (ocrData.DoctorInfo != null)
        {
            doc.DoctorInfo = new DoctorInfoDocument
            {
                Name = ocrData.DoctorInfo.Name ?? doctorName,
                HospitalName = ocrData.DoctorInfo.HospitalName ?? clinicName,
                Department = ocrData.DoctorInfo.Department,
                SignatureLegible = ocrData.DoctorInfo.SignatureLegible
            };
            doc.DoctorName = ocrData.DoctorInfo.Name ?? doctorName;
            doc.HospitalName = ocrData.DoctorInfo.HospitalName ?? clinicName;
            doc.Department = ocrData.DoctorInfo.Department;
        }
        else
        {
            doc.DoctorName = doctorName ?? ocrData.DoctorName;
        }
        
        // Patient information (priority: enhanced patient_info, then parameters, then legacy)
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
        
        // Diagnosis list
        if (ocrData.Diagnosis != null && ocrData.Diagnosis is IEnumerable<string>)
        {
            doc.DiagnosisList = new List<string>(ocrData.Diagnosis);
            doc.Diagnosis = string.Join(", ", ocrData.Diagnosis);
        }
        
        // Lab tests requested
        if (ocrData.LabTestsRequested != null && ocrData.LabTestsRequested is IEnumerable<string>)
        {
            doc.LabTestsRequested = new List<string>(ocrData.LabTestsRequested);
        }

        // Vitals jotted on the prescription (e.g. "BP-140/90"); kept only when at least one was read
        if (ocrData.Vitals is VitalsDto vitals)
        {
            var v = new PrescriptionVitalsDocument
            {
                BloodPressure = CleanName(vitals.BloodPressure, 30),
                Pulse = CleanName(vitals.Pulse, 30),
                Temperature = CleanName(vitals.Temperature, 30),
                Weight = CleanName(vitals.Weight, 30),
                SpO2 = CleanName(vitals.SpO2, 30)
            };
            if (v.BloodPressure != null || v.Pulse != null || v.Temperature != null || v.Weight != null || v.SpO2 != null)
                doc.Vitals = v;
        }
        
        return doc;
    }

    private ScannedPrescriptionResponse MapToResponse(PrescriptionDocument prescription)
    {
        return new ScannedPrescriptionResponse
        {
            Id = prescription.Id!,
            PrescriptionId = prescription.PrescriptionId,
            PatientId = prescription.PatientId,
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
                
                // Enhanced OCR fields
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
                Vitals = prescription.OcrData.Vitals != null ? new PrescriptionVitalsDto
                {
                    BloodPressure = prescription.OcrData.Vitals.BloodPressure,
                    Pulse = prescription.OcrData.Vitals.Pulse,
                    Temperature = prescription.OcrData.Vitals.Temperature,
                    Weight = prescription.OcrData.Vitals.Weight,
                    SpO2 = prescription.OcrData.Vitals.SpO2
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

    public async Task<ScannedPrescriptionResponse> RefinePrescriptionOcrAsync(string prescriptionId, RefineRegionRequest refineRequest)
    {
        try
        {
            _logger.LogInformation("Starting prescription refinement for {PrescriptionId}", prescriptionId);

            // Get existing prescription document
            var prescription = await _prescriptions
                .Find(p => p.Id == prescriptionId)
                .FirstOrDefaultAsync();

            if (prescription == null)
            {
                throw new ArgumentException($"Prescription not found: {prescriptionId}");
            }

            // Download the original image from GCS using authenticated storage service
            var imageUrl = prescription.ImageUrl;
            
            _logger.LogInformation("Downloading prescription image from GCS: {ImageUrl}", imageUrl);
            var fullImageBytes = await _storageService.DownloadAsync(imageUrl);
            
            if (fullImageBytes == null || fullImageBytes.Length == 0)
            {
                throw new InvalidOperationException($"Failed to download image from {imageUrl}");
            }
            
            _logger.LogInformation("Downloaded {ByteCount} bytes from GCS", fullImageBytes.Length);

            byte[] imageToProcess;
            string? croppedImageUrl = null;
            bool isRegionRefinement = refineRequest.Region != null && 
                                       (refineRequest.Region.Width > 0 && refineRequest.Region.Height > 0);

            if (isRegionRefinement)
            {
                // Crop the image based on region coordinates
                _logger.LogInformation("Cropping image to region: X={X}, Y={Y}, W={Width}, H={Height}", 
                    refineRequest.Region!.X, refineRequest.Region.Y, 
                    refineRequest.Region.Width, refineRequest.Region.Height);

                using var image = Image.Load(fullImageBytes);
                // Phone photos are often stored sideways with an EXIF rotation tag. The app shows them
                // upright and sends the region in upright pixels, so turn the pixels upright first.
                image.Mutate(ctx => ctx.AutoOrient());
                
                // Clamp coordinates to image bounds
                var x = (int)Math.Max(0, Math.Min(refineRequest.Region.X, image.Width));
                var y = (int)Math.Max(0, Math.Min(refineRequest.Region.Y, image.Height));
                var width = (int)Math.Max(1, Math.Min(refineRequest.Region.Width, image.Width - x));
                var height = (int)Math.Max(1, Math.Min(refineRequest.Region.Height, image.Height - y));

                var cropRect = new Rectangle(x, y, width, height);
                image.Mutate(ctx => ctx.Crop(cropRect));

                // Save cropped image to memory
                using var ms = new MemoryStream();
                await image.SaveAsJpegAsync(ms);
                imageToProcess = ms.ToArray();

                // Upload cropped image to GCS for history reference
                var croppedFileName = $"refinements/{prescriptionId}_{DateTime.UtcNow:yyyyMMddHHmmss}_crop.jpg";
                croppedImageUrl = await _storageService.UploadAsync(imageToProcess, "image/jpeg", "refinements");
                
                _logger.LogInformation("Cropped image uploaded to: {CroppedImageUrl}", croppedImageUrl);
            }
            else
            {
                // Process whole image
                _logger.LogInformation("Processing whole image (no region specified)");
                imageToProcess = fullImageBytes;
            }

            var model = refineRequest.UseGeminiPro ? _geminiClient.ProModel : _geminiClient.FlashModel;
            _logger.LogInformation("Calling OCR service with model: {Model}, Image size: {Size} bytes", model, imageToProcess.Length);
            
            var refinedOcrData = await _ocrService.ExtractPrescriptionDataAsync(imageToProcess, "image/jpeg", model);
            
            _logger.LogInformation("OCR completed. Medicines found: {Count}", refinedOcrData.Medicines?.Count ?? 0);
            if (refinedOcrData.Medicines != null && refinedOcrData.Medicines.Any())
            {
                _logger.LogInformation("First medicine: {Medicine}", refinedOcrData.Medicines.First().BrandName ?? refinedOcrData.Medicines.First().DrugName);
            }

            // Store refinement in history
            var refinementHistory = prescription.OcrData.RefinementHistory ?? new List<Dictionary<string, object>>();
            
            var refinedMedicines = refinedOcrData.Medicines?.Select(m => new Dictionary<string, object>
            {
                ["brandName"] = m.BrandName ?? string.Empty,
                ["drugName"] = m.DrugName ?? string.Empty,
                ["dosage"] = m.Strength ?? string.Empty,
                ["frequency"] = m.Frequency ?? string.Empty
            }).ToList() ?? new List<Dictionary<string, object>>();
            
            _logger.LogInformation("Refined medicines for history: {Count}", refinedMedicines.Count);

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

            // Add region info only for selection refinements
            if (isRegionRefinement)
            {
                historyEntry["region"] = new Dictionary<string, object>
                {
                    ["x"] = refineRequest.Region!.X,
                    ["y"] = refineRequest.Region.Y,
                    ["width"] = refineRequest.Region.Width,
                    ["height"] = refineRequest.Region.Height
                };
                
                if (!string.IsNullOrEmpty(croppedImageUrl))
                {
                    // Try to generate a signed URL, fall back to regular URL if it fails
                    try
                    {
                        var signedUrl = _storageService.GetPublicOrProxyUrl(croppedImageUrl, expirationMinutes: 7 * 24 * 60);
                        historyEntry["croppedImageUrl"] = signedUrl;
                        _logger.LogInformation("Generated signed URL for cropped image (7 days expiration)");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to generate signed URL, using regular URL instead");
                        historyEntry["croppedImageUrl"] = croppedImageUrl;
                    }
                }
            }

            refinementHistory.Add(historyEntry);

            // Update prescription - only update refinement history, keep original scan data intact
            var updateBuilder = Builders<PrescriptionDocument>.Update;
            var updates = new List<UpdateDefinition<PrescriptionDocument>>();

            // Update refinement history only - do NOT update main medicines or doctor info
            // This preserves the original full-image scan data
            prescription.OcrData.RefinementHistory = refinementHistory;
            updates.Add(updateBuilder.Set(p => p.OcrData.RefinementHistory, refinementHistory));
            updates.Add(updateBuilder.Set(p => p.UpdatedAt, DateTime.UtcNow));

            // Apply all updates
            if (updates.Any())
            {
                var combinedUpdate = updateBuilder.Combine(updates);
                await _prescriptions.UpdateOneAsync(
                    p => p.Id == prescriptionId,
                    combinedUpdate
                );
            }

            _logger.LogInformation("Prescription refinement completed for {PrescriptionId} using {Model}", prescriptionId, model);

            // Return updated prescription
            return await GetPrescriptionByIdAsync(prescriptionId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error refining prescription OCR for {PrescriptionId}", prescriptionId);
            throw;
        }
    }
}
