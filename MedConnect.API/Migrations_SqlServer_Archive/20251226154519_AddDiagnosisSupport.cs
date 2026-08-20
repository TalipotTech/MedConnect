using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedConnect.API.Migrations
{
    /// <inheritdoc />
    public partial class AddDiagnosisSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ProviderId column already exists in provider_prescriptions table
            // migrationBuilder.AddColumn<int>(
            //     name: "ProviderId",
            //     table: "provider_prescriptions",
            //     type: "int",
            //     nullable: true);

            // JsonDocs columns already exist in database
            // migrationBuilder.AddColumn<long>(
            //     name: "ConsultationId",
            //     table: "JsonDocs",
            //     type: "bigint",
            //     nullable: true);

            // migrationBuilder.AddColumn<DateTime>(
            //     name: "CreatedTime",
            //     table: "JsonDocs",
            //     type: "datetime2",
            //     nullable: false,
            //     defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            // migrationBuilder.AddColumn<string>(
            //     name: "DocFor",
            //     table: "JsonDocs",
            //     type: "nvarchar(10)",
            //     maxLength: 10,
            //     nullable: true);

            // migrationBuilder.AddColumn<string>(
            //     name: "PatientName",
            //     table: "JsonDocs",
            //     type: "nvarchar(100)",
            //     maxLength: 100,
            //     nullable: true);

            // migrationBuilder.AddColumn<string>(
            //     name: "PhoneNo",
            //     table: "JsonDocs",
            //     type: "nvarchar(20)",
            //     maxLength: 20,
            //     nullable: true);

            migrationBuilder.CreateTable(
                name: "DiagnosisSessions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConsultationId = table.Column<long>(type: "bigint", nullable: false),
                    MongoDocumentId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CurrentVersion = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsHipaaCompliant = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiagnosisSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DiagnosisSessions_consultations_ConsultationId",
                        column: x => x.ConsultationId,
                        principalTable: "consultations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DiagnosisVersions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DiagnosisSessionId = table.Column<long>(type: "bigint", nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    MongoDocumentId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DoctorNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ImageCount = table.Column<int>(type: "int", nullable: false),
                    AiModelUsed = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AiConfidence = table.Column<double>(type: "float", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiagnosisVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DiagnosisVersions_DiagnosisSessions_DiagnosisSessionId",
                        column: x => x.DiagnosisSessionId,
                        principalTable: "DiagnosisSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DiagnosisSessions_ConsultationId",
                table: "DiagnosisSessions",
                column: "ConsultationId");

            migrationBuilder.CreateIndex(
                name: "IX_DiagnosisSessions_CreatedAt",
                table: "DiagnosisSessions",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_DiagnosisVersions_DiagnosisSessionId_VersionNumber",
                table: "DiagnosisVersions",
                columns: new[] { "DiagnosisSessionId", "VersionNumber" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DiagnosisVersions");

            migrationBuilder.DropTable(
                name: "DiagnosisSessions");

            // ProviderId column was not added by this migration
            // migrationBuilder.DropColumn(
            //     name: "ProviderId",
            //     table: "provider_prescriptions");

            // JsonDocs columns were not added by this migration
            // migrationBuilder.DropColumn(
            //     name: "ConsultationId",
            //     table: "JsonDocs");

            // migrationBuilder.DropColumn(
            //     name: "CreatedTime",
            //     table: "JsonDocs");

            // migrationBuilder.DropColumn(
            //     name: "DocFor",
            //     table: "JsonDocs");

            // migrationBuilder.DropColumn(
            //     name: "PatientName",
            //     table: "JsonDocs");

            // migrationBuilder.DropColumn(
            //     name: "PhoneNo",
            //     table: "JsonDocs");
        }
    }
}
