# MedConnect GCP Setup Script (PowerShell)
# Run this script to automate GCP setup

Write-Host "=== MedConnect GCP Setup ===" -ForegroundColor Cyan

# GCP Project Configuration
$PROJECT_ID = "booming-being-472504-s5"
$REGION = "asia-south1"
$INSTANCE_NAME = "medconnect-postgres"
$DB_PASSWORD = "MedConnect@Dev123"
$DB_USER_PASSWORD = "DevUser@123"

Write-Host "`n1. Authenticating with GCP..." -ForegroundColor Yellow
gcloud auth login learning@ensate.in

Write-Host "`n2. Setting project..." -ForegroundColor Yellow
gcloud config set project $PROJECT_ID

Write-Host "`n3. Enabling required APIs..." -ForegroundColor Yellow
$apis = @(
    "sqladmin.googleapis.com",
    "storage.googleapis.com",
    "aiplatform.googleapis.com",
    "secretmanager.googleapis.com"
)

foreach ($api in $apis) {
    Write-Host "  Enabling $api..." -ForegroundColor Gray
    gcloud services enable $api
}

Write-Host "`n4. Creating Cloud SQL PostgreSQL instance..." -ForegroundColor Yellow
Write-Host "  (This will take 5-10 minutes...)" -ForegroundColor Gray
gcloud sql instances create $INSTANCE_NAME `
    --database-version=POSTGRES_15 `
    --tier=db-f1-micro `
    --region=$REGION `
    --root-password=$DB_PASSWORD `
    --storage-type=SSD `
    --storage-size=10GB `
    --storage-auto-increase `
    --backup-start-time=03:00

Write-Host "`n5. Creating database..." -ForegroundColor Yellow
gcloud sql databases create medconnect --instance=$INSTANCE_NAME

Write-Host "`n6. Creating database user..." -ForegroundColor Yellow
gcloud sql users create medconnect_user `
    --instance=$INSTANCE_NAME `
    --password=$DB_USER_PASSWORD

Write-Host "`n7. Creating Cloud Storage bucket..." -ForegroundColor Yellow
$BUCKET_NAME = "medconnect-images-dev"
gcloud storage buckets create gs://$BUCKET_NAME `
    --location=$REGION `
    --uniform-bucket-level-access

Write-Host "`n8. Creating service account..." -ForegroundColor Yellow
$SERVICE_ACCOUNT = "medconnect-backend"
gcloud iam service-accounts create $SERVICE_ACCOUNT `
    --display-name="MedConnect Backend Service Account"

Write-Host "`n9. Granting permissions..." -ForegroundColor Yellow
$SA_EMAIL = "$SERVICE_ACCOUNT@$PROJECT_ID.iam.gserviceaccount.com"

# Cloud SQL Client
gcloud projects add-iam-policy-binding $PROJECT_ID `
    --member="serviceAccount:$SA_EMAIL" `
    --role="roles/cloudsql.client"

# Storage Admin
gcloud projects add-iam-policy-binding $PROJECT_ID `
    --member="serviceAccount:$SA_EMAIL" `
    --role="roles/storage.objectAdmin"

# Vertex AI User
gcloud projects add-iam-policy-binding $PROJECT_ID `
    --member="serviceAccount:$SA_EMAIL" `
    --role="roles/aiplatform.user"

Write-Host "`n10. Creating service account key..." -ForegroundColor Yellow
gcloud iam service-accounts keys create medconnect-sa-key.json `
    --iam-account=$SA_EMAIL

Write-Host "`n11. Downloading Cloud SQL Proxy..." -ForegroundColor Yellow
$PROXY_URL = "https://storage.googleapis.com/cloud-sql-connectors/cloud-sql-proxy/v2.8.0/cloud-sql-proxy.windows.amd64.exe"
Invoke-WebRequest -Uri $PROXY_URL -OutFile "cloud-sql-proxy.exe"

Write-Host "`n12. Getting connection details..." -ForegroundColor Yellow
$CONNECTION_NAME = gcloud sql instances describe $INSTANCE_NAME --format="value(connectionName)"

Write-Host "`n=== Setup Complete! ===" -ForegroundColor Green
Write-Host "`nConnection Details:" -ForegroundColor Cyan
Write-Host "  PostgreSQL Instance: $INSTANCE_NAME" -ForegroundColor White
Write-Host "  Connection Name: $CONNECTION_NAME" -ForegroundColor White
Write-Host "  Database: medconnect" -ForegroundColor White
Write-Host "  User: medconnect_user" -ForegroundColor White
Write-Host "  Password: $DB_USER_PASSWORD" -ForegroundColor White
Write-Host "  Storage Bucket: gs://$BUCKET_NAME" -ForegroundColor White
Write-Host "  Service Account Key: medconnect-sa-key.json" -ForegroundColor White

Write-Host "`nNext Steps:" -ForegroundColor Cyan
Write-Host "  1. Start Cloud SQL Proxy:" -ForegroundColor Yellow
Write-Host "     .\cloud-sql-proxy.exe --port 5432 $CONNECTION_NAME" -ForegroundColor White
Write-Host "`n  2. Run database schema (in another terminal):" -ForegroundColor Yellow
Write-Host "     psql `"host=127.0.0.1 port=5432 dbname=medconnect user=medconnect_user password=$DB_USER_PASSWORD`" -f database/01_schema.sql" -ForegroundColor White
Write-Host "`n  3. Set up MongoDB Atlas:" -ForegroundColor Yellow
Write-Host "     - Go to https://www.mongodb.com/cloud/atlas/register" -ForegroundColor White
Write-Host "     - Create free M0 cluster in Mumbai region" -ForegroundColor White
Write-Host "     - Get connection string and update backend/.env" -ForegroundColor White
Write-Host "`n  4. Move service account key to backend directory:" -ForegroundColor Yellow
Write-Host "     Move-Item medconnect-sa-key.json backend/" -ForegroundColor White
Write-Host "`n  5. Update backend/.env with all credentials" -ForegroundColor Yellow
Write-Host "`n  6. Start backend server:" -ForegroundColor Yellow
Write-Host "     cd backend" -ForegroundColor White
Write-Host "     python main.py" -ForegroundColor White

Write-Host "`nPress any key to exit..." -ForegroundColor Gray
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
