# SQL Server Migration Guide

## Overview
This guide documents the migration from PostgreSQL to Microsoft SQL Server for the MedConnect backend database.

## Migration Details

### GCP SQL Server Configuration
- **Connection Name**: `booming-being-472504-s5:us-central1:medconnect-sqlserver-db`
- **Location**: `us-central1-c`
- **Instance Name**: `medconnect-sqlserver-db`
- **Database Name**: `medconnect`
- **Username**: `sqlserver`
- **Password**: `DevServer@123`
- **Service Account**: `p550096046990-n2f9c9@gcp-sa-cloud-sql.iam.gserviceaccount.com`

### Branch Information
- **Migration Branch**: `feature/migrate-to-sqlserver`
- **Base Branch**: `main`

## Changes Made

### 1. NuGet Package Changes

#### Removed (PostgreSQL)
```xml
<PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="8.0.10" />
<PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL.NetTopologySuite" Version="8.0.10" />
```

#### Added (SQL Server)
```xml
<PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="8.0.11" />
<PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer.NetTopologySuite" Version="8.0.11" />
```

### 2. Connection String Updates

#### Development (appsettings.json)
```json
"ConnectionStrings": {
  "SqlServer": "Server=127.0.0.1,1434;Database=medconnect;User Id=sqlserver;Password=DevServer@123;TrustServerCertificate=true;Encrypt=true;"
}
```

#### Production (GCP Cloud SQL via Unix Socket)
The production connection is automatically configured to use Unix socket:
```
/cloudsql/booming-being-472504-s5:us-central1:medconnect-sqlserver-db
```

### 3. Database Context Changes

#### Program.cs
Changed from:
```csharp
options.UseNpgsql(connectionString, o => o.UseNetTopologySuite());
```

To:
```csharp
options.UseSqlServer(connectionString, o => o.UseNetTopologySuite());
```

#### MedConnectDbContext.cs
Key changes:
- Removed `modelBuilder.HasPostgresExtension("postgis")`
- Changed `UseIdentityAlwaysColumn()` to `ValueGeneratedOnAdd()`
- Updated geography column types from `"geography(Point, 4326)"` to `"geography"`
- Changed array types (e.g., `text[]`) to `nvarchar(max)` for JSON storage

### 4. Model Updates

All spatial fields updated from PostgreSQL format to SQL Server format:

**Before:**
```csharp
[Column(TypeName = "geography(Point, 4326)")]
public Point? Location { get; set; }
```

**After:**
```csharp
[Column(TypeName = "geography")]
public Point? Location { get; set; }
```

Affected Models:
- `Doctor.cs` - ClinicLocation
- `Patient.cs` - Location
- `Pharmacy.cs` - Location
- `Lab.cs` - Location
- `Delivery.cs` - DeliveryLocation
- `DeliveryAgent` - CurrentLocation

### 5. Array Type Handling

PostgreSQL native arrays replaced with JSON string storage in SQL Server:

**Affected Properties:**
- `Consultation.SummaryTags` - Changed from `text[]` to `nvarchar(max)`
- `Lab.ServicesOffered` - Changed from `text[]` to `nvarchar(max)`

**Note**: Application code should serialize/deserialize these as JSON when reading/writing.

### 6. Deployment Configuration

#### app.yaml Updates
```yaml
beta_settings:
  cloud_sql_instances: "booming-being-472504-s5:us-central1:medconnect-sqlserver-db"

env_variables:
  Database__Provider: "SqlServer"
  Database__InstanceConnectionName: "booming-being-472504-s5:us-central1:medconnect-sqlserver-db"
  Database__DatabaseName: "medconnect"
  Database__Username: "sqlserver"
  Database__Password: "DevServer@123"
```

## Local Development Setup

### Prerequisites
1. Cloud SQL Proxy for Windows
2. SQL Server client tools (optional, for management)

### Starting the SQL Server Proxy

```powershell
.\cloud-sql-proxy.exe --port 1434 booming-being-472504-s5:us-central1:medconnect-sqlserver-db
```

### Running Migrations

#### Create New Migration
```bash
cd MedConnect.API
dotnet ef migrations add MigrationName
```

#### Apply Migration to Local Database
```bash
dotnet ef database update
```

#### Apply Migration to Production (via proxy)
Ensure Cloud SQL Proxy is running, then:
```bash
dotnet ef database update
```

### Building and Running

```bash
cd MedConnect.API
dotnet restore
dotnet build
dotnet run
```

## Data Migration Steps

### Option 1: Fresh Database Setup
1. Create a new SQL Server database in GCP
2. Run EF Core migrations to create schema
3. Import data from PostgreSQL using custom scripts

### Option 2: Export/Import Data
1. Export data from PostgreSQL:
   ```sql
   COPY table_name TO '/path/to/export.csv' WITH CSV HEADER;
   ```

