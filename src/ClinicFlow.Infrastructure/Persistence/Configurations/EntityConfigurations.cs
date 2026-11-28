using ClinicFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicFlow.Infrastructure.Persistence.Configurations;

public sealed class ClinicConfiguration : IEntityTypeConfiguration<Clinic>
{
    public void Configure(EntityTypeBuilder<Clinic> b)
    {
        b.ToTable("clinics");
        b.HasKey(x => x.Id);
        b.Property(x => x.Code).HasMaxLength(32).IsRequired();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.HasIndex(x => x.Code).IsUnique().HasFilter("\"IsDeleted\" = false");
    }
}

public sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> b)
    {
        b.ToTable("departments");
        b.HasKey(x => x.Id);
        b.Property(x => x.Code).HasMaxLength(32).IsRequired();
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.HasIndex(x => new { x.ClinicId, x.Code }).IsUnique().HasFilter("\"IsDeleted\" = false");
    }
}

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("users");
        b.HasKey(x => x.Id);
        b.Property(x => x.Email).HasMaxLength(256).IsRequired();
        b.Property(x => x.NormalizedEmail).HasMaxLength(256).IsRequired();
        b.Property(x => x.FullName).HasMaxLength(200).IsRequired();
        b.HasIndex(x => x.NormalizedEmail).IsUnique().HasFilter("\"IsDeleted\" = false");
        b.HasIndex(x => new { x.ClinicId, x.IsActive });
    }
}

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> b)
    {
        b.ToTable("roles");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(64).IsRequired();
        b.HasIndex(x => x.Name).IsUnique();
    }
}

public sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> b)
    {
        b.ToTable("user_roles");
        b.HasKey(x => new { x.UserId, x.RoleId });
    }
}

public sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> b)
    {
        b.ToTable("role_permissions");
        b.HasKey(x => new { x.RoleId, x.Permission });
        b.Property(x => x.Permission).HasMaxLength(100);
    }
}

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> b)
    {
        b.ToTable("refresh_tokens");
        b.HasKey(x => x.Id);
        b.Property(x => x.TokenHash).HasMaxLength(128).IsRequired();
        b.HasIndex(x => x.TokenHash).IsUnique();
        b.HasIndex(x => new { x.UserId, x.ExpiresAtUtc }).HasFilter("\"RevokedAtUtc\" IS NULL");
    }
}

public sealed class PatientConfiguration : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> b)
    {
        b.ToTable("patients");
        b.HasKey(x => x.Id);
        b.Property(x => x.MedicalRecordNumber).HasMaxLength(32).IsRequired();
        b.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        b.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(30).IsRequired();
        b.Property(x => x.Email).HasMaxLength(256);
        b.Property(x => x.AllergiesJson).HasColumnType("jsonb");

        // Unique MRN per clinic among active (non-deleted) patients
        b.HasIndex(x => new { x.ClinicId, x.MedicalRecordNumber })
            .IsUnique()
            .HasDatabaseName("ux_patients_clinic_mrn_active")
            .HasFilter("\"IsDeleted\" = false");

        // GIN trigram indexes for fast ILIKE patient search
        b.HasIndex(x => x.LastName)
            .HasDatabaseName("ix_patients_last_name_trgm")
            .HasMethod("gin")
            .HasOperators("gin_trgm_ops");

        b.HasIndex(x => x.FirstName)
            .HasDatabaseName("ix_patients_first_name_trgm")
            .HasMethod("gin")
            .HasOperators("gin_trgm_ops");

        // Lookup by clinic + phone
        b.HasIndex(x => new { x.ClinicId, x.Phone })
            .HasDatabaseName("ix_patients_clinic_phone");
    }
}

public sealed class DoctorProfileConfiguration : IEntityTypeConfiguration<DoctorProfile>
{
    public void Configure(EntityTypeBuilder<DoctorProfile> b)
    {
        b.ToTable("doctor_profiles");
        b.HasKey(x => x.Id);
        b.Property(x => x.LicenseNumber).HasMaxLength(64).IsRequired();
        b.Property(x => x.Specialization).HasMaxLength(120).IsRequired();
        b.Property(x => x.ConsultationFee).HasPrecision(12, 2);
        b.HasIndex(x => x.LicenseNumber).IsUnique().HasFilter("\"IsDeleted\" = false");
        b.HasIndex(x => new { x.ClinicId, x.DepartmentId, x.IsAcceptingAppointments });
    }
}

