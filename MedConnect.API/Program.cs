using MedConnect.API.Data;
using MedConnect.API.Services;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using Google.Cloud.AIPlatform.V1;
using Google.Cloud.Storage.V1;
using Serilog;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// ============================================================================
// LOGGING (HIPAA Audit Trail with Serilog)
// ============================================================================
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

// ============================================================================
// DATABASE CONFIGURATION
// ============================================================================

// Relational provider is a config switch: Database:Provider = Postgres | SqlServer
// (CLAUDE.md §3 — provider switches are config flags, not code edits)
var databaseProvider = builder.Configuration["Database:Provider"] ?? "SqlServer";

builder.Services.AddDbContext<MedConnectDbContext>(options =>
{
    if (databaseProvider.Equals("Postgres", StringComparison.OrdinalIgnoreCase))
    {
        var connectionString = builder.Configuration.GetConnectionString("Postgres");
        options.UseNpgsql(connectionString, npgsqlOptions =>
        {
            npgsqlOptions.UseNetTopologySuite();
            npgsqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorCodesToAdd: null
            );
            npgsqlOptions.CommandTimeout(180);
        });
    }
    else
    {
        var connectionString = builder.Configuration.GetConnectionString("SqlServer");

        // GCP Cloud SQL only: rebuild the connection string for the in-container
        // Cloud SQL Proxy. Gated behind Database:UseCloudSqlSocket (default false) —
        // Railway also runs as Production and must never trigger this rewrite.
        // Original ungated logic archived in deploy/gcp/notes.md; deploy/gcp/app.yaml
        // sets the flag for the road back.
        if (builder.Environment.IsProduction() &&
            builder.Configuration.GetValue<bool>("Database:UseCloudSqlSocket", false))
        {
            var instanceConnectionName = builder.Configuration["Database:InstanceConnectionName"];
            var databaseName = builder.Configuration["Database:DatabaseName"];
            var username = builder.Configuration["Database:Username"];
            var password = builder.Configuration["Database:Password"];

            // SQL Server on Cloud SQL uses TCP through Cloud SQL Proxy (localhost:1433)
            connectionString = $"Server=localhost,1433;Database={databaseName};User Id={username};Password={password};TrustServerCertificate=true;Encrypt=true;";
        }

        options.UseSqlServer(connectionString, sqlOptions =>
        {
            sqlOptions.UseNetTopologySuite();

            // Enable retry on transient failures (network issues, timeouts, etc.)
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorNumbersToAdd: null
            );

            // Command timeout (seconds) - useful for migrations and long-running queries
            sqlOptions.CommandTimeout(180);
        });
    }
});

// MongoDB with TLS configuration
builder.Services.AddSingleton<IMongoClient>(sp =>
{
    var connectionString = builder.Configuration.GetConnectionString("MongoDB");
    var settings = MongoClientSettings.FromConnectionString(connectionString);
    
    // Configure TLS/SSL settings for MongoDB Atlas
    settings.SslSettings = new SslSettings
    {
        EnabledSslProtocols = System.Security.Authentication.SslProtocols.Tls12 | System.Security.Authentication.SslProtocols.Tls13,
        CheckCertificateRevocation = false
    };
    
    // Increase timeouts significantly for reliability with cloud MongoDB
    settings.ConnectTimeout = TimeSpan.FromSeconds(60);
    settings.ServerSelectionTimeout = TimeSpan.FromMinutes(2);
    settings.SocketTimeout = TimeSpan.FromMinutes(5);
    settings.MaxConnectionIdleTime = TimeSpan.FromMinutes(10);
    settings.MaxConnectionLifeTime = TimeSpan.FromMinutes(30);
    
    // Enable retryable writes for better reliability
    settings.RetryWrites = true;
    
    // Connection pool settings
    settings.MaxConnectionPoolSize = 100;
    settings.MinConnectionPoolSize = 10;
    
    Log.Information("Initializing MongoDB client with TLS configuration and extended timeouts");
    return new MongoClient(settings);
});

builder.Services.AddScoped<IMongoDatabase>(sp =>
{
    var client = sp.GetRequiredService<IMongoClient>();
    return client.GetDatabase("medconnect");
});

