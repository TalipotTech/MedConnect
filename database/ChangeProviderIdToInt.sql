-- Migration: Change Provider Id from uniqueidentifier to int with IDENTITY
-- WARNING: This will delete all existing provider data!
-- Created: 2025-12-25

USE medconnect;
GO

-- Step 1: Drop foreign key constraints
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_provider_patient_links_providers_ProviderId')
    ALTER TABLE provider_patient_links DROP CONSTRAINT FK_provider_patient_links_providers_ProviderId;
GO

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_prescription_refs_providers_ProviderId')
    ALTER TABLE prescription_refs DROP CONSTRAINT FK_prescription_refs_providers_ProviderId;
GO

-- Step 2: Delete existing data (since we can't convert GUIDs to ints with existing data)
PRINT 'Deleting existing provider data...';
DELETE FROM provider_patient_links;
DELETE FROM prescription_refs WHERE ProviderId IS NOT NULL;
DELETE FROM providers;
GO

-- Step 3: Drop and recreate providers table with int Id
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

-- Step 4: Alter provider_patient_links table
-- Drop primary key first
ALTER TABLE provider_patient_links DROP CONSTRAINT PK_provider_patient_links;
GO

-- Drop columns
ALTER TABLE provider_patient_links DROP COLUMN Id;
ALTER TABLE provider_patient_links DROP COLUMN ProviderId;
GO

-- Add new columns with int type
ALTER TABLE provider_patient_links ADD Id int IDENTITY(1,1);
ALTER TABLE provider_patient_links ADD ProviderId int NOT NULL;
GO

-- Add primary key back
ALTER TABLE provider_patient_links ADD CONSTRAINT PK_provider_patient_links PRIMARY KEY (Id);
GO

-- Add foreign key
ALTER TABLE provider_patient_links ADD CONSTRAINT FK_provider_patient_links_providers_ProviderId 
    FOREIGN KEY (ProviderId) REFERENCES providers(Id) ON DELETE CASCADE;
GO

-- Step 5: Alter prescription_refs table
-- Drop primary key first  
ALTER TABLE prescription_refs DROP CONSTRAINT PK_prescription_refs;
GO

-- Drop columns
ALTER TABLE prescription_refs DROP COLUMN Id;
ALTER TABLE prescription_refs DROP COLUMN ProviderId;
GO

-- Add new columns with int type
ALTER TABLE prescription_refs ADD Id int IDENTITY(1,1);
ALTER TABLE prescription_refs ADD ProviderId int NULL;
GO

-- Add primary key back
ALTER TABLE prescription_refs ADD CONSTRAINT PK_prescription_refs PRIMARY KEY (Id);
GO

-- Add foreign key
ALTER TABLE prescription_refs ADD CONSTRAINT FK_prescription_refs_providers_ProviderId 
    FOREIGN KEY (ProviderId) REFERENCES providers(Id) ON DELETE SET NULL;
GO

-- Step 6: Create indexes if they don't exist
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_providers_UserId' AND object_id = OBJECT_ID('providers'))
    CREATE NONCLUSTERED INDEX IX_providers_UserId ON providers(UserId);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_providers_BusinessType' AND object_id = OBJECT_ID('providers'))
    CREATE NONCLUSTERED INDEX IX_providers_BusinessType ON providers(BusinessType);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_providers_VerificationStatus' AND object_id = OBJECT_ID('providers'))
    CREATE NONCLUSTERED INDEX IX_providers_VerificationStatus ON providers(VerificationStatus);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_provider_patient_links_ProviderId' AND object_id = OBJECT_ID('provider_patient_links'))
    CREATE NONCLUSTERED INDEX IX_provider_patient_links_ProviderId ON provider_patient_links(ProviderId);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_prescription_refs_ProviderId' AND object_id = OBJECT_ID('prescription_refs'))
    CREATE NONCLUSTERED INDEX IX_prescription_refs_ProviderId ON prescription_refs(ProviderId);
GO

PRINT 'Migration completed successfully!';
PRINT 'Provider tables now use int IDENTITY for Id fields.';
GO
