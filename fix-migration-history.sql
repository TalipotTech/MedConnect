-- Fix migration history by manually inserting records for already-applied migrations
-- This tells Entity Framework that these migrations have already been applied

-- Check if __EFMigrationsHistory table exists
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = '__EFMigrationsHistory')
BEGIN
    CREATE TABLE [dbo].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

-- Check what migrations are already recorded
SELECT * FROM __EFMigrationsHistory ORDER BY MigrationId;
GO

-- Insert records for migrations that are already applied (tables exist)
-- Only insert if not already present

-- InitialSqlServerMigration (tables: users, doctors, patients, consultations, prescriptions, pharmacies, labs, deliveries, region_extractions, ocr_refinements)
IF NOT EXISTS (SELECT * FROM __EFMigrationsHistory WHERE MigrationId = '20251223051654_InitialSqlServerMigration')
BEGIN
    INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion)
    VALUES ('20251223051654_InitialSqlServerMigration', '8.0.0');
    PRINT 'Inserted: 20251223051654_InitialSqlServerMigration';
END
ELSE
BEGIN
    PRINT 'Already exists: 20251223051654_InitialSqlServerMigration';
END;
GO

-- AddProviderInfrastructure (tables: JsonDocs, provider_prescriptions)
IF NOT EXISTS (SELECT * FROM __EFMigrationsHistory WHERE MigrationId = '20251223234021_AddProviderInfrastructure')
BEGIN
    INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion)
    VALUES ('20251223234021_AddProviderInfrastructure', '8.0.0');
    PRINT 'Inserted: 20251223234021_AddProviderInfrastructure';
END
ELSE
BEGIN
    PRINT 'Already exists: 20251223234021_AddProviderInfrastructure';
END;
GO

-- MakePrescriptionFieldsNullable
IF NOT EXISTS (SELECT * FROM __EFMigrationsHistory WHERE MigrationId = '20251225061603_MakePrescriptionFieldsNullable')
BEGIN
    INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion)
    VALUES ('20251225061603_MakePrescriptionFieldsNullable', '8.0.0');
    PRINT 'Inserted: 20251225061603_MakePrescriptionFieldsNullable';
END
ELSE
BEGIN
    PRINT 'Already exists: 20251225061603_MakePrescriptionFieldsNullable';
END;
GO

-- ChangeProviderIdToInt
IF NOT EXISTS (SELECT * FROM __EFMigrationsHistory WHERE MigrationId = '20251225110840_ChangeProviderIdToInt')
BEGIN
    INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion)
    VALUES ('20251225110840_ChangeProviderIdToInt', '8.0.0');
    PRINT 'Inserted: 20251225110840_ChangeProviderIdToInt';
END
ELSE
BEGIN
    PRINT 'Already exists: 20251225110840_ChangeProviderIdToInt';
END;
GO

-- Check final migration history
SELECT * FROM __EFMigrationsHistory ORDER BY MigrationId;
GO

PRINT 'Migration history fixed! Now you can run: dotnet ef database update';
GO