// ============================================================================
// GOOGLE CLOUD PLATFORM SERVICES
// ============================================================================

// TODO: Vertex AI Prediction Client configuration

// Cloud Storage Client
builder.Services.AddSingleton<StorageClient>(sp =>
{
    try
    {
        var useAdc = builder.Configuration.GetValue<bool>("GCP:UseApplicationDefaultCredentials", true);
        
        if (useAdc)
        {
            Log.Information("Using Application Default Credentials for Cloud Storage");
            return StorageClient.Create();
        }
        else
        {
            throw new NotImplementedException("Service account key authentication not yet implemented");
        }
    }
    catch (Exception ex)
    {
        Log.Warning(ex, "Failed to initialize Cloud Storage client, continuing without it");
        return null!; // API will work for non-storage operations
    }
});

// ============================================================================
// HTTP CLIENT
// ============================================================================
builder.Services.AddHttpClient();

// ============================================================================
// APPLICATION SERVICES
// ============================================================================
builder.Services.AddMemoryCache(); // For OCR caching
builder.Services.AddScoped<IOcrCacheService, OcrCacheService>();
builder.Services.AddSingleton<IGeminiApiClient, GeminiApiClient>();
builder.Services.AddScoped<IGeminiOcrService, GeminiOcrService>();
// File storage is a config switch: Storage:Provider = Local | GCS | R2 (CLAUDE.md §3).
// StorageClient (GCS SDK) is only resolved when the GCS provider is selected.
var storageProvider = builder.Configuration["Storage:Provider"] ?? "Local";
switch (storageProvider.ToLowerInvariant())
{
    case "gcs":
        builder.Services.AddSingleton<MedConnect.API.Services.Storage.IFileStorage, MedConnect.API.Services.Storage.GcsStorage>();
        break;
    case "r2":
        builder.Services.AddSingleton<MedConnect.API.Services.Storage.IFileStorage, MedConnect.API.Services.Storage.R2Storage>();
        break;
    default:
        builder.Services.AddSingleton<MedConnect.API.Services.Storage.IFileStorage, MedConnect.API.Services.Storage.LocalDiskStorage>();
        break;
}
builder.Services.AddScoped<IModelSelectionService, ModelSelectionService>();
builder.Services.AddScoped<IExportService, ExportService>();
builder.Services.AddScoped<IConsultationService, ConsultationService>();
builder.Services.AddScoped<IPatientService, PatientService>();
builder.Services.AddScoped<IPrescriptionService, PrescriptionService>();
builder.Services.AddScoped<ILabResultService, LabResultService>();
builder.Services.AddScoped<IAiDiagnosisService, GeminiDiagnosisService>();
builder.Services.AddScoped<ClaudeDiagnosisService>(); // Parallel Claude service for comparison
builder.Services.AddScoped<DiagnosisComparisonService>(); // Dual-model comparison service
builder.Services.AddScoped<IDiagnosisService, DiagnosisService>();
builder.Services.AddScoped<IConsultationSummaryService, ConsultationSummaryService>();
builder.Services.AddScoped<DatabaseSeeder>();

// ============================================================================
// AUTHENTICATION & AUTHORIZATION
// ============================================================================
var jwtSettings = builder.Configuration.GetSection("Jwt");
var secretKey = jwtSettings["SecretKey"] ?? throw new Exception("JWT SecretKey not configured");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings["Issuer"],
            ValidAudience = jwtSettings["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
        };
    });

builder.Services.AddAuthorization();

// ============================================================================
// HTTP CLIENT FACTORY
// ============================================================================
builder.Services.AddHttpClient();

