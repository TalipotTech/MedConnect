# Database Migration Instructions

## Issue Summary
The prescription scanning workflow failed because:
1. ❌ `ConsultationId` column in `prescriptions` table does not allow NULLs
2. ❌ `DoctorId` column in `prescriptions` table does not allow NULLs  
3. ❌ Reading `Location` field (CLR User defined geography type) causes SQL Server errors

## Solutions Applied

### 1. Code Changes
✅ **Prescription.cs Model** - Made ConsultationId and DoctorId nullable
✅ **PrescriptionScanService.cs** - Updated SQL query to avoid loading Location field
✅ **Build Status** - All compilation successful (0 errors, 18 pre-existing warnings)

### 2. Database Migration Required

You need to execute the SQL migration script to update your database schema.

## Step-by-Step Migration Process

### Option A: Using SQL Server Management Studio (SSMS) or Azure Data Studio

1. **Open the SQL script:**
   - File location: `database/migrate_prescription_nullable.sql`

2. **Connect to your SQL Server:**
   - Server: Your SQL Server instance
   - Database: `medconnect`
   - Authentication: Your credentials

3. **Execute the script:**
   - Open the file in SSMS/Azure Data Studio
   - Press F5 or click "Execute"
   - Verify success messages appear

4. **Expected Output:**
   ```
   Starting migration: MakePrescriptionFieldsNullable
   Dropping FK constraint: FK_prescriptions_consultations_ConsultationId
   ✅ FK constraint dropped
   Making ConsultationId nullable...
   ✅ ConsultationId is now nullable
   Making DoctorId nullable...
   ✅ DoctorId is now nullable
   Recreating FK constraint with nullable support...
   ✅ FK constraint recreated
   
   Verification:
   (Shows ConsultationId and DoctorId with IS_NULLABLE = YES)
   
   🎉 Migration completed successfully!
   ```

### Option B: Using PowerShell with SqlCmd

```powershell
# Navigate to project directory
cd "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect"

# Execute SQL script (replace with your connection details)
sqlcmd -S your-server-name -d medconnect -U your-username -P your-password -i "database\migrate_prescription_nullable.sql"
```

### Option C: Using Azure SQL

If your database is on Azure SQL:

```powershell
# Using Azure CLI
az sql db execute `
  --server your-server `
  --database medconnect `
  --resource-group your-rg `
  --file "database\migrate_prescription_nullable.sql"
```

## Verification

After running the migration, verify the changes:

```sql
-- Check column nullability
SELECT 
    COLUMN_NAME,
    IS_NULLABLE,
    DATA_TYPE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'prescriptions'
    AND COLUMN_NAME IN ('ConsultationId', 'DoctorId', 'PatientId')
ORDER BY ORDINAL_POSITION;

-- Expected result:
-- ConsultationId | YES | bigint
-- DoctorId       | YES | bigint  
-- PatientId      | NO  | bigint
```

## Testing After Migration

Once the migration is complete:

### 1. Start the API
```powershell
cd "E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\MedConnect.API"
dotnet run
```

### 2. Test Provider Scan
```powershell
# Test with new patient
curl.exe -X POST "https://localhost:7001/api/v1/prescription-scans/provider-scan" `
  -F "providerId=provider-mvp" `
  -F "patientPhone=9999999999" `
  -F "patientName=Test Patient" `
  -F "image=@path/to/prescription.jpg" `
  -k
```

### 3. Expected Success Response
```json
{
  "success": true,
  "message": "Prescription scanned successfully",
  "data": {
    "id": "mongo-object-id",
    "prescriptionId": 123,
    "imageUrl": "https://storage.googleapis.com/...",
    "ocrData": {
      "doctorName": "Dr. Smith",
      "patientName": "Test Patient",
      "patientAge": 35
    },
    "medicines": [
      {
        "name": "Medicine Name",
        "dosage": "500mg",
        "frequency": "Twice daily",
        "duration": "10 days"
      }
    ],
    "status": "pending",
    "createdAt": "2025-12-25T..."
  }
}
```

## Troubleshooting

### Error: "Cannot insert NULL into ConsultationId"
**Solution:** The SQL migration hasn't been applied yet. Execute the migration script.

### Error: "Reading CLR User defined data type is not supported"
**Solution:** This is already fixed in the code by using `.Select()` to avoid loading the Location field.

### Error: "There is already an object named 'users' in the database"
**Solution:** Ignore this error when running EF migrations. Use the manual SQL script instead.

### Migration Script Fails
**Solution:** 
1. Check if you have the correct database selected: `USE [medconnect];`
2. Verify you have permissions to ALTER tables
3. Check if there are existing records with NULL ConsultationId (there shouldn't be)

## What Was Changed

### Database Schema Changes
```sql
-- BEFORE
ConsultationId bigint NOT NULL
DoctorId bigint NOT NULL

-- AFTER  
ConsultationId bigint NULL
DoctorId bigint NULL
```

### Code Changes
1. **Prescription.cs:**
   - `ConsultationId`: Changed from `long` to `long?`
   - `DoctorId`: Changed from `long` to `long?`
   - `Consultation`: Changed from `Consultation` to `Consultation?`

2. **PrescriptionScanService.cs:**
   - Added patient check/create logic
   - Changed SQL query to use `.Select()` projection
   - Only loads `Id`, `FullName`, `Phone` from patients table

3. **PrescriptionService.cs & PrescriptionsController.cs:**
   - Updated to handle nullable fields with `?? 0` operator

## Next Steps After Migration

1. ✅ Execute the migration script
2. ✅ Verify columns are nullable
3. ✅ Test provider prescription scanning
4. ✅ Test with both new and existing patients
5. ✅ Verify patient names appear correctly in provider prescription list

## Additional Notes

- The migration is **safe to run** - it only modifies column constraints
- No data will be lost during migration
- Existing prescriptions with valid ConsultationId will continue to work
- New provider-scanned prescriptions can now have NULL ConsultationId

## Support

If you encounter any issues:
1. Check the SQL Server error log
2. Verify database permissions
3. Ensure no other processes are locking the prescriptions table
4. Review the PROVIDER_PRESCRIPTION_WORKFLOW.md for detailed workflow information
