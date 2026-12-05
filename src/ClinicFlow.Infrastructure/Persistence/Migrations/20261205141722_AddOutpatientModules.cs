using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicFlow.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261205141722_AddOutpatientModules : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "ClinicId",
            table: "prescriptions",
            type: "uuid",
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

        migrationBuilder.AddColumn<string>(
            name: "Instructions",
            table: "prescriptions",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "AmountPaid",
            table: "invoices",
            type: "numeric",
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<int>(
            name: "FreeRevisionWindowDays",
            table: "doctor_profiles",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<decimal>(
            name: "RevisionFee",
            table: "doctor_profiles",
            type: "numeric",
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "AppliedFee",
            table: "appointments",
            type: "numeric",
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<Guid>(
            name: "ParentAppointmentId",
            table: "appointments",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "RevisionEligibleUntilUtc",
            table: "appointments",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "VisitType",
            table: "appointments",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "medical_attachments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ClinicId = table.Column<Guid>(type: "uuid", nullable: false),
                PatientId = table.Column<Guid>(type: "uuid", nullable: false),
                MedicalRecordId = table.Column<Guid>(type: "uuid", nullable: true),
                UploadedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                Modality = table.Column<int>(type: "integer", nullable: false),
                BodyPart = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                ContentType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                StorageKey = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                RadiologistNotes = table.Column<string>(type: "text", nullable: true),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: false),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                DeletedBy = table.Column<string>(type: "text", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_medical_attachments", x => x.Id);
                table.ForeignKey(
                    name: "FK_medical_attachments_medical_records_MedicalRecordId",
                    column: x => x.MedicalRecordId,
                    principalTable: "medical_records",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_medical_attachments_patients_PatientId",
                    column: x => x.PatientId,
                    principalTable: "patients",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "patient_notifications",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ClinicId = table.Column<Guid>(type: "uuid", nullable: false),
                PatientId = table.Column<Guid>(type: "uuid", nullable: false),
                AppointmentId = table.Column<Guid>(type: "uuid", nullable: true),
                Type = table.Column<int>(type: "integer", nullable: false),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Message = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                MetadataJson = table.Column<string>(type: "jsonb", nullable: true),
                IsRead = table.Column<bool>(type: "boolean", nullable: false),
                ReadAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                SentAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: false),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                DeletedBy = table.Column<string>(type: "text", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_patient_notifications", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "payments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ClinicId = table.Column<Guid>(type: "uuid", nullable: false),
                InvoiceId = table.Column<Guid>(type: "uuid", nullable: false),
                PatientId = table.Column<Guid>(type: "uuid", nullable: false),
                Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Method = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                TransactionReference = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                IdempotencyKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                PaidAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: false),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                DeletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                DeletedBy = table.Column<string>(type: "text", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_payments", x => x.Id);
                table.ForeignKey(
                    name: "FK_payments_invoices_InvoiceId",
                    column: x => x.InvoiceId,
                    principalTable: "invoices",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_medical_attachments_ClinicId_PatientId_CreatedAtUtc",
            table: "medical_attachments",
            columns: new[] { "ClinicId", "PatientId", "CreatedAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_medical_attachments_MedicalRecordId",
            table: "medical_attachments",
            column: "MedicalRecordId");

        migrationBuilder.CreateIndex(
            name: "IX_medical_attachments_PatientId",
            table: "medical_attachments",
            column: "PatientId");

        migrationBuilder.CreateIndex(
            name: "IX_patient_notifications_ClinicId_PatientId_SentAtUtc",
            table: "patient_notifications",
            columns: new[] { "ClinicId", "PatientId", "SentAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_payments_ClinicId_PaidAtUtc",
            table: "payments",
            columns: new[] { "ClinicId", "PaidAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_payments_IdempotencyKey",
            table: "payments",
            column: "IdempotencyKey",
            unique: true,
            filter: "\"IdempotencyKey\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_payments_InvoiceId",
            table: "payments",
            column: "InvoiceId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "medical_attachments");

        migrationBuilder.DropTable(
            name: "patient_notifications");

        migrationBuilder.DropTable(
            name: "payments");

        migrationBuilder.DropColumn(
            name: "ClinicId",
            table: "prescriptions");

        migrationBuilder.DropColumn(
            name: "Instructions",
            table: "prescriptions");

        migrationBuilder.DropColumn(
            name: "AmountPaid",
            table: "invoices");

        migrationBuilder.DropColumn(
            name: "FreeRevisionWindowDays",
            table: "doctor_profiles");

        migrationBuilder.DropColumn(
            name: "RevisionFee",
            table: "doctor_profiles");

        migrationBuilder.DropColumn(
            name: "AppliedFee",
            table: "appointments");

        migrationBuilder.DropColumn(
            name: "ParentAppointmentId",
            table: "appointments");

        migrationBuilder.DropColumn(
            name: "RevisionEligibleUntilUtc",
            table: "appointments");

        migrationBuilder.DropColumn(
            name: "VisitType",
            table: "appointments");
    }
}