// ============================================================================
// API CONFIGURATION
// ============================================================================
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "MedConnect API",
        Version = "v1",
        Description = "Medical record management system with AI-powered OCR"
    });

    // Same-named DTOs exist in different namespaces (e.g. PatientInfoDto in DTOs + Services);
    // default short schema ids collide and swagger.json 500s. Full names are unique.
    static string SchemaId(System.Type t)
    {
        var name = $"{t.Namespace}.{t.Name}";
        if (t.DeclaringType != null) name = $"{SchemaId(t.DeclaringType)}.{t.Name}";
        if (!t.IsGenericType) return name;
        var baseName = name[..name.IndexOf('`')];
        return $"{baseName}Of{string.Join("And", t.GetGenericArguments().Select(SchemaId))}";
    }
    options.CustomSchemaIds(SchemaId);

    // Add JWT authentication to Swagger
    options.AddSecurityDefinition("Bearer", new()
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "JWT Authorization header using the Bearer scheme"
    });
    
    options.AddSecurityRequirement(new()
    {
        {
            new()
            {
                Reference = new()
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// CORS — standard policy fed by CORS:AllowedOrigins (appsettings lists the localhost dev
// origins; deployed origins — Railway API, Vercel/Netlify web — are ADDED via
// CORS__AllowedOrigins__N env vars at deploy time, never hardcoded here).
// The old App Engine Origin-stripping workaround is archived in deploy/gcp/notes.md.
var allowedOrigins = builder.Configuration.GetSection("CORS:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("MobileApp", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});

// Health Checks
builder.Services.AddHealthChecks();

// ============================================================================
// REPOSITORY & SERVICE REGISTRATION (Dapper + Custom Services)
// ============================================================================

// Repositories (Dapper-based)
builder.Services.AddSingleton<MedConnect.API.Data.IDbConnectionFactory, MedConnect.API.Data.DbConnectionFactory>();
builder.Services.AddScoped<MedConnect.API.Repositories.IProviderRepository, MedConnect.API.Repositories.ProviderRepository>();
builder.Services.AddScoped<MedConnect.API.Repositories.IOtpRepository, MedConnect.API.Repositories.OtpRepository>();
builder.Services.AddScoped<MedConnect.API.Repositories.IPrescriptionRefRepository, MedConnect.API.Repositories.PrescriptionRefRepository>();
builder.Services.AddScoped<MedConnect.API.Repositories.IAuditLogRepository, MedConnect.API.Repositories.AuditLogRepository>();
builder.Services.AddScoped<MedConnect.API.Services.IErrorLogService, MedConnect.API.Services.ErrorLogService>();

// AI Services
builder.Services.AddSingleton<MedConnect.API.Services.IClaudeAiService, MedConnect.API.Services.ClaudeAiService>();
builder.Services.AddSingleton<MedConnect.API.Services.IClaudeUsageMonitorService, MedConnect.API.Services.ClaudeUsageMonitorService>();

// AI Model Configuration Services
builder.Services.AddSingleton<MedConnect.API.Services.IAiModelConfigService, MedConnect.API.Services.AiModelConfigService>();
builder.Services.AddSingleton<MedConnect.API.Services.IMedicinePromptService, MedConnect.API.Services.MedicinePromptService>();

// Gemini Services
builder.Services.AddScoped<MedConnect.API.Services.IGeminiMedicineService, MedConnect.API.Services.GeminiMedicineService>();

// Repositories
builder.Services.AddScoped<MedConnect.API.Repositories.IEnhancedMedicineCacheRepository, MedConnect.API.Repositories.EnhancedMedicineCacheRepository>();
builder.Services.AddScoped<MedConnect.API.Repositories.IBasicMedicineCacheRepository, MedConnect.API.Repositories.BasicMedicineCacheRepository>();

// Prescription & Medicine Services
builder.Services.AddScoped<MedConnect.API.Services.IMedicineInfoService, MedConnect.API.Services.MedicineInfoService>();
builder.Services.AddScoped<MedConnect.API.Services.IPrescriptionScanService, MedConnect.API.Services.PrescriptionScanService>();
builder.Services.AddSingleton<MedConnect.API.Services.IPrescriptionVitalsPolicy, MedConnect.API.Services.PrescriptionVitalsPolicy>();
builder.Services.AddScoped<MedConnect.API.Services.IPatientLookupService, MedConnect.API.Services.PatientLookupService>();

// Doctor-Specific Services (Organized in separate folder)
builder.Services.AddScoped<MedConnect.API.Services.Doctor.IDoctorPrescriptionService, MedConnect.API.Services.Doctor.DoctorPrescriptionService>();
builder.Services.AddScoped<MedConnect.API.Services.IAiChatService, MedConnect.API.Services.AiChatService>();

// AI Medicine & Health Analysis Services
builder.Services.AddScoped<MedConnect.API.Services.IMedicineAnalysisService, MedConnect.API.Services.MedicineAnalysisService>();
builder.Services.AddScoped<MedConnect.API.Services.IHealthAnalysisService, MedConnect.API.Services.HealthAnalysisService>();

// OTP Service
builder.Services.AddScoped<MedConnect.API.Services.IOtpService, MedConnect.API.Services.OtpService>();

Log.Information("All repositories and services registered successfully");

// ============================================================================
// APPLICATION BUILD
// ============================================================================

var app = builder.Build();

// ============================================================================
// MIDDLEWARE PIPELINE
// ============================================================================

// Swagger: always in Development; elsewhere only when Swagger:Enabled=true
// (Railway pilot sets Swagger__Enabled=true; turn off before public launch).
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled", false))
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "MedConnect API v1");
    });
}

app.UseSerilogRequestLogging();

app.UseHttpsRedirection();

app.UseCors("MobileApp");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Health check endpoint
app.MapHealthChecks("/health");

// System info endpoint
app.MapGet("/api/system/info", () => Results.Ok(new
{
    Status = "Running",
    Timestamp = DateTime.UtcNow,
    Environment = app.Environment.EnvironmentName,
    Version = "2.0.0-dotnet"
})).WithTags("System");

// ============================================================================
// PRESCRIPTION ENDPOINTS
// ============================================================================
app.MapPost("/api/v1/prescriptions/scan", async (
    HttpContext context,
    IGeminiOcrService ocrService,
    IPrescriptionService prescriptionService,
    ILogger<Program> logger) =>
{
    var form = await context.Request.ReadFormAsync();
    var file = form.Files["file"];
    
    if (file == null || file.Length == 0)
        return Results.BadRequest("No file uploaded");
    
    if (!long.TryParse(form["consultationId"], out var consultationId))
        return Results.BadRequest("Invalid consultationId");
    
    if (!long.TryParse(form["patientId"], out var patientId))
        return Results.BadRequest("Invalid patientId");
    
    if (!long.TryParse(form["doctorId"], out var doctorId))
        return Results.BadRequest("Invalid doctorId");
    
    logger.LogInformation("Processing prescription scan for Patient {PatientId}", patientId);
    
    using var ms = new MemoryStream();
    await file.CopyToAsync(ms);
    var imageBytes = ms.ToArray();
    
    var extractedData = await ocrService.ExtractPrescriptionDataAsync(imageBytes, file.ContentType);
    
    var result = await prescriptionService.CreatePrescriptionAsync(new CreatePrescriptionRequest
    {
        ConsultationId = consultationId,
        PatientId = patientId,
        DoctorId = doctorId,
        ImageBytes = imageBytes,
        ContentType = file.ContentType,
        ExtractedData = extractedData
    });
    
    logger.LogInformation("Prescription {PrescriptionId} created successfully", result.PrescriptionId);
    
    return Results.Ok(result);
})
.WithTags("Prescriptions")
.DisableAntiforgery();

app.MapGet("/api/v1/prescriptions/{id}", async (
    long id,
    IPrescriptionService prescriptionService) =>
{
    var prescription = await prescriptionService.GetPrescriptionAsync(id);
    return prescription is not null ? Results.Ok(prescription) : Results.NotFound();
})
.WithTags("Prescriptions");

app.MapGet("/api/v1/patients/{patientId}/prescriptions", async (
    long patientId,
    IPrescriptionService prescriptionService) =>
{
    var prescriptions = await prescriptionService.GetPatientPrescriptionsAsync(patientId);
    return Results.Ok(prescriptions);
})
.WithTags("Prescriptions");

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

// ============================================================================
// LAB RESULTS ENDPOINTS
// ============================================================================
app.MapPost("/api/v1/lab-results/scan", async (
    HttpContext context,
    IGeminiOcrService ocrService,
    ILabResultService labResultService,
    ILogger<Program> logger) =>
{
    var form = await context.Request.ReadFormAsync();
    var file = form.Files["file"];
    
    if (file == null || file.Length == 0)
        return Results.BadRequest("No file uploaded");
    
    if (!long.TryParse(form["patientId"], out var patientId))
        return Results.BadRequest("Invalid patientId");
    
    long? labId = null;
    if (long.TryParse(form["labId"], out var parsedLabId))
        labId = parsedLabId;
    
    logger.LogInformation("Processing lab result scan for Patient {PatientId}", patientId);
    
    using var ms = new MemoryStream();
    await file.CopyToAsync(ms);
    var imageBytes = ms.ToArray();
    
    var extractedData = await ocrService.ExtractLabResultDataAsync(imageBytes, file.ContentType);
    
    var result = await labResultService.CreateLabResultAsync(new CreateLabResultRequest
    {
        PatientId = patientId,
        LabId = labId,
        ImageBytes = imageBytes,
        ContentType = file.ContentType,
        ExtractedData = extractedData
    });
    
    logger.LogInformation("Lab result {LabResultId} created successfully", result.LabResultId);
    
    return Results.Ok(result);
})
.WithTags("LabResults")
.DisableAntiforgery();

app.MapGet("/api/v1/lab-results/{id}", async (
    long id,
    ILabResultService labResultService) =>
{
    var labResult = await labResultService.GetLabResultAsync(id);
    return labResult is not null ? Results.Ok(labResult) : Results.NotFound();
})
.WithTags("LabResults");

app.MapGet("/api/v1/patients/{patientId}/lab-results", async (
    long patientId,
    ILabResultService labResultService) =>
{
    var labResults = await labResultService.GetPatientLabResultsAsync(patientId);
    return Results.Ok(labResults);
})
.WithTags("LabResults");

// ============================================================================
// PATIENT ENDPOINTS
// ============================================================================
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
    IPatientService patientService) =>
{
    var patient = await patientService.CreatePatientAsync(request);
    return Results.Created($"/api/v1/patients/{patient.Id}", patient);
})
.WithTags("Patients");

