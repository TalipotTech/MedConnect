# 🚀 MedConnect - Quick Start Guide

Get MedConnect running in **3 simple steps**!

## Prerequisites Checklist

Before you begin, make sure you have:

- [ ] Windows 10/11
- [ ] Python 3.11+ installed
- [ ] Google Cloud SDK installed
- [ ] Flutter SDK installed (for mobile app)
- [ ] Git installed

## Step 1: Setup GCP Databases (15 minutes)

### A. Run the automated setup script

```powershell
cd "e:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect"

# Authenticate with GCP
gcloud auth login learning@ensate.in

# Run setup script
.\setup-gcp.ps1
```

This will:
- ✅ Create Cloud SQL PostgreSQL instance
- ✅ Create Cloud Storage bucket
- ✅ Create service account
- ✅ Download Cloud SQL Proxy

**⏰ Wait 10-15 minutes for Cloud SQL to be ready**

### B. Setup MongoDB Atlas (5 minutes)

1. Go to https://www.mongodb.com/cloud/atlas/register
2. Sign up with: `learning@ensate.in`
3. Create free M0 cluster in Mumbai region
4. Create user: `medconnect_user` / `DevPass@123`
5. Network Access → Add IP: `0.0.0.0/0`
6. Copy connection string

### C. Initialize Databases

**Terminal 1 - Start Cloud SQL Proxy:**
```powershell
.\cloud-sql-proxy.exe --port 5432 booming-being-472504-s5:asia-south1:medconnect-postgres
```

**Terminal 2 - Load PostgreSQL Schema:**
```powershell
psql "host=127.0.0.1 port=5432 dbname=medconnect user=medconnect_user password=DevUser@123" -f database/01_schema.sql
```

**Terminal 3 - Initialize MongoDB:**
```powershell
mongosh "YOUR_MONGODB_CONNECTION_STRING" --file database/02_mongodb_init.js
```

## Step 2: Start Backend API (5 minutes)

**Terminal 4 - Backend:**

```powershell
cd backend

# Create virtual environment (first time only)
python -m venv venv

# Activate venv
.\venv\Scripts\Activate.ps1

# Install dependencies (first time only)
pip install -r requirements.txt

# Copy and edit .env file
cp .env.example .env
notepad .env

# Move service account key
Move-Item ..\medconnect-sa-key.json .

# Start backend
python main.py
```

**Edit `.env` file:**
```env
# PostgreSQL
POSTGRES_HOST=127.0.0.1
POSTGRES_PORT=5432
POSTGRES_USER=medconnect_user
POSTGRES_PASSWORD=DevUser@123
POSTGRES_DB=medconnect

# MongoDB (paste your connection string from Step 1B)
MONGODB_URL=mongodb+srv://medconnect_user:DevPass@123@cluster0.xxxxx.mongodb.net/medconnect

# Google Cloud
GOOGLE_CLOUD_PROJECT=booming-being-472504-s5
GOOGLE_APPLICATION_CREDENTIALS=medconnect-sa-key.json
GCS_BUCKET_NAME=medconnect-images-dev
GEMINI_MODEL=gemini-1.5-pro-001
GEMINI_REGION=asia-south1

# Security (generate a new secret key)
SECRET_KEY=your-super-secret-key-min-32-chars-change-this-now
```

**✅ Backend running at: http://localhost:8000**

Test it:
```powershell
curl http://localhost:8000/health
```

## Step 3: Run Flutter App (5 minutes)

**Terminal 5 - Flutter:**

```powershell
cd medconnect_app

# Get dependencies (first time only)
flutter pub get

# Generate code (first time only)
flutter pub run build_runner build --delete-conflicting-outputs

# Find your PC's IP address
ipconfig | findstr IPv4
# Example output: 192.168.1.100

# Edit API URL
notepad lib/core/constants/api_constants.dart
```

**Edit `api_constants.dart`:**
```dart
// For Android Emulator
static const String baseUrl = 'http://10.0.2.2:8000/api/v1';

// For iOS Simulator
static const String baseUrl = 'http://localhost:8000/api/v1';

// For Physical Device (use your PC's IP from ipconfig)
static const String baseUrl = 'http://192.168.1.100:8000/api/v1';
```

**Run the app:**
```powershell
flutter run
```

**✅ Flutter app running on emulator/device**

## 🎉 You're Ready!

### Quick Test

1. **Register**: Open app → Tap "Register" → Fill form → Create account
2. **Login**: Use your credentials to login
3. **Dashboard**: You'll see the doctor dashboard
4. **Backend API**: Visit http://localhost:8000/docs to explore APIs

### Your Running Services

Now you should have 5 terminals running:

