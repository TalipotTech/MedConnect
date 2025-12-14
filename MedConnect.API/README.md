# MedConnect .NET Core Backend

## Overview
Medical record management system with AI-powered OCR using Google Cloud Platform services.

## Technology Stack
- **.NET 8.0** - Core framework
- **Entity Framework Core 8.0** with **Npgsql** - PostgreSQL ORM with PostGIS support
- **MongoDB.Driver** - NoSQL document storage
- **Google Cloud Platform**:
  - **Vertex AI (Gemini 1.5 Pro)** - Medical document OCR
  - **Cloud Storage** - Image storage
  - **Cloud SQL (PostgreSQL 15)** - Relational data with PostGIS
- **Serilog** - HIPAA audit logging
- **JWT Bearer** - Authentication
- **BCrypt** - Password hashing

## Prerequisites
1. **.NET 8.0 SDK** - [Download](https://dotnet.microsoft.com/download/dotnet/8.0)
2. **Cloud SQL Proxy** - Already running on port 5433
3. **GCP Application Default Credentials** - Already configured

## Setup Instructions

### 1. Restore NuGet Packages
```powershell
cd "e:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\MedConnect.API"
dotnet restore
```

### 2. Apply Database Migrations
```powershell
# Install EF Core CLI tools (if not already installed)
dotnet tool install --global dotnet-ef

# Create initial migration
dotnet ef migrations add InitialCreate

# Apply migration to database (Cloud SQL Proxy must be running on port 5433)
dotnet ef database update
```

### 3. Run the Application
```powershell
# Development mode
dotnet run

# Production mode
dotnet run --configuration Release
```

The API will be available at:
- HTTP: `http://localhost:5000`
- HTTPS: `https://localhost:5001`
- Swagger: `http://localhost:5000/swagger`

## Configuration

### appsettings.json
Key configurations:
- **ConnectionStrings:PostgreSQL** - Points to Cloud SQL Proxy on port 5433
- **ConnectionStrings:MongoDB** - MongoDB Atlas connection string
- **GCP:ProjectId** - `booming-being-472504-s5`
- **GCP:Location** - `asia-south1`
- **GCP:BucketName** - `medconnect-images-dev`
- **VertexAI:Model** - `gemini-1.5-pro-001`

### Environment Variables (for Docker/Cloud Run)
```bash
ASPNETCORE_ENVIRONMENT=Production
ConnectionStrings__PostgreSQL="Host=<cloud-sql-host>;Port=5432;..."
ConnectionStrings__MongoDB="mongodb+srv://..."
GCP__ProjectId="booming-being-472504-s5"
```

## API Endpoints

### System
- `GET /health` - Health check
- `GET /api/system/info` - System information

### Authentication (TODO)
- `POST /api/auth/register` - Register user
- `POST /api/auth/login` - Login
- `POST /api/auth/refresh` - Refresh token

### Consultations (TODO)
- `POST /api/consultations/scan` - Upload and process consultation image
- `GET /api/consultations/{id}` - Get consultation details
- `GET /api/patients/{patientId}/consultations` - Get patient consultations

## Docker Build & Deploy

### Local Docker Build
```powershell
# Build image
docker build -t medconnect-api:latest -f Dockerfile .

# Run container (requires Cloud SQL connection)
docker run -p 8080:8080 `
  -e ConnectionStrings__PostgreSQL="Host=<ip>;Port=5432;..." `
  -e ConnectionStrings__MongoDB="mongodb+srv://..." `
  -e GCP__ProjectId="booming-being-472504-s5" `
  medconnect-api:latest
```

### Deploy to GCP Cloud Run
```powershell
# Authenticate with GCP
gcloud auth login
gcloud config set project booming-being-472504-s5

# Build and push to Container Registry
gcloud builds submit --tag gcr.io/booming-being-472504-s5/medconnect-api

# Deploy to Cloud Run
gcloud run deploy medconnect-api `
  --image gcr.io/booming-being-472504-s5/medconnect-api `
  --region asia-south1 `
  --platform managed `
  --allow-unauthenticated `
  --set-env-vars "ASPNETCORE_ENVIRONMENT=Production" `
  --add-cloudsql-instances booming-being-472504-s5:asia-south1:medconnect-postgres
```

## Development Workflow

### Database Changes
1. Modify entity models in `Models/`
2. Create migration: `dotnet ef migrations add <MigrationName>`
3. Review generated migration in `Migrations/`
4. Apply: `dotnet ef database update`
5. Rollback if needed: `dotnet ef database update <PreviousMigration>`

### Adding New Services
1. Create interface in `Services/I<ServiceName>.cs`
2. Implement service in `Services/<ServiceName>.cs`
3. Register in `Program.cs`: `builder.Services.AddScoped<IServiceName, ServiceName>()`

## Troubleshooting

### Database Connection Issues
- Ensure Cloud SQL Proxy is running: `cloud-sql-proxy.exe booming-being-472504-s5:asia-south1:medconnect-postgres --port 5433`
- Test connection: `Test-NetConnection 127.0.0.1 -Port 5433`
- Check credentials in `appsettings.json`

### Vertex AI Authentication
- Verify Application Default Credentials: `gcloud auth application-default print-access-token`
- Check project ID matches configuration
- Ensure Vertex AI API is enabled: `gcloud services enable aiplatform.googleapis.com`

### MongoDB Connection
- Password must be URL-encoded: `@` → `%40`
- Test connection string in MongoDB Compass
- Check IP whitelist in MongoDB Atlas (should allow current IP or 0.0.0.0/0)

## Project Structure
```
MedConnect.API/
├── Models/              # Entity models (EF Core)
│   ├── User.cs
│   ├── Doctor.cs
│   ├── Patient.cs
│   ├── Consultation.cs
│   ├── Prescription.cs
│   └── ...
├── Data/
│   └── MedConnectDbContext.cs
├── Services/            # Business logic
│   ├── GeminiOcrService.cs
│   └── CloudStorageService.cs
├── Controllers/         # API endpoints (TODO)
├── Migrations/          # EF Core migrations
├── Program.cs           # Application startup
├── appsettings.json     # Configuration
└── Dockerfile           # Container image
```

## Next Steps
1. ✅ Entity models created
2. ✅ DbContext configured with PostGIS
3. ✅ Gemini OCR service updated for GCP
4. ✅ Cloud Storage service implemented
5. ✅ Program.cs configured
6. ✅ Dockerfile created
7. ⏳ Run migrations: `dotnet ef migrations add InitialCreate && dotnet ef database update`
8. ⏳ Create API controllers
9. ⏳ Implement authentication service with JWT
10. ⏳ Test with Flutter mobile app
