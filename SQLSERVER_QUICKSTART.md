# SQL Server Migration - Quick Start Guide

## Branch Information
You are now on branch: `feature/migrate-to-sqlserver`

## What Changed?
The MedConnect backend has been migrated from **PostgreSQL** to **Microsoft SQL Server**.

## Quick Start

### 1. Install Cloud SQL Proxy (First Time Only)

Download the Cloud SQL Proxy for Windows:

```powershell
curl -o cloud-sql-proxy.exe https://storage.googleapis.com/cloud-sql-connectors/cloud-sql-proxy/v2.8.0/cloud-sql-proxy.x64.exe
```

### 2. Start SQL Server Proxy

Open a terminal and run:

```powershell
.\Start-SqlServerProxy.ps1
```

Or manually:

```powershell
.\cloud-sql-proxy.exe --port 1433 booming-being-472504-s5:us-central1:medconnect-sqlserver-db
```

**Keep this terminal running!**

### 3. Test Connection (Optional but Recommended)

In a new terminal:

```powershell
.\Test-SqlServerConnection.ps1
```

This will verify:
- Connection to SQL Server
- Database exists
- List existing tables

### 4. Run Database Migrations

In a new terminal:

```powershell
cd MedConnect.API
dotnet ef database update
```

This creates all tables and schema in the SQL Server database.

### 5. Start the API

```powershell
cd MedConnect.API
dotnet run
```

The API will now connect to SQL Server instead of PostgreSQL.

### 6. Start the Flutter App (if needed)

```powershell
cd medconnect_app
flutter run
```

## Connection Details

### Local Development
- **Server**: 127.0.0.1,1433 (via Cloud SQL Proxy)
- **Database**: medconnect
- **Username**: sqlserver
- **Password**: DevServer@123

### GCP Production
- **Instance**: medconnect-sqlserver-db
- **Location**: us-central1-c
- **Connection Name**: booming-being-472504-s5:us-central1:medconnect-sqlserver-db

## Key Differences from PostgreSQL

### Spatial Data
- **Before**: PostGIS with `geography(Point, 4326)`
- **After**: SQL Server native geography type
- **Impact**: Spatial queries work the same way via NetTopologySuite

### Array Fields
- **Before**: PostgreSQL native arrays (`text[]`)
- **After**: JSON strings in `nvarchar(max)`
- **Affected**: `Consultation.SummaryTags`, `Lab.ServicesOffered`
- **Action Required**: Application code handles serialization automatically

### Identity Columns
- **Before**: PostgreSQL `SERIAL` / `IDENTITY ALWAYS`
- **After**: SQL Server `IDENTITY`
- **Impact**: Automatic, no code changes needed

## Testing Checklist

Before merging to main, verify:

- [ ] Cloud SQL Proxy connects successfully
- [ ] Database migrations apply without errors
- [ ] API starts and connects to SQL Server
- [ ] User registration works
- [ ] User login works
- [ ] Doctor/Patient creation works
- [ ] Consultation creation works
- [ ] Prescription creation works
- [ ] Lab results upload works
- [ ] Spatial queries (nearby doctors/pharmacies) work
- [ ] Array fields (tags, services) serialize correctly

## Troubleshooting

### "Cannot connect to SQL Server"
1. Ensure Cloud SQL Proxy is running
2. Check that the SQL Server instance is active in GCP
3. Verify your GCP credentials: `gcloud auth application-default login`

### "Database does not exist"
Create the database in GCP Cloud SQL, then run migrations:
```powershell
dotnet ef database update
```

### "Migration failed"
1. Check if migrations folder exists: `MedConnect.API/Migrations`
2. Remove migrations if needed: `dotnet ef migrations remove`
3. Add new migration: `dotnet ef migrations add InitialSqlServerMigration`
4. Apply: `dotnet ef database update`

### Spatial Data Issues
Ensure all Point objects use SRID 4326:
```csharp
new Point(longitude, latitude) { SRID = 4326 }
```

## Deployment to GCP

### Update app.yaml
Already updated with SQL Server configuration.

### Deploy
```bash
gcloud app deploy
```

### Verify Production
```bash
gcloud app logs tail -s suhamai-api
```

## Rolling Back

If you need to revert to PostgreSQL:

```powershell
# Switch back to main branch
git checkout main

# Restore packages
cd MedConnect.API
dotnet restore

# Start PostgreSQL proxy instead
.\cloud-sql-proxy.exe --port 5433 booming-being-472504-s5:asia-south1:medconnect-postgres
```

## Documentation

For detailed information, see:
- [SQLSERVER_MIGRATION_GUIDE.md](./SQLSERVER_MIGRATION_GUIDE.md) - Comprehensive migration documentation
- [MedConnect_Technical_Reference.md](./MedConnect_Technical_Reference.md) - Technical architecture

## Support

If you encounter issues:
1. Check logs: `dotnet run` output
2. Review migration guide
3. Test connection with `Test-SqlServerConnection.ps1`
4. Verify GCP SQL Server instance status

---

**Branch**: feature/migrate-to-sqlserver  
**Migration Date**: December 23, 2025  
**Status**: ✅ Ready for testing