1. **Cloud SQL Proxy** - Database connection
2. **PostgreSQL** - (closed after schema load)
3. **MongoDB** - (closed after init)
4. **FastAPI Backend** - API server at http://localhost:8000
5. **Flutter App** - Mobile app on emulator/device

## 📱 Daily Development Workflow

Every day, start these 2 terminals:

**Terminal 1:**
```powershell
cd "e:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect"
.\cloud-sql-proxy.exe --port 5432 booming-being-472504-s5:asia-south1:medconnect-postgres
```

**Terminal 2:**
```powershell
cd "e:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\backend"
.\venv\Scripts\Activate.ps1
python main.py
```

**Terminal 3 (optional - for mobile dev):**
```powershell
cd "e:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\medconnect_app"
flutter run
```

## 🔍 Verify Everything Works

### Test Backend APIs (Swagger)

1. Go to: http://localhost:8000/docs
2. Click "Try it out" on any endpoint
3. Test: `POST /api/v1/auth/register`

### Test Database Connections

```powershell
# PostgreSQL
psql "host=127.0.0.1 port=5432 dbname=medconnect user=medconnect_user password=DevUser@123" -c "SELECT COUNT(*) FROM users;"

# MongoDB
mongosh "YOUR_CONNECTION_STRING" --eval "db.consultation_records.stats()"
```

### Test Flutter App

1. App opens to splash screen
2. Navigates to login screen
3. Can navigate to register screen
4. Forms validate correctly

## 🚨 Common Issues & Fixes

### Issue: "Cloud SQL Proxy connection failed"

**Fix:**
```powershell
# Check instance is running
gcloud sql instances describe medconnect-postgres

# Restart proxy
.\cloud-sql-proxy.exe --port 5432 booming-being-472504-s5:asia-south1:medconnect-postgres
```

### Issue: "Backend can't connect to database"

**Fix:**
1. Check Cloud SQL Proxy is running in Terminal 1
2. Verify `.env` has correct database credentials
3. Test connection manually:
   ```powershell
   psql "host=127.0.0.1 port=5432 dbname=medconnect user=medconnect_user password=DevUser@123"
   ```

### Issue: "Flutter can't connect to backend"

**Fix:**
1. Check backend is running: http://localhost:8000/health
2. For **Android Emulator**: Use `http://10.0.2.2:8000/api/v1`
3. For **Physical Device**: Use your PC's IP (from `ipconfig`)
4. Check Windows Firewall allows port 8000

### Issue: "Gemini AI errors"

**Fix:**
```powershell
# Check API is enabled
gcloud services list --enabled | findstr aiplatform

# Enable if not enabled
gcloud services enable aiplatform.googleapis.com

# Verify service account key path
cd backend
ls medconnect-sa-key.json
```

## 📚 Next Steps

Now that everything is running:

1. 📖 Read [MVP_SETUP_GUIDE.md](MVP_SETUP_GUIDE.md) for detailed documentation
2. 🧪 Explore API at http://localhost:8000/docs
3. 🎨 Customize Flutter UI in `medconnect_app/lib/presentation/screens/`
4. 🔧 Add features to backend in `backend/app/routes/`
5. 📊 View data in PostgreSQL and MongoDB

## 🆘 Need Help?

- **Detailed Setup**: See [MVP_SETUP_GUIDE.md](MVP_SETUP_GUIDE.md)
- **GCP Issues**: See [GCP_SETUP_GUIDE.md](GCP_SETUP_GUIDE.md)
- **Backend Issues**: See [backend/README.md](backend/README.md)
- **Flutter Issues**: See [medconnect_app/README.md](medconnect_app/README.md)
- **Project Overview**: See [PROJECT_SUMMARY.md](PROJECT_SUMMARY.md)

## ✅ Success Checklist

Before considering setup complete, verify:

- [ ] Cloud SQL instance created and running
- [ ] MongoDB Atlas cluster created
- [ ] PostgreSQL schema loaded (15+ tables)
- [ ] MongoDB collections initialized
- [ ] Backend starts without errors
- [ ] http://localhost:8000/health returns 200 OK
- [ ] http://localhost:8000/docs shows API documentation
- [ ] Flutter app compiles and runs
- [ ] Can register a user in Flutter app
- [ ] Can login with registered user

## 🎯 What You Can Do Now

✅ Register doctor accounts
✅ Login with JWT authentication
✅ View dashboard
✅ Test all backend APIs via Swagger
✅ Upload images to Cloud Storage
✅ Process images with Gemini AI
✅ View extracted medical data
✅ Search patients
✅ Create consultations
✅ Share prescriptions
✅ Search pharmacies by location

---

**Ready to build the future of healthcare! 🏥💊📱**

Start with: `.\setup-gcp.ps1`
