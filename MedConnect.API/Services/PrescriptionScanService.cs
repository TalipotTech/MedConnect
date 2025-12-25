using MedConnect.API.DTOs;
using MedConnect.API.Models;
using MedConnect.API.Models.MongoDB;
using MedConnect.API.Data;
using MedConnect.API.Repositories;
using MongoDB.Driver;
using Microsoft.EntityFrameworkCore;
using Dapper;
using System.Data;

namespace MedConnect.API.Services;

public interface IPrescriptionScanService
{
    Task<ScannedPrescriptionResponse> ProcessProviderScanAsync(string providerId, string patientPhone, string? patientName, string? doctorName, string? clinicName, string? medicineForWhom, byte[] imageBytes, string contentType);
    Task<ScannedPrescriptionResponse> ProcessPatientScanAsync(long patientId, long? doctorId, long? consultationId, byte[] imageBytes, string contentType);
    Task<ScannedPrescriptionResponse> GetPrescriptionByIdAsync(string id);
    Task<ScannedPrescriptionResponse> GetPrescriptionBySqlIdAsync(long prescriptionId);
    Task<List<ScannedPrescriptionListItemDto>> GetPatientPrescriptionsAsync(long patientId);
    Task<List<ProviderPrescriptionListDto>> GetProviderPrescriptionsAsync(string providerId);
    Task<ShareScannedPrescriptionResponse> SharePrescriptionAsync(string prescriptionId, List<string> providerIds, string? notes);
    Task<bool> UpdatePrescriptionStatusAsync(string prescriptionId, string providerId, string status, string? notes);
}

