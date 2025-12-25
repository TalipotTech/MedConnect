CREATE OR ALTER PROCEDURE dbo.UpsertProviderPrescriptions
    @Id BIGINT =NULL,
    @ConsultationId BIGINT = NULL,
    @PatientId BIGINT = NULL,
    @DoctorId BIGINT = NULL,
    @DoctorName NVARCHAR(MAX) = NULL,
    @PatientName NVARCHAR(MAX) = NULL,
    @PatientPhoneNo VARCHAR(MAX) = NULL,
    @ClinicId INT = NULL,
    @ClinicName NVARCHAR(MAX) = NULL,
    @MedicineForWhom VARCHAR(MAX) = 'self',
    @MongoDocumentId NVARCHAR(MAX),
    @JsonDocsId BIGINT = NULL,
    @Status NVARCHAR(MAX),
    @SharedWithPharmacyId BIGINT = NULL,
    @SharedAt DATETIME2 = NULL,
    @CreatedAt DATETIME2 =GETDATE
    ,@ProviderId int=0
AS
BEGIN
    SET NOCOUNT ON;

    -- Declare a table variable to store the output
    DECLARE @OutputTable TABLE (Id BIGINT);

    MERGE INTO dbo.provider_prescriptions AS Target
    USING (SELECT 
               @Id AS Id,
               @ConsultationId AS ConsultationId,
               @PatientId AS PatientId,
               @DoctorId AS DoctorId,
               @DoctorName AS DoctorName,
               @PatientName AS PatientName,
               @PatientPhoneNo AS PatientPhoneNo,
               @ClinicId AS ClinicId,
               @ClinicName AS ClinicName,
               @MedicineForWhom AS MedicineForWhom,
               @MongoDocumentId AS MongoDocumentId,
               @JsonDocsId AS JsonDocsId,
               @Status AS Status,
               @SharedWithPharmacyId AS SharedWithPharmacyId,
               @SharedAt AS SharedAt,
               @CreatedAt AS CreatedAt,
               @ProviderId AS ProviderId
           ) AS Source
    ON Target.Id = Source.Id
    WHEN MATCHED THEN
        UPDATE SET
            ConsultationId = Source.ConsultationId,
            PatientId = Source.PatientId,
            DoctorId = Source.DoctorId,
            DoctorName = Source.DoctorName,
            PatientName = Source.PatientName,
            PatientPhoneNo = Source.PatientPhoneNo,
            ClinicId = Source.ClinicId,
            ClinicName = Source.ClinicName,
            MedicineForWhom = Source.MedicineForWhom,
            MongoDocumentId = Source.MongoDocumentId,
            JsonDocsId = Source.JsonDocsId,
            Status = Source.Status,
            SharedWithPharmacyId = Source.SharedWithPharmacyId,
            SharedAt = Source.SharedAt,
            CreatedAt = Source.CreatedAt,
            ProviderId=Source.ProviderId
    WHEN NOT MATCHED THEN
        INSERT ( ConsultationId, PatientId, DoctorId, DoctorName, PatientName, PatientPhoneNo, ClinicId, ClinicName, MedicineForWhom, MongoDocumentId, JsonDocsId, Status, SharedWithPharmacyId, SharedAt, CreatedAt,ProviderId)
        VALUES ( Source.ConsultationId, Source.PatientId, Source.DoctorId, Source.DoctorName, Source.PatientName, Source.PatientPhoneNo, Source.ClinicId, Source.ClinicName, Source.MedicineForWhom, Source.MongoDocumentId, Source.JsonDocsId, Source.Status, Source.SharedWithPharmacyId, Source.SharedAt, Source.CreatedAt, Source.ProviderId)
        OUTPUT INSERTED.Id INTO @OutputTable;

    -- Return the Id of the inserted or updated record
    SELECT Id FROM @OutputTable;
END;