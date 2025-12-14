# MedConnect - Development Setup Guide

Complete guide to set up and run the MedConnect application.

## Quick Start Overview

MedConnect consists of:
1. **Backend API** (FastAPI + Python) - AI processing and data management
2. **PostgreSQL Database** - Structured data (users, relationships)
3. **MongoDB Database** - Flexible medical records
4. **Google Cloud Services** - AI (Gemini) and Storage

## Prerequisites Checklist

- [ ] Python 3.11+
- [ ] PostgreSQL 14+ with PostGIS
- [ ] MongoDB 6.0+
- [ ] Google Cloud Platform account
- [ ] Git

## Step-by-Step Setup

### 1. Clone and Navigate

```powershell
cd "e:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect"
```

### 2. Backend Setup

```powershell
# Navigate to backend
cd backend

# Create and activate virtual environment
python -m venv venv
.\venv\Scripts\activate

# Install dependencies
pip install -r requirements.txt
```

### 3. PostgreSQL Setup

```powershell
# Install PostgreSQL (if not installed)
# Download from: https://www.postgresql.org/download/windows/

# Create database and user
psql -U postgres
```

In PostgreSQL shell:
```sql
CREATE DATABASE medconnect;
CREATE USER medconnect_user WITH PASSWORD 'YourSecurePassword123';
GRANT ALL PRIVILEGES ON DATABASE medconnect TO medconnect_user;
\c medconnect
CREATE EXTENSION IF NOT EXISTS postgis;
CREATE EXTENSION IF NOT EXISTS pg_trgm;
\q
```

Run schema:
```powershell
cd ..
psql -U medconnect_user -d medconnect -f database/01_schema.sql
```

### 4. MongoDB Setup

```powershell
# Install MongoDB (if not installed)
# Download from: https://www.mongodb.com/try/download/community

# Start MongoDB service
net start MongoDB

# Connect and initialize
mongosh
```

In MongoDB shell:
```javascript
use medconnect

// Run the initialization script
load("E:/DEVELOPMENT/WEBSITE/ENSATE/INHOUSE/Digital Health App/MedConnect/database/02_mongodb_init.js")

exit
```

### 5. Google Cloud Platform Setup

#### 5.1 Create GCP Project