2. Transform data as needed (especially for spatial and array types)

3. Import to SQL Server:
   ```sql
   BULK INSERT table_name
   FROM '/path/to/import.csv'
   WITH (FORMAT='CSV', FIRSTROW=2);
   ```

### Spatial Data Migration

PostgreSQL PostGIS geometry needs to be converted to SQL Server geography:

```sql
-- PostgreSQL (Export as WKT)
SELECT id, ST_AsText(location) as location_wkt FROM table_name;

-- SQL Server (Import from WKT)
UPDATE table_name 
SET location = geography::STGeomFromText(location_wkt, 4326)
WHERE location_wkt IS NOT NULL;
```

### Array Data Migration

PostgreSQL arrays need to be converted to JSON:

```python
# Python conversion script
import json
import psycopg2
import pyodbc

# Read from PostgreSQL
pg_conn = psycopg2.connect(...)
cursor = pg_conn.cursor()
cursor.execute("SELECT id, summary_tags FROM consultations")

# Write to SQL Server
sql_conn = pyodbc.connect(...)
sql_cursor = sql_conn.cursor()

for row in cursor.fetchall():
    id, tags = row
    tags_json = json.dumps(tags) if tags else None
    sql_cursor.execute(
        "UPDATE consultations SET summary_tags = ? WHERE id = ?",
        (tags_json, id)
    )

sql_conn.commit()
```

## Testing Checklist

- [ ] Connection to SQL Server successful (local proxy)
- [ ] All EF Core migrations apply successfully
- [ ] Spatial queries work correctly
- [ ] Array data is properly serialized/deserialized
- [ ] All API endpoints function correctly
- [ ] Data integrity verified after migration
- [ ] Performance benchmarking completed
- [ ] GCP Cloud SQL connection works in production

## Key Differences: PostgreSQL vs SQL Server

### Identity Columns
- **PostgreSQL**: `UseIdentityAlwaysColumn()`
- **SQL Server**: `ValueGeneratedOnAdd()` (uses IDENTITY by default)

### Spatial Types
- **PostgreSQL**: Requires PostGIS extension, uses `geography(Point, 4326)`
- **SQL Server**: Native spatial support, uses `geography`

### Arrays
- **PostgreSQL**: Native array types (`text[]`, `int[]`)
- **SQL Server**: No native arrays, use JSON in `nvarchar(max)` or separate tables

### String Types
- **PostgreSQL**: `text`, `varchar`
- **SQL Server**: `nvarchar`, `varchar` (nvarchar recommended for Unicode)

### Case Sensitivity
- **PostgreSQL**: Case-sensitive by default
- **SQL Server**: Case-insensitive by default (collation-dependent)

## Rollback Plan

If issues arise, rollback to PostgreSQL:

```bash
# Switch back to main branch
git checkout main

# Restore previous packages
dotnet restore

# Reconnect to PostgreSQL
# Update appsettings.json connection string
# Start PostgreSQL proxy instead
```

## Production Deployment

### Pre-Deployment
1. Create database backup (if migrating existing data)
2. Run data migration scripts
3. Verify data integrity
4. Test all critical workflows

### Deployment Steps
1. Merge `feature/migrate-to-sqlserver` to `main`
2. Deploy to GCP App Engine:
   ```bash
   gcloud app deploy
   ```
3. Monitor logs for any connection issues
4. Run smoke tests on production

### Post-Deployment
1. Monitor application performance
2. Check for any SQL Server-specific errors
3. Verify all features work correctly
4. Update documentation

## Troubleshooting

### Connection Issues
- Verify Cloud SQL instance is running
- Check firewall rules and IAM permissions
- Ensure service account has Cloud SQL Client role
- Verify connection string format

### Migration Errors
- Check SQL Server collation settings
- Verify all spatial data is in EPSG:4326
- Ensure no PostgreSQL-specific syntax in custom SQL

### Performance Issues
- Create appropriate indexes
- Monitor query execution plans
- Consider SQL Server-specific optimizations
- Check connection pool settings

## Additional Resources

- [Entity Framework Core SQL Server Provider](https://learn.microsoft.com/en-us/ef/core/providers/sql-server/)
- [GCP Cloud SQL for SQL Server](https://cloud.google.com/sql/docs/sqlserver)
- [SQL Server Spatial Data](https://learn.microsoft.com/en-us/sql/relational-databases/spatial/spatial-data-sql-server)
- [Cloud SQL Proxy](https://cloud.google.com/sql/docs/sqlserver/sql-proxy)

## Support

For issues or questions:
1. Check the troubleshooting section above
2. Review EF Core migration logs
3. Consult SQL Server documentation
4. Contact the development team

---

**Migration Date**: December 23, 2025
**Branch**: feature/migrate-to-sqlserver
**Status**: Ready for testing
