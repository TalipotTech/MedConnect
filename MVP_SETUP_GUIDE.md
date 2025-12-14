# MedConnect - Complete MVP Setup Guide

This guide will help you set up the complete MedConnect system: Backend (FastAPI) + Databases (GCP) + Mobile App (Flutter)

## Overview

```
┌─────────────────────────────────────────────────────┐
│  Flutter Mobile App (Android/iOS)                   │
│  - Doctor/Pharmacy/Lab/Delivery Agent Modules       │
└────────────────┬────────────────────────────────────┘
                 │
                 ▼ HTTP/WebSocket
┌─────────────────────────────────────────────────────┐
│  FastAPI Backend (Python)                           │
│  - REST API + Gemini AI Integration                 │
└────┬────────────┬──────────────┬─────────────────────┘
     │            │              │
     ▼            ▼              ▼
┌─────────┐  ┌────────────┐  ┌──────────────┐
│Cloud SQL│  │  MongoDB   │  │Cloud Storage │
│PostgreSQL│  │   Atlas    │  │   (GCS)      │
└─────────┘  └────────────┘  └──────────────┘
```

## Prerequisites

- Windows 10/11
- Python 3.11+
- Flutter SDK 3.0+
- Google Cloud SDK
- Git
- VS Code or Android Studio

## Part 1: GCP Setup (Databases)

### Step 1.1: Install Google Cloud SDK

```powershell
# Download from: https://cloud.google.com/sdk/docs/install
# Or use Chocolatey
choco install gcloudsdk
```

### Step 1.2: Run GCP Setup Script

```powershell
cd "e:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect"

# Review the script first
Get-Content setup-gcp.ps1

# Run the setup (this will take 10-15 minutes)
.\setup-gcp.ps1
```

The script will:
- Authenticate with GCP
- Create Cloud SQL PostgreSQL instance
- Create Cloud Storage bucket
- Create service account with permissions
- Download Cloud SQL Proxy

### Step 1.3: Setup MongoDB Atlas

Since GCP MongoDB is expensive, use MongoDB Atlas free tier:

1. Go to https://www.mongodb.com/cloud/atlas/register
2. Sign up with: `learning@ensate.in`
3. Create Organization: "Ensate"
4. Create Project: "MedConnect"
5. Build a Database → Free (M0) → AWS Mumbai (ap-south-1)
6. Create user: `medconnect_user` / `DevPass@123`
7. Network Access → Add IP: `0.0.0.0/0` (Allow from anywhere for dev)
8. Get connection string → Copy it

### Step 1.4: Initialize Databases

```powershell
# Terminal 1: Start Cloud SQL Proxy
.\cloud-sql-proxy.exe --port 5432 booming-being-472504-s5:asia-south1:medconnect-postgres
```

```powershell
# Terminal 2: Run PostgreSQL schema
psql "host=127.0.0.1 port=5432 dbname=medconnect user=medconnect_user password=DevUser@123" -f database/01_schema.sql
```

```powershell
# Terminal 3: Initialize MongoDB
mongosh "YOUR_MONGODB_ATLAS_CONNECTION_STRING" --file database/02_mongodb_init.js
```

## Part 2: Backend Setup (FastAPI)

### Step 2.1: Create Virtual Environment

```powershell
cd backend

# Create venv
python -m venv venv

# Activate venv
.\venv\Scripts\Activate.ps1

# Install dependencies
pip install -r requirements.txt
```

### Step 2.2: Configure Environment

```powershell
# Copy example env
cp .env.example .env

# Edit .env with your actual values
notepad .env
```

Update these values in `.env`:

```env
# PostgreSQL (use Cloud SQL Proxy)
POSTGRES_HOST=127.0.0.1
POSTGRES_PORT=5432
POSTGRES_USER=medconnect_user
POSTGRES_PASSWORD=DevUser@123
POSTGRES_DB=medconnect

# MongoDB Atlas (from Step 1.3)
MONGODB_URL=mongodb+srv://medconnect_user:DevPass@123@cluster0.xxxxx.mongodb.net/medconnect?retryWrites=true&w=majority

# Google Cloud
GOOGLE_CLOUD_PROJECT=booming-being-472504-s5
GOOGLE_APPLICATION_CREDENTIALS=medconnect-sa-key.json
GCS_BUCKET_NAME=medconnect-images-dev

# Gemini AI
GEMINI_MODEL=gemini-1.5-pro-001
GEMINI_REGION=asia-south1

# Secret Key (generate new one)
SECRET_KEY=your-super-secret-key-change-this-min-32-characters
```

### Step 2.3: Move Service Account Key

```powershell
# Move the key downloaded by setup script
Move-Item ..\medconnect-sa-key.json .
```

### Step 2.4: Start Backend

```powershell
# Make sure Cloud SQL Proxy is running in another terminal

# Start FastAPI
python main.py
```

Backend should now be running at: http://localhost:8000

Test it:
```powershell
curl http://localhost:8000/health
```

## Part 3: Flutter App Setup

### Step 3.1: Install Flutter

```powershell
# Download from: https://docs.flutter.dev/get-started/install/windows
# Or use Chocolatey
choco install flutter

# Verify installation
flutter doctor
```

### Step 3.2: Install Dependencies

```powershell
cd ..\medconnect_app

# Get dependencies
flutter pub get

# Generate code for JSON serialization
flutter pub run build_runner build --delete-conflicting-outputs
```

### Step 3.3: Configure API URL

Edit `lib/core/constants/api_constants.dart`:

