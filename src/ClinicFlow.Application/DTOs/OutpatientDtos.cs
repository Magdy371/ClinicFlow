using ClinicFlow.Domain.Enums;

namespace ClinicFlow.Application.DTOs
{
    public sealed record IssuePrescriptionRequest(
        Guid MedicalRecordId,
        Guid PatientId,
        Guid DoctorId,
        string MedicationName,
        string Dosage,
        string Frequency,
        int DurationDays,
        string? Instructions);

    public sealed record UpdatePrescriptionStatusRequest(PrescriptionStatus Status);

    public sealed record PrescriptionResponse(
        Guid Id,
        Guid MedicalRecordId,
        Guid PatientId,
        Guid DoctorId,
        string MedicationName,
        string Dosage,
        string Frequency,
        int DurationDays,
        string? Instructions,
        PrescriptionStatus Status,
        DateTimeOffset IssuedAtUtc,
        string? AllergyWarning);

    public sealed record MedicalAttachmentResponse(
        Guid Id,
        Guid ClinicId,
        Guid PatientId,
        Guid? MedicalRecordId,
        ImagingModality Modality,
        string? BodyPart,
        string FileName,
        string ContentType,
        long FileSizeBytes,
        string? RadiologistNotes,
        string DownloadUrl,
        DateTimeOffset CreatedAtUtc);

    public sealed record UpdateAttachmentNotesRequest(string RadiologistNotes);

    public sealed record CreateInvoiceRequest(
        Guid PatientId,
        Guid? AppointmentId,
        decimal Subtotal,
        decimal InsuranceCovered);

    public sealed record RecordPaymentRequest(
        decimal Amount,
        PaymentMethod Method,
        string? TransactionReference,
        string? IdempotencyKey);

    public sealed record PaymentResponse(
        Guid Id,
        Guid InvoiceId,
        Guid PatientId,
        decimal Amount,
        PaymentMethod Method,
        PaymentStatus Status,
        string? TransactionReference,
        DateTimeOffset PaidAtUtc);

    public sealed record InvoiceResponse(
        Guid Id,
        Guid ClinicId,
        Guid PatientId,
        Guid? AppointmentId,
        decimal Subtotal,
        decimal InsuranceCovered,
        decimal PatientResponsibility,
        decimal AmountPaid,
        decimal BalanceDue,
        InvoiceStatus Status,
        DateTimeOffset IssuedAtUtc,
        DateTimeOffset? PaidAtUtc);

    public sealed record DailyRevenueResponse(Guid ClinicId, DateOnly Date, decimal TotalCollected);

    public sealed record SendNotificationRequest(
        NotificationType Type,
        string Title,
        string Message,
        Guid? AppointmentId = null,
        string? MetadataJson = null);

    public sealed record NotificationEventDto(
        Guid Id,
        Guid ClinicId,
        Guid PatientId,
        Guid? AppointmentId,
        NotificationType Type,
        string Title,
        string Message,
        string? MetadataJson,
        bool IsRead,
        DateTimeOffset SentAtUtc);

    public sealed record RevisionEligibilityResponse(
        Guid AppointmentId,
        bool IsEligible,
        DateTimeOffset? EligibleUntilUtc,
        decimal RevisionFee);

    public sealed record PatientHistoryResponse(
        PatientResponse Patient,
        string? AllergiesJson,
        IReadOnlyList<AppointmentResponse> Appointments,
        IReadOnlyList<MedicalRecordResponse> MedicalRecords,
        IReadOnlyList<PrescriptionResponse> Prescriptions,
        IReadOnlyList<MedicalAttachmentResponse> ImagingAttachments,
        IReadOnlyList<InvoiceResponse> Invoices);
}
