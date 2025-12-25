IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE TABLE [users] (
        [Id] bigint NOT NULL IDENTITY,
        [Phone] nvarchar(15) NOT NULL,
        [Email] nvarchar(255) NULL,
        [PasswordHash] nvarchar(255) NOT NULL,
        [Role] nvarchar(20) NOT NULL,
        [IsVerified] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_users] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE TABLE [delivery_agents] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] bigint NOT NULL,
        [FullName] nvarchar(100) NOT NULL,
        [VehicleType] nvarchar(20) NULL,
        [VehicleNumber] nvarchar(20) NULL,
        [CurrentLocation] geography NULL,
        [IsAvailable] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_delivery_agents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_delivery_agents_users_UserId] FOREIGN KEY ([UserId]) REFERENCES [users] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE TABLE [doctors] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] bigint NOT NULL,
        [FullName] nvarchar(100) NULL,
        [Specialization] nvarchar(100) NULL,
        [LicenseNumber] nvarchar(50) NOT NULL,
        [ClinicName] nvarchar(200) NULL,
        [ClinicAddress] nvarchar(500) NULL,
        [ClinicLocation] geography NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_doctors] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_doctors_users_UserId] FOREIGN KEY ([UserId]) REFERENCES [users] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE TABLE [labs] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] bigint NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Address] nvarchar(500) NULL,
        [Location] geography NULL,
        [ServicesOffered] nvarchar(max) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_labs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_labs_users_UserId] FOREIGN KEY ([UserId]) REFERENCES [users] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE TABLE [patients] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] bigint NULL,
        [Phone] nvarchar(15) NOT NULL,
        [FullName] nvarchar(100) NULL,
        [DateOfBirth] date NULL,
        [Gender] nvarchar(10) NULL,
        [BloodGroup] nvarchar(5) NULL,
        [EmergencyContact] nvarchar(15) NULL,
        [Location] geography NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_patients] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_patients_users_UserId] FOREIGN KEY ([UserId]) REFERENCES [users] ([Id]) ON DELETE SET NULL
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE TABLE [pharmacies] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] bigint NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Address] nvarchar(500) NULL,
        [Location] geography NULL,
        [ServiceRadiusKm] int NOT NULL,
        [DeliveryEnabled] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_pharmacies] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_pharmacies_users_UserId] FOREIGN KEY ([UserId]) REFERENCES [users] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE TABLE [consultations] (
        [Id] bigint NOT NULL IDENTITY,
        [DoctorId] bigint NOT NULL,
        [PatientId] bigint NOT NULL,
        [OriginalImageUrl] nvarchar(500) NOT NULL,
        [MongoDocumentId] nvarchar(50) NOT NULL,
        [SummaryTags] nvarchar(max) NOT NULL,
        [OcrConfidence] float NULL,
        [ConsultationDate] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_consultations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_consultations_doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [doctors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_consultations_patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [patients] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE TABLE [data_access_grants] (
        [Id] bigint NOT NULL IDENTITY,
        [PatientId] bigint NOT NULL,
        [RequesterId] bigint NOT NULL,
        [ResourceType] nvarchar(50) NOT NULL,
        [ResourceId] bigint NULL,
        [Status] nvarchar(20) NOT NULL,
        [ExpiresAt] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL,
        [RespondedAt] datetime2 NULL,
        CONSTRAINT [PK_data_access_grants] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_data_access_grants_patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [patients] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_data_access_grants_users_RequesterId] FOREIGN KEY ([RequesterId]) REFERENCES [users] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE TABLE [lab_results] (
        [Id] bigint NOT NULL IDENTITY,
        [PatientId] bigint NOT NULL,
        [LabId] bigint NULL,
        [ResultType] nvarchar(100) NOT NULL,
        [OriginalImageUrl] nvarchar(500) NOT NULL,
        [MongoDocumentId] nvarchar(50) NOT NULL,
        [OcrConfidence] float NULL,
        [TestDate] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_lab_results] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_lab_results_labs_LabId] FOREIGN KEY ([LabId]) REFERENCES [labs] ([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_lab_results_patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [patients] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE TABLE [prescriptions] (
        [Id] bigint NOT NULL IDENTITY,
        [ConsultationId] bigint NOT NULL,
        [PatientId] bigint NOT NULL,
        [DoctorId] bigint NOT NULL,
        [MongoDocumentId] nvarchar(50) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [SharedWithPharmacyId] bigint NULL,
        [SharedAt] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_prescriptions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_prescriptions_consultations_ConsultationId] FOREIGN KEY ([ConsultationId]) REFERENCES [consultations] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_prescriptions_pharmacies_SharedWithPharmacyId] FOREIGN KEY ([SharedWithPharmacyId]) REFERENCES [pharmacies] ([Id]) ON DELETE SET NULL
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE TABLE [deliveries] (
        [Id] bigint NOT NULL IDENTITY,
        [PrescriptionId] bigint NOT NULL,
        [PharmacyId] bigint NOT NULL,
        [AgentId] bigint NULL,
        [Status] nvarchar(20) NOT NULL,
        [DeliveryLocation] geography NULL,
        [DeliveryAddress] nvarchar(500) NULL,
        [DeliveryFee] decimal(10,2) NULL,
        [PaymentStatus] nvarchar(20) NOT NULL,
        [PickedUpAt] datetime2 NULL,
        [DeliveredAt] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_deliveries] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_deliveries_delivery_agents_AgentId] FOREIGN KEY ([AgentId]) REFERENCES [delivery_agents] ([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_deliveries_pharmacies_PharmacyId] FOREIGN KEY ([PharmacyId]) REFERENCES [pharmacies] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_deliveries_prescriptions_PrescriptionId] FOREIGN KEY ([PrescriptionId]) REFERENCES [prescriptions] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE INDEX [IX_consultations_DoctorId_CreatedAt] ON [consultations] ([DoctorId], [CreatedAt] DESC);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE INDEX [IX_consultations_PatientId_CreatedAt] ON [consultations] ([PatientId], [CreatedAt] DESC);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE INDEX [IX_data_access_grants_PatientId] ON [data_access_grants] ([PatientId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE INDEX [IX_data_access_grants_RequesterId] ON [data_access_grants] ([RequesterId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE INDEX [IX_deliveries_AgentId] ON [deliveries] ([AgentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE INDEX [IX_deliveries_PharmacyId] ON [deliveries] ([PharmacyId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE INDEX [IX_deliveries_PrescriptionId] ON [deliveries] ([PrescriptionId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE INDEX [IX_deliveries_Status] ON [deliveries] ([Status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE UNIQUE INDEX [IX_delivery_agents_UserId] ON [delivery_agents] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE UNIQUE INDEX [IX_doctors_LicenseNumber] ON [doctors] ([LicenseNumber]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE UNIQUE INDEX [IX_doctors_UserId] ON [doctors] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE INDEX [IX_lab_results_LabId] ON [lab_results] ([LabId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE INDEX [IX_lab_results_PatientId_CreatedAt] ON [lab_results] ([PatientId], [CreatedAt] DESC);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE UNIQUE INDEX [IX_labs_UserId] ON [labs] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE INDEX [IX_patients_Phone] ON [patients] ([Phone]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_patients_UserId] ON [patients] ([UserId]) WHERE [UserId] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE UNIQUE INDEX [IX_pharmacies_UserId] ON [pharmacies] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE INDEX [IX_prescriptions_ConsultationId] ON [prescriptions] ([ConsultationId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE INDEX [IX_prescriptions_SharedWithPharmacyId] ON [prescriptions] ([SharedWithPharmacyId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE INDEX [IX_prescriptions_Status] ON [prescriptions] ([Status]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_users_Email] ON [users] ([Email]) WHERE [Email] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    CREATE UNIQUE INDEX [IX_users_Phone] ON [users] ([Phone]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223051654_InitialSqlServerMigration'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20251223051654_InitialSqlServerMigration', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    CREATE TABLE [audit_logs] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] uniqueidentifier NULL,
        [Action] nvarchar(100) NULL,
        [EntityType] nvarchar(50) NULL,
        [EntityId] nvarchar(50) NULL,
        [Details] nvarchar(max) NULL,
        [IPAddress] nvarchar(45) NULL,
        [UserAgent] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_audit_logs] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    CREATE TABLE [otp_verifications] (
        [Id] uniqueidentifier NOT NULL,
        [Phone] nvarchar(15) NOT NULL,
        [OtpCode] nvarchar(6) NOT NULL,
        [Purpose] nvarchar(20) NOT NULL,
        [IsUsed] bit NOT NULL,
        [ExpiresAt] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_otp_verifications] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    CREATE TABLE [providers] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] bigint NOT NULL,
        [BusinessName] nvarchar(255) NOT NULL,
        [BusinessType] nvarchar(50) NOT NULL,
        [LicenseNumber] nvarchar(100) NULL,
        [GSTNumber] nvarchar(20) NULL,
        [Address] nvarchar(500) NULL,
        [City] nvarchar(100) NULL,
        [State] nvarchar(100) NULL,
        [Pincode] nvarchar(10) NULL,
        [Location] geography NULL,
        [VerificationStatus] nvarchar(20) NOT NULL,
        [VerifiedAt] datetime2 NULL,
        [VerifiedBy] uniqueidentifier NULL,
        [DocumentUrls] nvarchar(4000) NULL,
        [IsActive] bit NOT NULL,
        [ServiceRadiusKm] int NOT NULL,
        [DeliveryEnabled] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_providers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_providers_users_UserId] FOREIGN KEY ([UserId]) REFERENCES [users] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    CREATE TABLE [prescription_refs] (
        [Id] uniqueidentifier NOT NULL,
        [MongoDocumentId] nvarchar(50) NOT NULL,
        [PatientId] bigint NOT NULL,
        [ProviderId] uniqueidentifier NULL,
        [DoctorId] bigint NULL,
        [ScannedBy] nvarchar(20) NOT NULL,
        [SharedAt] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_prescription_refs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_prescription_refs_doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [doctors] ([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_prescription_refs_patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [patients] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_prescription_refs_providers_ProviderId] FOREIGN KEY ([ProviderId]) REFERENCES [providers] ([Id]) ON DELETE SET NULL
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    CREATE TABLE [provider_patient_links] (
        [Id] uniqueidentifier NOT NULL,
        [ProviderId] uniqueidentifier NOT NULL,
        [PatientId] bigint NOT NULL,
        [LinkedAt] datetime2 NOT NULL,
        [LinkedBy] nvarchar(20) NOT NULL,
        CONSTRAINT [PK_provider_patient_links] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_provider_patient_links_patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [patients] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_provider_patient_links_providers_ProviderId] FOREIGN KEY ([ProviderId]) REFERENCES [providers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    CREATE INDEX [IX_audit_logs_CreatedAt] ON [audit_logs] ([CreatedAt] DESC);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    CREATE INDEX [IX_audit_logs_EntityType_EntityId] ON [audit_logs] ([EntityType], [EntityId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    CREATE INDEX [IX_audit_logs_UserId] ON [audit_logs] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    CREATE INDEX [IX_otp_verifications_ExpiresAt] ON [otp_verifications] ([ExpiresAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    CREATE INDEX [IX_otp_verifications_Phone_Purpose_IsUsed] ON [otp_verifications] ([Phone], [Purpose], [IsUsed]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    CREATE INDEX [IX_prescription_refs_CreatedAt] ON [prescription_refs] ([CreatedAt] DESC);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    CREATE INDEX [IX_prescription_refs_DoctorId] ON [prescription_refs] ([DoctorId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    CREATE INDEX [IX_prescription_refs_MongoDocumentId] ON [prescription_refs] ([MongoDocumentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    CREATE INDEX [IX_prescription_refs_PatientId] ON [prescription_refs] ([PatientId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    CREATE INDEX [IX_prescription_refs_ProviderId] ON [prescription_refs] ([ProviderId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    CREATE INDEX [IX_provider_patient_links_PatientId] ON [provider_patient_links] ([PatientId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    CREATE UNIQUE INDEX [IX_provider_patient_links_ProviderId_PatientId] ON [provider_patient_links] ([ProviderId], [PatientId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    CREATE INDEX [IX_providers_BusinessType] ON [providers] ([BusinessType]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    CREATE INDEX [IX_providers_City_BusinessType] ON [providers] ([City], [BusinessType]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    CREATE UNIQUE INDEX [IX_providers_UserId] ON [providers] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    CREATE INDEX [IX_providers_VerificationStatus] ON [providers] ([VerificationStatus]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251223234021_AddProviderInfrastructure'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20251223234021_AddProviderInfrastructure', N'8.0.11');
END;
GO

COMMIT;
GO