```dart
// For Android Emulator
static const String baseUrl = 'http://10.0.2.2:8000/api/v1';

// For iOS Simulator
static const String baseUrl = 'http://localhost:8000/api/v1';

// For Physical Device (replace with your PC's IP)
static const String baseUrl = 'http://192.168.1.100:8000/api/v1';
```

To find your PC's IP:
```powershell
ipconfig | findstr IPv4
```

### Step 3.4: Run Flutter App

```powershell
# Check connected devices
flutter devices

# Run app
flutter run
```

## Part 4: Testing the Complete System

### Test 1: Register and Login

1. Open Flutter app
2. Tap "Register"
3. Fill form:
   - Role: Doctor
   - Full Name: Dr. Test User
   - Phone: +919876543210
   - Password: Test@123
4. Tap "Register"
5. Login with same credentials

### Test 2: Create Patient

1. From Dashboard → "Find Patient"
2. Search for patient (will be empty)
3. Create new patient:
   - Name: Test Patient
   - Phone: +919999999999
   - Age, Gender, etc.
4. Save

### Test 3: Create Consultation

1. Select patient
2. Tap "New Consultation"
3. Take photo of handwritten note (or use sample)
4. Wait for AI processing
5. View extracted data

### Test 4: Check Backend

```powershell
# View Swagger docs
start http://localhost:8000/docs

# Test endpoints
curl http://localhost:8000/api/v1/patients
```

### Test 5: Check Databases

```powershell
# Check PostgreSQL
psql "host=127.0.0.1 port=5432 dbname=medconnect user=medconnect_user password=DevUser@123"
\dt
SELECT * FROM patients;

# Check MongoDB
mongosh "YOUR_MONGODB_CONNECTION_STRING"
use medconnect
db.consultation_records.find().pretty()
```

## System Health Checklist

Before testing, ensure all services are running:

- [ ] Cloud SQL Proxy: `.\cloud-sql-proxy.exe --port 5432 ...`
- [ ] MongoDB Atlas: Connection string works
- [ ] FastAPI Backend: http://localhost:8000/health returns 200
- [ ] Flutter App: App launches and shows login screen

## Troubleshooting

### Backend won't start

```powershell
# Check Python version
python --version  # Should be 3.11+

# Check dependencies
pip list

# Reinstall dependencies
pip install -r requirements.txt --force-reinstall
```

### Flutter won't run

```powershell
# Clean and rebuild
flutter clean
flutter pub get
flutter pub run build_runner build --delete-conflicting-outputs

# Check Flutter doctor
flutter doctor -v
```

### Cannot connect to backend from app

- Check backend is running: http://localhost:8000/health
- Check API URL in `api_constants.dart`
- For Android Emulator: Use `10.0.2.2` not `localhost`
- For Physical Device: Use PC's local IP
- Check Windows Firewall allows port 8000

### Database connection errors

```powershell
# Check Cloud SQL Proxy is running
Get-Process cloud-sql-proxy

# Restart proxy
.\cloud-sql-proxy.exe --port 5432 booming-being-472504-s5:asia-south1:medconnect-postgres

# Test connection
psql "host=127.0.0.1 port=5432 dbname=medconnect user=medconnect_user password=DevUser@123" -c "\dt"
```

### Gemini AI errors

- Check service account has Vertex AI User role
- Verify `GOOGLE_APPLICATION_CREDENTIALS` path is correct
- Check Vertex AI API is enabled:
  ```powershell
  gcloud services list --enabled | findstr aiplatform
  ```

## Daily Development Workflow

**Terminal 1** (Cloud SQL Proxy):
```powershell
cd "e:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect"
.\cloud-sql-proxy.exe --port 5432 booming-being-472504-s5:asia-south1:medconnect-postgres
```

**Terminal 2** (Backend):
```powershell
cd "e:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\backend"
.\venv\Scripts\Activate.ps1
python main.py
```

**Terminal 3** (Flutter):
```powershell
cd "e:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\medconnect_app"
flutter run
```

## Next Development Steps

1. ✅ Complete backend API
2. ✅ Complete Flutter app structure
3. 🔲 Implement patient search in Flutter
4. 🔲 Implement camera capture for consultations
5. 🔲 Display AI-extracted consultation data
6. 🔲 Implement prescription sharing
7. 🔲 Add pharmacy module
8. 🔲 Add delivery tracking
9. 🔲 Implement WebSocket notifications
10. 🔲 Add unit tests
11. 🔲 Add integration tests
12. 🔲 Deploy to production

## Cost Management

Current setup costs ~$15-25/month:
- Cloud SQL: ~$10
- MongoDB Atlas: $0 (free tier)
- Cloud Storage: ~$0.50
- Gemini AI: ~$5-15 (pay per use)

To minimize costs:
- Stop Cloud SQL when not in use
- Use local PostgreSQL for development
- Use Gemini Flash model for testing

## Support

- Backend Issues: Check `backend/README.md`
- Flutter Issues: Check `medconnect_app/README.md`
- GCP Issues: Check `GCP_SETUP_GUIDE.md`

## Resources

- FastAPI Docs: https://fastapi.tiangolo.com/
- Flutter Docs: https://docs.flutter.dev/
- GCP Docs: https://cloud.google.com/docs
- MongoDB Atlas: https://www.mongodb.com/docs/atlas/
- Gemini AI: https://cloud.google.com/vertex-ai/docs/generative-ai/model-reference/gemini

---

**Ready to start? Run the GCP setup script first!**

```powershell
.\setup-gcp.ps1
```