1. Go to [Google Cloud Console](https://console.cloud.google.com)
2. Create new project: "medconnect-app"
3. Note your Project ID

#### 5.2 Enable APIs

```powershell
# Install gcloud CLI if not installed
# Download from: https://cloud.google.com/sdk/docs/install

# Login
gcloud auth login

# Set project
gcloud config set project YOUR_PROJECT_ID

# Enable required APIs
gcloud services enable aiplatform.googleapis.com
gcloud services enable storage.googleapis.com
```

#### 5.3 Create Storage Bucket

```powershell
# Create bucket for images
gsutil mb -l us-central1 gs://medconnect-images-YOUR_PROJECT_ID
```

#### 5.4 Create Service Account

1. Go to IAM & Admin > Service Accounts
2. Create service account: "medconnect-backend"
3. Grant roles:
   - Vertex AI User
   - Storage Object Admin
4. Create JSON key
5. Download and save to: `backend/credentials/service-account-key.json`

### 6. Environment Configuration

```powershell
cd backend

# Copy example env
copy .env.example .env

# Edit with your values
notepad .env
```

Update these values in `.env`:
```env
# PostgreSQL
POSTGRES_USER=medconnect_user
POSTGRES_PASSWORD=YourSecurePassword123

# MongoDB
MONGODB_USER=
MONGODB_PASSWORD=

# Google Cloud
GCP_PROJECT_ID=YOUR_PROJECT_ID
GCP_BUCKET_NAME=medconnect-images-YOUR_PROJECT_ID
GOOGLE_APPLICATION_CREDENTIALS=credentials/service-account-key.json

# Security (Generate secure random keys)
SECRET_KEY=your-secret-key-min-32-chars-long
JWT_SECRET_KEY=your-jwt-secret-key-min-32-chars
```

To generate secure keys:
```powershell
python -c "import secrets; print(secrets.token_urlsafe(32))"
```

### 7. Verify Setup

```powershell
# Test PostgreSQL connection
psql -U medconnect_user -d medconnect -c "SELECT COUNT(*) FROM users;"

# Test MongoDB connection
mongosh --eval "use medconnect; db.stats()"

# Test Google Cloud authentication
gcloud auth application-default login
```

### 8. Run the Application

```powershell
cd backend

# Activate virtual environment (if not active)
.\venv\Scripts\activate

# Run the server
python main.py
```

You should see:
```
🚀 Starting MedConnect API...
✅ Database connections established
INFO:     Uvicorn running on http://0.0.0.0:8000
```

### 9. Test the API

Open your browser and visit:
- API Documentation: http://localhost:8000/docs
- Health Check: http://localhost:8000/health

Test with PowerShell:
```powershell
# Health check
Invoke-WebRequest -Uri http://localhost:8000/health | Select-Object -Expand Content
```

## Development Workflow

### Running in Development Mode

```powershell
# Backend with auto-reload
cd backend
.\venv\Scripts\activate
uvicorn main:app --reload --host 0.0.0.0 --port 8000
```

### Testing API Endpoints

#### Register a Doctor
```powershell
$body = @{
    phone = "1234567890"
    email = "doctor@example.com"
    password = "SecurePass123"
    role = "doctor"
    full_name = "Dr. John Smith"
} | ConvertTo-Json

Invoke-WebRequest -Uri http://localhost:8000/api/v1/auth/register `
    -Method POST `
    -ContentType "application/json" `
    -Body $body
```

#### Login
```powershell
$body = @{
    phone = "1234567890"
    password = "SecurePass123"
} | ConvertTo-Json

$response = Invoke-WebRequest -Uri http://localhost:8000/api/v1/auth/login `
    -Method POST `
    -ContentType "application/json" `
    -Body $body

$token = ($response.Content | ConvertFrom-Json).access_token
```

## Troubleshooting

### PostgreSQL Issues

**Error: "role does not exist"**
```powershell
psql -U postgres -c "CREATE USER medconnect_user WITH PASSWORD 'password';"
```

**Error: "database does not exist"**
```powershell
psql -U postgres -c "CREATE DATABASE medconnect;"
```

### MongoDB Issues

**Error: "connection refused"**
```powershell
# Check if MongoDB is running
net start MongoDB

# If not installed as service
mongod --dbpath "C:\data\db"
```

### Google Cloud Issues

**Error: "Application Default Credentials are not available"**
```powershell
# Set credentials path
$env:GOOGLE_APPLICATION_CREDENTIALS="E:\...\service-account-key.json"

# Or login with default credentials
gcloud auth application-default login
```

### Python/Dependency Issues

**Error: "Module not found"**
```powershell
# Ensure virtual environment is activated
.\venv\Scripts\activate

# Reinstall dependencies
pip install -r requirements.txt
```

## Project Structure

```
MedConnect/
├── backend/                    # FastAPI backend
│   ├── app/
│   │   ├── routes/            # API endpoints
│   │   ├── services/          # Business logic
│   │   ├── models.py          # Database models
│   │   ├── schemas.py         # Request/response schemas
│   │   └── auth.py            # Authentication
│   ├── credentials/           # GCP service account (gitignored)
│   ├── main.py               # Application entry
│   ├── requirements.txt      # Python dependencies
│   └── .env                  # Environment variables (gitignored)
├── database/
│   ├── 01_schema.sql         # PostgreSQL schema
│   └── 02_mongodb_init.js    # MongoDB initialization
└── [documentation files]
```

## Next Steps

1. **Complete Doctor Profile**:
   - Add API endpoint for doctor registration with license details
   - Implement doctor profile management

2. **Implement Prescriptions**:
   - Create prescription upload endpoint
   - Add pharmacy sharing functionality

3. **Add Lab Results**:
   - Support for various lab report formats
   - Lab result upload and parsing

4. **Flutter Mobile App**:
   - Set up Flutter project
   - Implement camera integration
   - Connect to backend API

## Security Best Practices

1. **Never commit**:
   - `.env` file
   - Service account JSON keys
   - Database passwords

2. **Use secure passwords**:
   - Generate random passwords for databases
   - Use environment variables

3. **HIPAA Compliance**:
   - Enable encryption at rest
   - Use Vertex AI (not AI Studio)
   - Implement audit logging
   - Sign Google Cloud BAA

## Support & Resources

- **FastAPI Documentation**: https://fastapi.tiangolo.com
- **Gemini API**: https://ai.google.dev/docs
- **PostgreSQL**: https://www.postgresql.org/docs/
- **MongoDB**: https://docs.mongodb.com

## Common Commands Reference

```powershell
# Activate virtual environment
.\venv\Scripts\activate

# Run backend
python main.py

# Database backup
pg_dump -U medconnect_user medconnect > backup.sql
mongodump --db medconnect --out ./backup

# Check logs
Get-Content -Path "logs/app.log" -Tail 50 -Wait

# Stop services
# Ctrl+C to stop FastAPI
net stop MongoDB
```

---

**Ready to develop!** 🚀

Your backend should now be running at http://localhost:8000 with interactive API documentation at http://localhost:8000/docs.
