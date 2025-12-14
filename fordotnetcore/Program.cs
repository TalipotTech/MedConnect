using MedConnect.Api.Services;
using MedConnect.Api.Data;
using MedConnect.Api.Models;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using Google.GenAI;
using FluentValidation;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// ============================================================================
// LOGGING (HIPAA Audit Trail)
// ============================================================================
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/audit-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

// ============================================================================
// DATABASE CONFIGURATION
// ============================================================================

// PostgreSQL (Entity Framework Core)
builder.Services.AddDbContext<MedConnectDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("PostgreSQL")));

// MongoDB
builder.Services.AddSingleton<IMongoClient>(sp =>
    new MongoClient(builder.Configuration.GetConnectionString("MongoDB")));
builder.Services.AddScoped<IMongoDatabase>(sp =>
    sp.GetRequiredService<IMongoClient>().GetDatabase("medconnect"));

// ============================================================================
// GOOGLE GEMINI AI (Vertex AI for HIPAA Compliance)
// ============================================================================
builder.Services.AddSingleton<Client>(sp =>
{
    var config = builder.Configuration.GetSection("VertexAI");
    return new Client(
        project: config["ProjectId"],
        location: config["Location"],
        vertexAI: true  // IMPORTANT: Use Vertex AI for HIPAA compliance
    );
});

// ============================================================================
// APPLICATION SERVICES
// ============================================================================
builder.Services.AddScoped<IGeminiOcrService, GeminiOcrService>();
builder.Services.AddScoped<IConsultationService, ConsultationService>();
builder.Services.AddScoped<IPatientService, PatientService>();
builder.Services.AddScoped<IPrescriptionService, PrescriptionService>();

// Validation
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

// SignalR for real-time notifications
builder.Services.AddSignalR();

// ============================================================================
// API CONFIGURATION
// ============================================================================
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "MedConnect API", Version = "v1" });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("MobileApp", policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

// ============================================================================
// MIDDLEWARE PIPELINE
// ============================================================================
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("MobileApp");
app.UseSerilogRequestLogging();

// ============================================================================
// API ENDPOINTS
// ============================================================================

// Health Check
app.MapGet("/health", () => Results.Ok(new { Status = "Healthy", Timestamp = DateTime.UtcNow }))
   .WithTags("System");

// ----------------------------------------------------------------------------
// CONSULTATION ENDPOINTS
// ----------------------------------------------------------------------------
app.MapPost("/api/v1/consultations/scan", async (
    IFormFile file,
    long doctorId,
    string? patientPhone,
    IGeminiOcrService ocrService,
    IConsultationService consultationService,
    ILogger<Program> logger) =>
{
    logger.LogInformation("Processing consultation scan for Doctor {DoctorId}", doctorId);
    
    // 1. Read image bytes
    using var ms = new MemoryStream();
    await file.CopyToAsync(ms);
    var imageBytes = ms.ToArray();
    
    // 2. Process with Gemini AI
    var extractedData = await ocrService.ExtractConsultationDataAsync(imageBytes, file.ContentType);
    
    // 3. Save to databases
    var result = await consultationService.CreateConsultationAsync(new CreateConsultationRequest
    {
        DoctorId = doctorId,
        PatientPhone = patientPhone,
        ImageBytes = imageBytes,
        ContentType = file.ContentType,
        ExtractedData = extractedData
    });
    
    logger.LogInformation("Consultation {ConsultationId} created successfully", result.ConsultationId);
    
    return Results.Ok(result);
})
.WithTags("Consultations")
.DisableAntiforgery();

app.MapGet("/api/v1/consultations/{id}", async (
    long id,
    IConsultationService consultationService) =>
{
    var consultation = await consultationService.GetConsultationAsync(id);
    return consultation is not null ? Results.Ok(consultation) : Results.NotFound();
})
.WithTags("Consultations");

app.MapGet("/api/v1/patients/{patientId}/consultations", async (
    long patientId,
    IConsultationService consultationService) =>
{
    var consultations = await consultationService.GetPatientConsultationsAsync(patientId);
    return Results.Ok(consultations);
})
.WithTags("Consultations");

// ----------------------------------------------------------------------------
// PATIENT ENDPOINTS
// ----------------------------------------------------------------------------
app.MapGet("/api/v1/patients/search", async (
    string phone,
    IPatientService patientService) =>
{
    var patient = await patientService.FindByPhoneAsync(phone);
    return patient is not null ? Results.Ok(patient) : Results.NotFound();
})
.WithTags("Patients");

app.MapPost("/api/v1/patients", async (
    CreatePatientRequest request,
    IPatientService patientService,
    IValidator<CreatePatientRequest> validator) =>
{
    var validationResult = await validator.ValidateAsync(request);
    if (!validationResult.IsValid)
        return Results.ValidationProblem(validationResult.ToDictionary());
    
    var patient = await patientService.CreatePatientAsync(request);
    return Results.Created($"/api/v1/patients/{patient.Id}", patient);
})
.WithTags("Patients");

// ----------------------------------------------------------------------------
// PRESCRIPTION ENDPOINTS
// ----------------------------------------------------------------------------
app.MapPost("/api/v1/prescriptions/share", async (
    SharePrescriptionRequest request,
    IPrescriptionService prescriptionService,
    ILogger<Program> logger) =>
{
    logger.LogInformation("Sharing prescription {PrescriptionId} with pharmacy {PharmacyId}",
        request.PrescriptionId, request.PharmacyId);
    
    var result = await prescriptionService.ShareWithPharmacyAsync(request);
    return Results.Ok(result);
})
.WithTags("Prescriptions");

// ----------------------------------------------------------------------------
// LAB RESULTS ENDPOINTS
// ----------------------------------------------------------------------------
app.MapPost("/api/v1/lab-results/scan", async (
    IFormFile file,
    long patientId,
    long? labId,
    IGeminiOcrService ocrService,
    IConsultationService consultationService,
    ILogger<Program> logger) =>
{
    logger.LogInformation("Processing lab result scan for Patient {PatientId}", patientId);
    
    using var ms = new MemoryStream();
    await file.CopyToAsync(ms);
    var imageBytes = ms.ToArray();
    
    var extractedData = await ocrService.ExtractLabResultDataAsync(imageBytes, file.ContentType);
    
    // Save lab result (implementation in service)
    return Results.Ok(new { Status = "Success", ExtractedData = extractedData });
})
.WithTags("LabResults")
.DisableAntiforgery();

// ============================================================================
// SIGNALR HUB (Real-time notifications)
// ============================================================================
app.MapHub<NotificationHub>("/hubs/notifications");

// Run the application
app.Run();
