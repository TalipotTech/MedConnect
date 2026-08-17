using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Suhamai.Api.Data;
using Suhamai.Api.Data.Mongo;
using Suhamai.Api.Services;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// ============================================
// DATABASE CONFIGURATION
// ============================================

// MS SQL Server
var sqlConnectionString = builder.Configuration.GetConnectionString("SqlServer")
    ?? Environment.GetEnvironmentVariable("SQL_CONNECTION_STRING");

builder.Services.AddDbContext<SuhamaiDbContext>(options =>
    options.UseSqlServer(sqlConnectionString, sqlOptions =>
    {
        sqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
        sqlOptions.CommandTimeout(30);
    }));

// MongoDB
builder.Services.AddSingleton<MongoDbContext>();

// ============================================
// AI SERVICES
// ============================================

// Gemini OCR Service
builder.Services.AddHttpClient<IGeminiOcrService, GeminiOcrService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(60);
});

// Claude AI Service (for chatbot)
builder.Services.AddHttpClient<IClaudeAiService, ClaudeAiService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
});

// Medicine Analysis Service (Claude)
builder.Services.Configure<ClaudeSettings>(
    builder.Configuration.GetSection("Claude"));

builder.Services.AddHttpClient<MedicineAnalysisService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(60);
});

// Health Analysis Service (Claude + multi-document analysis)
builder.Services.AddScoped<HealthAnalysisService>();

// Enhanced Medicine Service (with brands, combinations, ads)
builder.Services.AddHttpClient<EnhancedMedicineService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(90); // Longer timeout for comprehensive queries
});

// Sponsored Content Service (Revenue Generation)
builder.Services.AddScoped<ISponsoredContentService, SponsoredContentService>();

// Clinical Decision Support Service (CDSS)
builder.Services.AddHttpClient<ClinicalDecisionSupportService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(120); // Longer timeout for complex analysis
});

// ============================================
// AUTHENTICATION
// ============================================

var jwtKey = builder.Configuration["Jwt:Key"] 
    ?? Environment.GetEnvironmentVariable("JWT_SECRET_KEY")
    ?? "your-256-bit-secret-key-here-min-32-chars";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "suhamai.com",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "suhamai-app",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ProviderOnly", policy => 
        policy.RequireClaim("userType", "Provider"));
    options.AddPolicy("PatientOnly", policy => 
        policy.RequireClaim("userType", "Patient"));
    options.AddPolicy("AdminOnly", policy => 
        policy.RequireClaim("userType", "Admin"));
});

// ============================================
// API CONFIGURATION
// ============================================

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Suham.AI API",
        Version = "v2.0",
        Description = "AI-powered prescription management platform",
        Contact = new OpenApiContact
        {
            Name = "Suham.AI Support",
            Email = "support@suhamai.com"
        }
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Health Checks
builder.Services.AddHealthChecks()
    .AddSqlServer(sqlConnectionString!, name: "sqlserver")
    .AddMongoDb(
        builder.Configuration.GetConnectionString("MongoDB") ?? "mongodb://localhost:27017",
        name: "mongodb"
    );

// ============================================
// BUILD APP
// ============================================

var app = builder.Build();

// ============================================
// MIDDLEWARE PIPELINE
// ============================================

// Swagger (all environments for now)
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Suham.AI API v2.0");
    c.RoutePrefix = "swagger";
});

app.UseHttpsRedirection();
app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

// Health check endpoints
app.MapHealthChecks("/health");
app.MapHealthChecks("/health/ready");

app.MapControllers();

// ============================================
// DATABASE MIGRATION
// ============================================

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SuhamaiDbContext>();
    
    if (app.Environment.IsDevelopment())
    {
        // Auto-migrate in development
        db.Database.Migrate();
    }
    else
    {
        // Just ensure database exists in production
        db.Database.EnsureCreated();
    }
}

// ============================================
// RUN APP
// ============================================

var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
app.Urls.Add($"http://0.0.0.0:{port}");

app.Run();
