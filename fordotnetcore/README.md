# MedConnect .NET Core Backend

## AI-Powered Medical Practice Management API

A HIPAA-compliant healthcare backend built with **ASP.NET Core 8**, **Entity Framework Core**, **MongoDB**, and **Google Gemini AI** for OCR extraction of handwritten medical documents.

---

## 🏗️ Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                    ASP.NET Core 8 Minimal APIs                   │
├─────────────────────────────────────────────────────────────────┤
│  Controllers/Endpoints                                           │
│  ├── /api/v1/consultations    Consultation CRUD + OCR            │
│  ├── /api/v1/patients         Patient management                 │
│  ├── /api/v1/prescriptions    Prescription sharing               │
│  ├── /api/v1/lab-results      Lab result uploads                 │
│  └── /hubs/notifications      SignalR real-time                  │
├─────────────────────────────────────────────────────────────────┤
│  Services Layer                                                  │
│  ├── GeminiOcrService         AI document extraction             │
│  ├── ConsultationService      Business logic                     │
│  ├── PatientService           Patient management                 │
│  └── PrescriptionService      Prescription workflows             │
├─────────────────────────────────────────────────────────────────┤
│  Data Layer                                                      │
│  ├── PostgreSQL (EF Core)     Relational data + PostGIS          │
│  ├── MongoDB                  Document storage (OCR results)     │
│  └── Redis                    Caching & sessions                 │
└─────────────────────────────────────────────────────────────────┘
```

---

## 🚀 Quick Start

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop)
- [Google Cloud Account](https://cloud.google.com/) with Vertex AI enabled

### 1. Clone and Setup

```bash
# Clone the repository
git clone https://github.com/your-org/medconnect-api.git
cd medconnect-api

# Copy environment template
cp .env.example .env

# Edit .env with your GCP Project ID
```

### 2. Start Infrastructure

```bash
# Start PostgreSQL, MongoDB, Redis
docker-compose up -d postgres mongo redis

# Verify services are running
docker-compose ps
```

### 3. Run the API

```bash
# Restore packages
dotnet restore

# Run database migrations
dotnet ef database update

# Start the API
dotnet run

# API available at: https://localhost:5001
# Swagger UI at: https://localhost:5001/swagger
```

---

## 🔐 Security & HIPAA Compliance

### Built-in Security Features

| Feature | Implementation |
|---------|----------------|
| **Authentication** | JWT Bearer + ASP.NET Core Identity |
| **Authorization** | Role-based (Doctor, Patient, Pharmacy, Lab) |
| **Encryption at Rest** | AES-256 via PostgreSQL + MongoDB |
| **Encryption in Transit** | TLS 1.3 enforced |
| **Audit Logging** | Serilog with 7-year retention |
| **Session Management** | 15-minute timeout, secure cookies |
| **API Security** | Rate limiting, CORS, HTTPS only |

### Vertex AI for HIPAA Compliance

```csharp
// Use Vertex AI (NOT Google AI Studio) for PHI data
var client = new Client(
    project: "your-project-id",
    location: "us-central1",
    vertexAI: true  // IMPORTANT: Ensures BAA coverage
);
```

> ⚠️ **Important**: Sign a BAA with Google Cloud before processing PHI.

---

## 📁 Project Structure

```
MedConnect.NET/
├── Program.cs                    # Application entry point
├── appsettings.json              # Configuration
├── MedConnect.Api.csproj         # Project file
│
├── Models/
│   └── Entities.cs               # EF Core entities (User, Doctor, Patient, etc.)
│
├── Data/
│   └── MedConnectDbContext.cs    # EF Core DbContext
│
├── Services/
│   ├── GeminiOcrService.cs       # AI document extraction
│   ├── ConsultationService.cs    # Consultation logic
│   ├── PatientService.cs         # Patient management
│   └── PrescriptionService.cs    # Prescription workflows
│
├── Validators/
│   └── RequestValidators.cs      # FluentValidation rules
│
├── Hubs/
│   └── NotificationHub.cs        # SignalR hub
│
└── docker-compose.yml            # Development infrastructure
```

---

## 🔌 API Endpoints

### Consultations

| Method | Endpoint | Description |
|--------|----------|-------------|
| `POST` | `/api/v1/consultations/scan` | Upload & OCR process image |
| `GET` | `/api/v1/consultations/{id}` | Get consultation by ID |
| `GET` | `/api/v1/patients/{patientId}/consultations` | Patient timeline |

### Patients

| Method | Endpoint | Description |
|--------|----------|-------------|
| `GET` | `/api/v1/patients/search?phone=xxx` | Find patient by phone |
| `POST` | `/api/v1/patients` | Create new patient |

### Prescriptions

| Method | Endpoint | Description |
|--------|----------|-------------|
| `POST` | `/api/v1/prescriptions/share` | Share with pharmacy |

### Lab Results

| Method | Endpoint | Description |
|--------|----------|-------------|
| `POST` | `/api/v1/lab-results/scan` | Upload & OCR lab report |

---

## 🧠 Gemini AI Integration

### OCR Extraction Flow

```
┌──────────────┐     ┌──────────────┐     ┌──────────────┐
│   Flutter    │────▶│  ASP.NET     │────▶│  Gemini      │
│   (Image)    │     │  API         │     │  1.5 Pro     │
└──────────────┘     └──────────────┘     └──────────────┘
                            │                    │
                            │                    ▼
                            │              ┌──────────────┐
                            │              │  Structured  │
                            │              │  JSON        │
                            │              └──────────────┘
                            │                    │
                            ▼                    ▼
                     ┌──────────────┐     ┌──────────────┐
                     │  PostgreSQL  │◀────│  MongoDB     │
                     │  (Relations) │     │  (Documents) │
                     └──────────────┘     └──────────────┘