// ============================================================================
// DATABASE MIGRATION & SEEDING (flag-driven — deploy/railway/README.md)
// MIGRATE_ON_STARTUP=true  → Database.Migrate() at boot (single-instance Railway;
//                            the alternative is `dotnet ef database update` from a
//                            workstation over the public connection string)
// SEED_TEST_USERS=true     → run the 5-test-user seeder (Development always seeds;
//                            unset this in production once real accounts exist)
// ============================================================================
var migrateOnStartup = app.Configuration.GetValue<bool>("MIGRATE_ON_STARTUP", false);
var seedTestUsers = app.Configuration.GetValue<bool>("SEED_TEST_USERS", false) || app.Environment.IsDevelopment();

if (migrateOnStartup || seedTestUsers)
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<MedConnectDbContext>();

    try
    {
        if (migrateOnStartup)
        {
            var pending = (await dbContext.Database.GetPendingMigrationsAsync()).ToList();
            Log.Information("MIGRATE_ON_STARTUP: {Count} pending migration(s){List}",
                pending.Count, pending.Count > 0 ? ": " + string.Join(", ", pending) : "");
            await dbContext.Database.MigrateAsync();
            Log.Information("✅ Database migrated");
        }
        else
        {
            Log.Information("Checking database connection...");
            await dbContext.Database.CanConnectAsync();
            Log.Information("✅ Database connection successful");
        }

        if (seedTestUsers)
        {
            var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
            await seeder.SeedAsync();
        }
    }
    catch (Exception ex)
    {
        Log.Warning(ex, "⚠️ Database setup failed: {Message}", ex.Message);
    }
}

Log.Information("Starting MedConnect API on {Environment}", app.Environment.EnvironmentName);
Log.Information("GCP Project: {ProjectId}", builder.Configuration["GCP:ProjectId"]);
Log.Information("GCP Location: {Location}", builder.Configuration["GCP:Location"]);

app.Run();
