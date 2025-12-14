# Google Cloud Platform Setup Guide for MedConnect

## GCP Project Details
- **Project Name**: My First Project
- **Project ID**: `booming-being-472504-s5`
- **Project Number**: 550096046990
- **Organization**: ensate.in
- **Billing Account**: 014F36-626003-6EC3D0

## Prerequisites
- Google Cloud SDK installed
- gcloud CLI configured

## Step 1: Authentication and Project Setup

### Login to GCP
```bash
# Login with your GCP account
gcloud auth login learning@ensate.in

# Set the project
gcloud config set project booming-being-472504-s5

# Verify project is set
gcloud config get-value project
```

## Step 2: Enable Required APIs

```bash
# Enable Cloud SQL Admin API
gcloud services enable sqladmin.googleapis.com

# Enable Cloud Storage
gcloud services enable storage.googleapis.com

# Enable Vertex AI API (for Gemini)
gcloud services enable aiplatform.googleapis.com

# Enable Cloud Firestore API (MongoDB alternative) or use MongoDB Atlas
gcloud services enable firestore.googleapis.com

# Enable Secret Manager (for secure credential storage)
gcloud services enable secretmanager.googleapis.com
```

## Step 3: Create PostgreSQL Instance (Cloud SQL)

### Create PostgreSQL Instance
```bash
# Create Cloud SQL PostgreSQL instance (db-f1-micro for development)
gcloud sql instances create medconnect-postgres \
    --database-version=POSTGRES_15 \
    --tier=db-f1-micro \
    --region=asia-south1 \
    --root-password=MedConnect@Dev123 \
    --storage-type=SSD \
    --storage-size=10GB \
    --storage-auto-increase \
    --backup-start-time=03:00 \
    --enable-bin-log \
    --database-flags=max_connections=100

# Wait for instance to be ready (takes 5-10 minutes)
gcloud sql instances list
```

### Create Database and User
```bash
# Create the medconnect database
gcloud sql databases create medconnect \
    --instance=medconnect-postgres

# Create a database user
gcloud sql users create medconnect_user \
    --instance=medconnect-postgres \
    --password=Talipot@123
```

### Get Connection Details
```bash
# Get instance connection name
gcloud sql instances describe medconnect-postgres --format="value(connectionName)"

# Example output: booming-being-472504-s5:asia-south1:medconnect-postgres
```

### Enable PostGIS Extension
```bash
# Connect to Cloud SQL using Cloud SQL Proxy
# First, download Cloud SQL Proxy
curl -o cloud-sql-proxy https://storage.googleapis.com/cloud-sql-connectors/cloud-sql-proxy/v2.8.0/cloud-sql-proxy.windows.amd64.exe

# Start the proxy
.\cloud-sql-proxy.exe --port 5432 booming-being-472504-s5:asia-south1:medconnect-postgres

# In another terminal, connect using psql
psql "host=127.0.0.1 port=5432 dbname=medconnect user=postgres"

# Enable PostGIS extension
CREATE EXTENSION IF NOT EXISTS postgis;

# Run the schema
\i database/01_schema.sql

# Exit
\q
```

## Step 4: Setup MongoDB (MongoDB Atlas Free Tier)

Since GCP's native MongoDB option is expensive, we'll use MongoDB Atlas free tier:

### Create MongoDB Atlas Account
1. Go to https://www.mongodb.com/cloud/atlas/register
2. Sign up with learning@ensate.in
3. Create a free M0 cluster (512MB)
4. Region: Mumbai (ap-south-1) for low latency

### Get Connection String
```
mongodb+srv://medconnect_user:<password>@cluster0.xxxxx.mongodb.net/medconnect?retryWrites=true&w=majority
```

### Initialize MongoDB Collections
```bash
# Connect using mongosh
mongosh "mongodb+srv://cluster0.xxxxx.mongodb.net/medconnect" --username medconnect_user

# Run initialization script
load("database/02_mongodb_init.js")
```