public class PrescriptionScanService : IPrescriptionScanService
{
    private readonly IGeminiOcrService _ocrService;
    private readonly ICloudStorageService _storageService;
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
        ICloudStorageService storageService,
        IMedicineInfoService medicineService,
        IProviderRepository providerRepository,
        IMongoDatabase mongoDatabase,
        IPrescriptionService prescriptionService,
        IPatientService patientService,
        MedConnectDbContext context,
        ILogger<PrescriptionScanService> logger)
    {
        _ocrService = ocrService;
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
        string providerId, 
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

            // Step 1: Check if patient exists in SQL Server, create if not
            var patient = await _patientService.FindByPhoneAsync(patientPhone);
            if (patient == null)
            {
                _logger.LogInformation("Patient with phone {Phone} not found, creating new patient", patientPhone);
                patient = await _patientService.CreatePatientAsync(new CreatePatientRequest
                {
                    Phone = patientPhone,
                    FullName = patientName ?? "Unknown",
                    DateOfBirth = null,
                    Gender = null
                });
                _logger.LogInformation("Created new patient with ID {PatientId}", patient.Id);
            }
            else
            {
                _logger.LogInformation("Found existing patient with ID {PatientId}", patient.Id);
            }

            // Step 2: Upload image to Cloud Storage
            var imageUrl = await _storageService.UploadImageAsync(imageBytes, contentType, "prescriptions");

            // Step 3: Extract data using Gemini OCR
            var ocrData = await _ocrService.ExtractPrescriptionDataAsync(imageBytes, contentType);
            _logger.LogInformation("OCR extraction completed, found {Count} medicines", ocrData.Medicines?.Count ?? 0);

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

            // Step 6: Create provider prescription in SQL Server using stored procedure
            // Using Dapper to call stored procedure that returns the inserted ID
            long providerPrescriptionId;
            using (var connection = _context.Database.GetDbConnection())
            {
                if (connection.State != System.Data.ConnectionState.Open)
                    await connection.OpenAsync();

                var parameters = new DynamicParameters();
                // Don't add @Id parameter for new inserts - let identity column auto-generate
                parameters.Add("@ConsultationId", null, DbType.Int64);
                parameters.Add("@PatientId", patient.Id, DbType.Int64);
                parameters.Add("@DoctorId", null, DbType.Int64);
                parameters.Add("@DoctorName", doctorName, DbType.String);
                parameters.Add("@PatientName", patient.FullName, DbType.String);
                parameters.Add("@PatientPhoneNo", patientPhone, DbType.String);
                parameters.Add("@ClinicId", null, DbType.Int64);
                parameters.Add("@ClinicName", clinicName, DbType.String);
                parameters.Add("@MedicineForWhom", medicineForWhom ?? "self", DbType.String);
                parameters.Add("@MongoDocumentId", tempMongoId, DbType.String);
                parameters.Add("@JsonDocsId", jsonDoc.Id, DbType.Int64);
                parameters.Add("@Status", "Created", DbType.String);
                parameters.Add("@CreatedAt", DateTime.UtcNow, DbType.DateTime2);
                parameters.Add("@ProviderId", providerId, DbType.Int32);

                providerPrescriptionId = await connection.ExecuteScalarAsync<long>(
                    "dbo.UpsertProviderPrescriptions",
                    parameters,
                    commandType: CommandType.StoredProcedure
                );
            }
            _logger.LogInformation("Created provider prescription with ID {PrescriptionId} using stored procedure", providerPrescriptionId);

            /* Commented out: EF Core approach - replaced with stored procedure
            var providerPrescription = new ProviderPrescription
            {
                ConsultationId = null,
                PatientId = patient.Id,
                DoctorId = null,
                DoctorName = doctorName,
                PatientName = patient.FullName,
                PatientPhoneNo = patientPhone,
                ClinicId = null,
                ClinicName = clinicName,
                MedicineForWhom = medicineForWhom ?? "self",
                MongoDocumentId = tempMongoId,
                JsonDocsId = jsonDoc.Id,
                Status = "Created",
                CreatedAt = DateTime.UtcNow
            };
            _context.ProviderPrescriptions.Add(providerPrescription);
            await _context.SaveChangesAsync();
            */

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
                    var enrichedMedicines = await _medicineService.EnrichMedicinesAsync(
                        medicines, 
                        mongoDocument.OcrData.PatientAge);
                    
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

            return MapToResponse(mongoDocument);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing provider scan");
            throw;
        }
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
            var imageUrl = await _storageService.UploadImageAsync(imageBytes, contentType, "prescriptions");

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
                    var enrichedMedicines = await _medicineService.EnrichMedicinesAsync(
                        medicines, 
                        prescription.OcrData.PatientAge);
                    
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
        return prescription != null ? MapToResponse(prescription) : null!;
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

    public async Task<List<ProviderPrescriptionListDto>> GetProviderPrescriptionsAsync(string providerId)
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
                .Where(pp => pp.ProviderId == int.Parse(providerId))
                .OrderByDescending(pp => pp.CreatedAt)
                .Select(pp => new
                {
                    pp.Id,
                    pp.PatientName,
                    pp.DoctorName,
                    pp.ClinicName,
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
                    _logger.LogDebug("Enriched prescription {SqlId} with {MedicineCount} medicines from MongoDB",
                        pp.Id, mongoDoc.Medicines.Count);
                }

                return dto;
            }).ToList();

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
        List<string> providerIds, 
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
                var provider = await _providerRepository.GetByIdAsync(int.Parse(providerId));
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
        string providerId, 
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
                        Name = med.DrugName ?? med.BrandName ?? "",
                        Dosage = med.Strength,
                        Frequency = med.Frequency,
                        Duration = med.Duration,
                        Instructions = med.Instructions,
                        Timing = null // Not in MedicineOcrDto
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
        return new OcrDataDocument
        {
            RawText = "",
            DoctorName = doctorName ?? ocrData.DoctorName,
            DoctorLicense = null,
            PatientName = patientName,
            PatientAge = null,
            PrescriptionDate = null,
            Diagnosis = null,
            Notes = ocrData.AdditionalInstructions ?? ocrData.DietAdvice,
            Confidence = 0.85
        };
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
                PrescriptionDate = prescription.OcrData.PrescriptionDate,
                Diagnosis = prescription.OcrData.Diagnosis,
                Confidence = prescription.OcrData.Confidence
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
