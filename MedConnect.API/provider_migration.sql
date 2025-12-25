BEGIN TRANSACTION;
GO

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
GO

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
GO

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
GO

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
GO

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
GO

CREATE INDEX [IX_audit_logs_CreatedAt] ON [audit_logs] ([CreatedAt] DESC);
GO

CREATE INDEX [IX_audit_logs_EntityType_EntityId] ON [audit_logs] ([EntityType], [EntityId]);
GO

CREATE INDEX [IX_audit_logs_UserId] ON [audit_logs] ([UserId]);
GO

CREATE INDEX [IX_otp_verifications_ExpiresAt] ON [otp_verifications] ([ExpiresAt]);
GO

CREATE INDEX [IX_otp_verifications_Phone_Purpose_IsUsed] ON [otp_verifications] ([Phone], [Purpose], [IsUsed]);
GO

CREATE INDEX [IX_prescription_refs_CreatedAt] ON [prescription_refs] ([CreatedAt] DESC);
GO

CREATE INDEX [IX_prescription_refs_DoctorId] ON [prescription_refs] ([DoctorId]);
GO

CREATE INDEX [IX_prescription_refs_MongoDocumentId] ON [prescription_refs] ([MongoDocumentId]);
GO

CREATE INDEX [IX_prescription_refs_PatientId] ON [prescription_refs] ([PatientId]);
GO

CREATE INDEX [IX_prescription_refs_ProviderId] ON [prescription_refs] ([ProviderId]);
GO

CREATE INDEX [IX_provider_patient_links_PatientId] ON [provider_patient_links] ([PatientId]);
GO

CREATE UNIQUE INDEX [IX_provider_patient_links_ProviderId_PatientId] ON [provider_patient_links] ([ProviderId], [PatientId]);
GO

CREATE INDEX [IX_providers_BusinessType] ON [providers] ([BusinessType]);
GO

CREATE INDEX [IX_providers_City_BusinessType] ON [providers] ([City], [BusinessType]);
GO

CREATE UNIQUE INDEX [IX_providers_UserId] ON [providers] ([UserId]);
GO

CREATE INDEX [IX_providers_VerificationStatus] ON [providers] ([VerificationStatus]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20251223234021_AddProviderInfrastructure', N'8.0.11');
GO

COMMIT;
GO