## Step 5: Setup Cloud Storage Bucket

```bash
# Create a storage bucket for medical images
gcloud storage buckets create gs://medconnect-images-dev \
    --location=asia-south1 \
    --uniform-bucket-level-access

# Set lifecycle policy to delete objects older than 7 years (compliance)
cat > lifecycle.json << EOF
{
  "lifecycle": {
    "rule": [
      {
        "action": {"type": "Delete"},
        "condition": {"age": 2555}
      }
    ]
  }
}
EOF

gcloud storage buckets update gs://medconnect-images-dev \
    --lifecycle-file=lifecycle.json

# Enable versioning for backup
gcloud storage buckets update gs://medconnect-images-dev \
    --versioning
```

## Step 6: Create Service Account for Backend

```bash
# Create service account
gcloud iam service-accounts create medconnect-backend \
    --display-name="MedConnect Backend Service Account"

# Grant necessary permissions
# Cloud SQL Client
gcloud projects add-iam-policy-binding booming-being-472504-s5 \
    --member="serviceAccount:medconnect-backend@booming-being-472504-s5.iam.gserviceaccount.com" \
    --role="roles/cloudsql.client"

# Storage Object Admin
gcloud projects add-iam-policy-binding booming-being-472504-s5 \
    --member="serviceAccount:medconnect-backend@booming-being-472504-s5.iam.gserviceaccount.com" \
    --role="roles/storage.objectAdmin"

# Vertex AI User
gcloud projects add-iam-policy-binding booming-being-472504-s5 \
    --member="serviceAccount:medconnect-backend@booming-being-472504-s5.iam.gserviceaccount.com" \
    --role="roles/aiplatform.user"

# Create and download service account key
gcloud iam service-accounts keys create medconnect-sa-key.json \
    --iam-account=medconnect-backend@booming-being-472504-s5.iam.gserviceaccount.com

# Move the key to backend directory
mv medconnect-sa-key.json backend/
```

## Step 7: Update Backend Environment Variables

Create `backend/.env` file:

```env
# Application
APP_NAME=MedConnect
APP_VERSION=1.0.0
ENVIRONMENT=development
DEBUG=True

# API Server
API_HOST=0.0.0.0
API_PORT=8000

# Security
SECRET_KEY=your-secret-key-change-this-in-production-min-32-chars
ALGORITHM=HS256
ACCESS_TOKEN_EXPIRE_MINUTES=30
REFRESH_TOKEN_EXPIRE_DAYS=7

# PostgreSQL (Cloud SQL)
POSTGRES_HOST=127.0.0.1
POSTGRES_PORT=5432
POSTGRES_USER=medconnect_user
POSTGRES_PASSWORD=DevUser@123
POSTGRES_DB=medconnect

# For production, use Cloud SQL Proxy connection
# POSTGRES_HOST=/cloudsql/booming-being-472504-s5:asia-south1:medconnect-postgres

# MongoDB Atlas
MONGODB_URL=mongodb+srv://medconnect_user:<password>@cluster0.xxxxx.mongodb.net/medconnect?retryWrites=true&w=majority
MONGODB_DB_NAME=medconnect

# Google Cloud
GOOGLE_CLOUD_PROJECT=booming-being-472504-s5
GOOGLE_APPLICATION_CREDENTIALS=medconnect-sa-key.json
GCS_BUCKET_NAME=medconnect-images-dev

# Gemini AI
GEMINI_MODEL=gemini-1.5-pro-001
GEMINI_REGION=asia-south1
GEMINI_MAX_RETRIES=3

# CORS
CORS_ORIGINS=http://localhost:3000,http://localhost:8080,http://localhost:5000

# Redis (Optional - for production)
# REDIS_URL=redis://localhost:6379/0
```

## Step 8: Run Database Migrations

