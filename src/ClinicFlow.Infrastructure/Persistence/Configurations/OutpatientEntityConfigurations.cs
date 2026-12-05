using ClinicFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicFlow.Infrastructure.Persistence.Configurations;

public sealed class MedicalAttachmentConfiguration : IEntityTypeConfiguration<MedicalAttachment>
{
    public void Configure(EntityTypeBuilder<MedicalAttachment> b)
    {
        b.ToTable("medical_attachments");
        b.HasKey(x => x.Id);
        b.Property(x => x.FileName).HasMaxLength(255).IsRequired();
        b.Property(x => x.ContentType).HasMaxLength(128).IsRequired();
        b.Property(x => x.StorageKey).HasMaxLength(512).IsRequired();
        b.Property(x => x.BodyPart).HasMaxLength(100);
        b.HasIndex(x => new { x.ClinicId, x.PatientId, x.CreatedAtUtc });
    }
}

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> b)
    {
        b.ToTable("payments");
        b.HasKey(x => x.Id);
        b.Property(x => x.Amount).HasPrecision(18, 2);
        b.Property(x => x.TransactionReference).HasMaxLength(128);
        b.Property(x => x.IdempotencyKey).HasMaxLength(128);
        b.HasIndex(x => x.IdempotencyKey).IsUnique().HasFilter("\"IdempotencyKey\" IS NOT NULL");
        b.HasIndex(x => new { x.ClinicId, x.PaidAtUtc });
    }
}

public sealed class PatientNotificationConfiguration : IEntityTypeConfiguration<PatientNotification>
{
    public void Configure(EntityTypeBuilder<PatientNotification> b)
    {
        b.ToTable("patient_notifications");
        b.HasKey(x => x.Id);
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Message).HasMaxLength(2000).IsRequired();
        b.Property(x => x.MetadataJson).HasColumnType("jsonb");
        b.HasIndex(x => new { x.ClinicId, x.PatientId, x.SentAtUtc });
    }
}
