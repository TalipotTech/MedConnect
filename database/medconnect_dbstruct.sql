/*Table to store the json data*/
CREATE TABLE dbo.JsonDocs
(
 [Id] bigint primary key identity,
    [Log] nvarchar(max) NULL,
	[JsonDocumentId] [nvarchar](50) NULL

)
 alter table [dbo].[JsonDocs] add DocFor char(10) --diag|consult|presc|lab
  alter table [dbo].[JsonDocs] add ConsultationId bigint
 alter table [dbo].[JsonDocs] add PatientName nvarchar(100)
 alter table [dbo].[JsonDocs] add PhoneNo varchar(20)
 alter table [dbo].[JsonDocs] add CreatedTime datetime default getdate()

CREATE TABLE [dbo].[provider_prescriptions](
	[Id] [bigint] IDENTITY(1,1) NOT NULL,
	[ConsultationId] [bigint] NULL,
	[PatientId] [bigint]  NULL,
	[DoctorId] [bigint] NULL,
	[DoctorName] nvarchar(100) NULL,
	[PatientName] nvarchar(100) NULL,
	[PatientPhoneNo] varchar(20) NULL,
	[ClinicId] [int]  NULL,
	[ClinicName] nvarchar(200) NULL,
	[MedicineForWhom] varchar(6) NULL default 'self',
	[MongoDocumentId] [nvarchar](50) NOT NULL,
	[JsonDocsId] bigint null ,
	[Status] [nvarchar](30) NOT NULL,
	[SharedWithPharmacyId] [bigint] NULL,
	[SharedAt] [datetime2](7) NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
 CONSTRAINT [PK_provider_prescriptions] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

alter table  [provider_prescriptions] add ProviderId int;

GO
