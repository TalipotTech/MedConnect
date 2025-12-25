-- ============================================================================
-- Migration: Make ConsultationId and DoctorId nullable in Prescriptions table
-- Purpose: Allow prescriptions to be created without consultation (provider scans)
-- Date: 2025-12-25
-- ============================================================================

USE [medconnect];
GO

PRINT 'Starting migration: MakePrescriptionFieldsNullable';
GO

-- Step 1: Drop foreign key constraint on ConsultationId
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_prescriptions_consultations_ConsultationId')
BEGIN
    PRINT 'Dropping FK constraint: FK_prescriptions_consultations_ConsultationId';
    ALTER TABLE [dbo].[prescriptions] DROP CONSTRAINT [FK_prescriptions_consultations_ConsultationId];
    PRINT '✅ FK constraint dropped';
END
GO

-- Step 2: Make ConsultationId nullable
PRINT 'Making ConsultationId nullable...';
ALTER TABLE [dbo].[prescriptions] 
ALTER COLUMN [ConsultationId] bigint NULL;
PRINT '✅ ConsultationId is now nullable';
GO

-- Step 3: Make DoctorId nullable
PRINT 'Making DoctorId nullable...';
ALTER TABLE [dbo].[prescriptions] 
ALTER COLUMN [DoctorId] bigint NULL;
PRINT '✅ DoctorId is now nullable';
GO

-- Step 4: Recreate foreign key constraint on ConsultationId (with nullable support)
PRINT 'Recreating FK constraint with nullable support...';
ALTER TABLE [dbo].[prescriptions] 
ADD CONSTRAINT [FK_prescriptions_consultations_ConsultationId] 
FOREIGN KEY ([ConsultationId]) REFERENCES [dbo].[consultations] ([Id])
ON DELETE NO ACTION;
PRINT '✅ FK constraint recreated';
GO

-- Step 5: Verify the changes
PRINT '';
PRINT 'Verification:';
SELECT 
    c.COLUMN_NAME,
    c.DATA_TYPE,
    c.IS_NULLABLE,
    CASE WHEN fk.CONSTRAINT_NAME IS NOT NULL THEN 'Yes' ELSE 'No' END AS Has_FK
FROM INFORMATION_SCHEMA.COLUMNS c
LEFT JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE fk
    ON c.TABLE_NAME = fk.TABLE_NAME 
    AND c.COLUMN_NAME = fk.COLUMN_NAME
    AND fk.CONSTRAINT_NAME LIKE 'FK_%'
WHERE c.TABLE_NAME = 'prescriptions'
    AND c.COLUMN_NAME IN ('ConsultationId', 'DoctorId', 'PatientId')
ORDER BY c.ORDINAL_POSITION;
GO

PRINT '';
PRINT '🎉 Migration completed successfully!';
PRINT 'ConsultationId and DoctorId are now nullable in Prescriptions table.';
PRINT 'You can now create prescriptions without consultations (for provider scans).';
GO