```

### Supported Document Types

- ✅ Handwritten prescriptions
- ✅ Lab reports (variable formats)
- ✅ Consultation notes
- ✅ Referral letters

---

## 🗄️ Database Schema

### PostgreSQL (Relational)

```sql
-- Core tables with BIGSERIAL IDs for performance
users           -- Authentication
doctors         -- Doctor profiles
patients        -- Patient profiles
consultations   -- Links to MongoDB documents
prescriptions   -- Prescription status & sharing
pharmacies      -- Pharmacy profiles
labs            -- Lab profiles
lab_results     -- Lab result references
deliveries      -- Delivery tracking
```

### MongoDB (Documents)

```javascript
// consultation_records collection
{
  consultation_id: 12345,  // Links to PostgreSQL
  extracted_data: {
    chief_complaint: "...",
    symptoms: [...],
    diagnosis: [...],
    vitals: {...}
  }
}
```

---

## 🔧 Configuration

### Environment Variables

| Variable | Description | Required |
|----------|-------------|----------|
| `ConnectionStrings__PostgreSQL` | PostgreSQL connection string | ✅ |
| `ConnectionStrings__MongoDB` | MongoDB connection string | ✅ |
| `VertexAI__ProjectId` | GCP Project ID | ✅ |
| `VertexAI__Location` | GCP Region (e.g., us-central1) | ✅ |
| `Jwt__Secret` | JWT signing key (32+ chars) | ✅ |

---

## 📦 Dependencies

| Package | Version | Purpose |
|---------|---------|---------|
| `Google.GenAI` | 1.0.0 | Official Gemini SDK |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 8.0.x | PostgreSQL + PostGIS |
| `MongoDB.Driver` | 2.28.x | MongoDB access |
| `FluentValidation` | 11.x | Request validation |
| `Serilog` | 8.x | Structured logging |
| `Microsoft.AspNetCore.SignalR` | Built-in | Real-time notifications |

---

## 🧪 Testing

```bash
# Run unit tests
dotnet test

# Run with coverage
dotnet test --collect:"XPlat Code Coverage"
```

---

## 🚢 Deployment

### Azure (Recommended for HIPAA)

```bash
# Deploy to Azure App Service
az webapp up --name medconnect-api --resource-group medconnect-rg

# Enable HIPAA-compliant settings
az webapp config set --name medconnect-api \
  --resource-group medconnect-rg \
  --min-tls-version 1.2 \
  --https-only true
```

### Docker

```bash
# Build image
docker build -t medconnect-api .

# Run container
docker run -p 5000:8080 medconnect-api
```

---

## 📄 License

Proprietary - All rights reserved.

---

## 🤝 Support

For technical support, contact: support@medconnect.app
