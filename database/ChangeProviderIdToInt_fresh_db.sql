-- ============================================================================
-- ChangeProviderIdToInt_fresh_db.sql  (2026-08-17, Phase 0.4)
--
-- Manual replacement for EF migration 20251225110840_ChangeProviderIdToInt on a
-- FRESH local SQL Server (Phase 0). EF cannot apply that migration: it uses
-- AlterColumn to turn uniqueidentifier keys into int IDENTITY, which SQL Server
-- rejects ("To change the IDENTITY property of a column, the column needs to be
-- dropped and recreated") — `dotnet ef database update` AND `migrations script`
-- both throw. This is how it was applied originally too (database/ChangeProviderIdToInt.sql),
-- but that script assumed the dependent indexes were already gone; on a fresh DB
-- (after migrations 1–3) they exist, so this version drops/recreates them.
--
-- Also transcribes the rest of the migration's Up(): CreateTable JsonDocs +
-- provider_prescriptions, and stamps __EFMigrationsHistory so
-- `dotnet ef database update` continues with migrations 5 and 6.
--
-- Precondition: migrations 1–3 applied (users, providers, provider_patient_links,
--               prescription_refs exist with uniqueidentifier ids).
-- Data: DESTRUCTIVE for provider tables (fine — fresh DB). Do NOT run on a DB with data.
-- Usage (from repo root, Git Bash):
--   MSYS_NO_PATHCONV=1 docker exec -i medconnect-sqlserver /opt/mssql-tools18/bin/sqlcmd \
--     -S localhost -U sa -P "$SQLSERVER_SA_PASSWORD" -C -b < database/ChangeProviderIdToInt_fresh_db.sql
-- Phase 1 note: irrelevant on Postgres (fresh Npgsql initial migration).
-- ============================================================================
USE medconnect;
GO

-- 1. Drop FKs onto providers
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_provider_patient_links_providers_ProviderId')
    ALTER TABLE provider_patient_links DROP CONSTRAINT FK_provider_patient_links_providers_ProviderId;
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_prescription_refs_providers_ProviderId')
    ALTER TABLE prescription_refs DROP CONSTRAINT FK_prescription_refs_providers_ProviderId;
GO

-- 2. Wipe provider data (types cannot be converted in place)
DELETE FROM provider_patient_links;
DELETE FROM prescription_refs WHERE ProviderId IS NOT NULL;
DELETE FROM providers;
GO

-- 3. Recreate providers with int IDENTITY (column set == migration 20251223234021)
DROP TABLE IF EXISTS providers;
GO
CREATE TABLE providers (
    Id int IDENTITY(1,1) PRIMARY KEY,
    UserId bigint NOT NULL,
    BusinessName nvarchar(255) NOT NULL,
    BusinessType nvarchar(50) NOT NULL,
    LicenseNumber nvarchar(100) NULL,
    GSTNumber nvarchar(20) NULL,
    Address nvarchar(500) NULL,
    City nvarchar(100) NULL,
    State nvarchar(100) NULL,
    Pincode nvarchar(10) NULL,
    Location geography NULL,
    VerificationStatus nvarchar(20) NOT NULL DEFAULT 'Pending',
    VerifiedAt datetime2 NULL,
    VerifiedBy int NULL,
    DocumentUrls nvarchar(4000) NULL,
    IsActive bit NOT NULL DEFAULT 1,
    ServiceRadiusKm int NOT NULL DEFAULT 5,
    DeliveryEnabled bit NOT NULL DEFAULT 0,
    CreatedAt datetime2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt datetime2 NULL,
    CONSTRAINT FK_providers_users_UserId FOREIGN KEY (UserId) REFERENCES users(Id) ON DELETE CASCADE
);
GO
CREATE UNIQUE NONCLUSTERED INDEX IX_providers_UserId ON providers(UserId);
CREATE NONCLUSTERED INDEX IX_providers_BusinessType ON providers(BusinessType);
CREATE NONCLUSTERED INDEX IX_providers_City_BusinessType ON providers(City, BusinessType);
CREATE NONCLUSTERED INDEX IX_providers_VerificationStatus ON providers(VerificationStatus);
GO

-- 4. provider_patient_links: Id + ProviderId -> int
IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_provider_patient_links_ProviderId_PatientId' AND object_id = OBJECT_ID('provider_patient_links'))
    DROP INDEX IX_provider_patient_links_ProviderId_PatientId ON provider_patient_links;
ALTER TABLE provider_patient_links DROP CONSTRAINT PK_provider_patient_links;
GO
ALTER TABLE provider_patient_links DROP COLUMN Id;
ALTER TABLE provider_patient_links DROP COLUMN ProviderId;
GO
ALTER TABLE provider_patient_links ADD Id int IDENTITY(1,1);
ALTER TABLE provider_patient_links ADD ProviderId int NOT NULL;
GO
ALTER TABLE provider_patient_links ADD CONSTRAINT PK_provider_patient_links PRIMARY KEY (Id);
ALTER TABLE provider_patient_links ADD CONSTRAINT FK_provider_patient_links_providers_ProviderId
    FOREIGN KEY (ProviderId) REFERENCES providers(Id) ON DELETE CASCADE;
CREATE UNIQUE NONCLUSTERED INDEX IX_provider_patient_links_ProviderId_PatientId ON provider_patient_links(ProviderId, PatientId);
GO

-- 5. prescription_refs: Id + ProviderId -> int
IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_prescription_refs_ProviderId' AND object_id = OBJECT_ID('prescription_refs'))
    DROP INDEX IX_prescription_refs_ProviderId ON prescription_refs;
ALTER TABLE prescription_refs DROP CONSTRAINT PK_prescription_refs;
GO
ALTER TABLE prescription_refs DROP COLUMN Id;
ALTER TABLE prescription_refs DROP COLUMN ProviderId;
GO
ALTER TABLE prescription_refs ADD Id int IDENTITY(1,1);
ALTER TABLE prescription_refs ADD ProviderId int NULL;
GO
ALTER TABLE prescription_refs ADD CONSTRAINT PK_prescription_refs PRIMARY KEY (Id);
ALTER TABLE prescription_refs ADD CONSTRAINT FK_prescription_refs_providers_ProviderId
    FOREIGN KEY (ProviderId) REFERENCES providers(Id) ON DELETE SET NULL;
CREATE NONCLUSTERED INDEX IX_prescription_refs_ProviderId ON prescription_refs(ProviderId);
GO

-- 6. Remaining CreateTable calls of the EF migration (1:1 from the .cs, lines 67-106)
IF OBJECT_ID(N'[JsonDocs]') IS NULL
CREATE TABLE [JsonDocs] (
    [Id] bigint NOT NULL IDENTITY,
    [Log] nvarchar(max) NULL,
    [JsonDocumentId] nvarchar(50) NULL,
    CONSTRAINT [PK_JsonDocs] PRIMARY KEY ([Id])
);
GO
IF OBJECT_ID(N'[provider_prescriptions]') IS NULL
CREATE TABLE [provider_prescriptions] (
    [Id] bigint NOT NULL IDENTITY,
    [ConsultationId] bigint NULL,
    [PatientId] bigint NULL,
    [DoctorId] bigint NULL,
    [DoctorName] nvarchar(100) NULL,
    [PatientName] nvarchar(100) NULL,
    [PatientPhoneNo] nvarchar(20) NULL,
    [ClinicId] int NULL,
    [ClinicName] nvarchar(200) NULL,
    [MedicineForWhom] nvarchar(6) NOT NULL,
    [MongoDocumentId] nvarchar(50) NOT NULL,
    [JsonDocsId] bigint NULL,
    [Status] nvarchar(30) NOT NULL,
    [SharedWithPharmacyId] bigint NULL,
    [SharedAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_provider_prescriptions] PRIMARY KEY ([Id])
);
GO

-- 7. Stamp the migration so `dotnet ef database update` proceeds with 5 and 6
IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20251225110840_ChangeProviderIdToInt')
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20251225110840_ChangeProviderIdToInt', N'8.0.11');
GO
PRINT 'ChangeProviderIdToInt applied manually and stamped.';
GO