```bash
# Navigate to backend directory
cd backend

# Start Cloud SQL Proxy (keep running in separate terminal)
..\cloud-sql-proxy.exe --port 5432 booming-being-472504-s5:asia-south1:medconnect-postgres

# In another terminal, run schema
cd ..
psql "host=127.0.0.1 port=5432 dbname=medconnect user=medconnect_user password=DevUser@123" -f database/01_schema.sql

# Initialize MongoDB
mongosh "<your-mongodb-atlas-connection-string>" --file database/02_mongodb_init.js
```

## Step 9: Test Backend Connection

```bash
cd backend

# Install dependencies
pip install -r requirements.txt

# Run the backend
python main.py
```

Visit http://localhost:8000/docs to see the API documentation.

## Step 10: Enable Vertex AI Gemini API

```bash
# Enable Vertex AI API
gcloud services enable aiplatform.googleapis.com

# Test Gemini access
gcloud ai models list --region=asia-south1
```

## Cost Estimation (Monthly - Development)

| Service | Configuration | Estimated Cost |
|---------|--------------|----------------|
| Cloud SQL PostgreSQL | db-f1-micro, 10GB SSD | $7-10 |
| MongoDB Atlas | M0 Free Tier | $0 |
| Cloud Storage | <5GB storage, minimal ops | $0.10-0.50 |
| Vertex AI (Gemini) | Pay per request (~100 images/day) | $5-15 |
| Cloud SQL Proxy | Free | $0 |
| **Total** | | **$12-25/month** |

## Security Best Practices

1. **Never commit credentials to git**
   ```bash
   # Add to .gitignore
   echo "*.json" >> .gitignore
   echo ".env" >> .gitignore
   echo "medconnect-sa-key.json" >> .gitignore
   ```

2. **Use Secret Manager for production**
   ```bash
   # Store secrets in Secret Manager
   echo -n "DevUser@123" | gcloud secrets create db-password \
       --data-file=- \
       --replication-policy="automatic"
   ```

3. **Enable Cloud SQL SSL**
   ```bash
   gcloud sql instances patch medconnect-postgres \
       --require-ssl
   ```

4. **Set up VPC for production**
   ```bash
   # Create VPC network
   gcloud compute networks create medconnect-vpc \
       --subnet-mode=auto
   ```

## Troubleshooting

### Cannot connect to Cloud SQL
```bash
# Check if Cloud SQL Proxy is running
tasklist | findstr cloud-sql-proxy

# Check instance status
gcloud sql instances describe medconnect-postgres

# Check firewall rules
gcloud sql instances describe medconnect-postgres --format="get(ipConfiguration.authorizedNetworks)"
```

### Gemini API errors
```bash
# Verify API is enabled
gcloud services list --enabled | findstr aiplatform

# Check service account permissions
gcloud projects get-iam-policy booming-being-472504-s5 \
    --flatten="bindings[].members" \
    --filter="bindings.members:medconnect-backend@*"
```

### Storage access issues
```bash
# Test bucket access
gcloud storage ls gs://medconnect-images-dev

# Set bucket permissions
gcloud storage buckets add-iam-policy-binding gs://medconnect-images-dev \
    --member="serviceAccount:medconnect-backend@booming-being-472504-s5.iam.gserviceaccount.com" \
    --role="roles/storage.objectAdmin"
```

## Next Steps

1. Start Cloud SQL Proxy
2. Run backend server
3. Test API endpoints using Swagger UI
4. Deploy Flutter app and connect to backend
5. Test complete workflow: Register → Create Patient → Upload Consultation

## Production Deployment (Future)

For production deployment, consider:
- Upgrade Cloud SQL to `db-n1-standard-1` or higher
- Enable Cloud SQL High Availability
- Use Cloud Run for backend deployment
- Set up Cloud CDN for static assets
- Enable Cloud Armor for DDoS protection
- Set up Cloud Monitoring and Logging
- Implement Cloud Functions for async tasks