public sealed class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> b)
    {
        b.ToTable("appointments");
        b.HasKey(x => x.Id);
        b.Property(x => x.Reason).HasMaxLength(500).IsRequired();
        b.Property(x => x.IdempotencyKey).HasMaxLength(128);

        // Covering B-Tree index for Index-Only Scans on doctor daily schedule
        b.HasIndex(x => new { x.DoctorId, x.ScheduledStartUtc })
            .IncludeProperties(x => new { x.PatientId, x.Status, x.ScheduledEndUtc })
            .HasDatabaseName("ix_appointments_doctor_schedule_covering")
            .HasFilter("\"IsDeleted\" = false");

        // Clinic check-in queue & status dashboard index
        b.HasIndex(x => new { x.ClinicId, x.Status, x.ScheduledStartUtc })
            .HasDatabaseName("ix_appointments_clinic_status_start")
            .HasFilter("\"IsDeleted\" = false");

        // Patient appointment history
        b.HasIndex(x => new { x.PatientId, x.ScheduledStartUtc })
            .IsDescending(false, true)
            .HasDatabaseName("ix_appointments_patient_history");

        // Unique partial index for idempotent booking retries
        b.HasIndex(x => x.IdempotencyKey)
            .IsUnique()
            .HasDatabaseName("ux_appointments_idempotency_key")
            .HasFilter("\"IdempotencyKey\" IS NOT NULL");
    }
}

public sealed class MedicalRecordConfiguration : IEntityTypeConfiguration<MedicalRecord>
{
    public void Configure(EntityTypeBuilder<MedicalRecord> b)
    {
        b.ToTable("medical_records");
        b.HasKey(x => x.Id);
        b.Property(x => x.DiagnosisCode).HasMaxLength(32).IsRequired();
        b.Property(x => x.DiagnosisSummary).HasMaxLength(500).IsRequired();
        b.Property(x => x.VitalsJson).HasColumnType("jsonb");

        b.HasIndex(x => new { x.ClinicId, x.PatientId, x.CreatedAtUtc })
            .IsDescending(false, false, true)
            .HasDatabaseName("ix_emr_clinic_patient_created");

        b.HasIndex(x => x.VitalsJson)
            .HasDatabaseName("ix_emr_vitals_gin")
            .HasMethod("gin")
            .HasOperators("jsonb_path_ops");
    }
}

public sealed class PrescriptionConfiguration : IEntityTypeConfiguration<Prescription>
{
    public void Configure(EntityTypeBuilder<Prescription> b)
    {
        b.ToTable("prescriptions");
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.PatientId, x.Status, x.IssuedAtUtc })
            .IsDescending(false, false, true);
    }
}

public sealed class LabOrderConfiguration : IEntityTypeConfiguration<LabOrder>
{
    public void Configure(EntityTypeBuilder<LabOrder> b)
    {
        b.ToTable("lab_orders");
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.PatientId, x.Status, x.OrderedAtUtc })
            .IsDescending(false, false, true);
    }
}

public sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> b)
    {
        b.ToTable("invoices");
        b.HasKey(x => x.Id);
        b.Property(x => x.Subtotal).HasPrecision(12, 2);
        b.Property(x => x.InsuranceCovered).HasPrecision(12, 2);
        b.Ignore(x => x.PatientResponsibility);
        b.HasIndex(x => new { x.ClinicId, x.Status, x.IssuedAtUtc })
            .IsDescending(false, false, true)
            .HasDatabaseName("ix_invoices_clinic_status_issued");
    }
}

public sealed class InventoryItemConfiguration : IEntityTypeConfiguration<InventoryItem>
{
    public void Configure(EntityTypeBuilder<InventoryItem> b)
    {
        b.ToTable("inventory_items");
        b.HasKey(x => x.Id);
        b.Property(x => x.Sku).HasMaxLength(64).IsRequired();
        b.Property(x => x.UnitPrice).HasPrecision(12, 2);
        b.HasIndex(x => new { x.ClinicId, x.Sku }).IsUnique().HasFilter("\"IsDeleted\" = false");

        // Partial index targeting ONLY low-stock items for instant reorder alerts
        b.HasIndex(x => new { x.ClinicId, x.QuantityOnHand })
            .HasDatabaseName("ix_inventory_low_stock_partial")
            .HasFilter("\"QuantityOnHand\" <= \"ReorderThreshold\" AND \"IsDeleted\" = false");
    }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("audit_logs");
        b.HasKey(x => x.Id);
        b.Property(x => x.Action).HasMaxLength(32).IsRequired();
        b.Property(x => x.EntityName).HasMaxLength(100).IsRequired();
        b.Property(x => x.EntityId).HasMaxLength(64).IsRequired();
        b.Property(x => x.ChangesJson).HasColumnType("jsonb");

        b.HasIndex(x => new { x.ClinicId, x.TimestampUtc })
            .IsDescending(false, true)
            .HasDatabaseName("ix_audit_logs_clinic_timestamp");
    }
}
