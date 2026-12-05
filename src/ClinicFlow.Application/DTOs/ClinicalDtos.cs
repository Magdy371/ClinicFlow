using ClinicFlow.Domain.Enums;

namespace ClinicFlow.Application.DTOs
{
    public sealed record CreatePatientRequest(
        string MedicalRecordNumber,
        string FirstName,
        string LastName,
        DateOnly DateOfBirth,
        Gender Gender,
        string Phone,
        string? Email,
        string? InsuranceProvider,
        string? InsurancePolicyNumber,
        string? AllergiesJson);

    public sealed record PatientResponse(
        Guid Id,
        Guid ClinicId,
        string MedicalRecordNumber,
        string FullName,
        DateOnly DateOfBirth,
        Gender Gender,
        string Phone,
        string? Email,
        string? InsuranceProvider,
        string? InsurancePolicyNumber,
        DateTimeOffset CreatedAtUtc);

    public sealed record ScheduleAppointmentRequest(
        Guid PatientId,
        Guid DoctorId,
        DateTimeOffset ScheduledStartUtc,
        DateTimeOffset ScheduledEndUtc,
        string Reason,
        string? IdempotencyKey,
        VisitType VisitType = VisitType.FirstVisit,
        Guid? ParentAppointmentId = null);

    public sealed record TransitionAppointmentStatusRequest(
        AppointmentStatus NextStatus,
        string? Notes);

    public sealed record AppointmentResponse(
        Guid Id,
        Guid ClinicId,
        Guid PatientId,
        Guid DoctorId,
        DateTimeOffset ScheduledStartUtc,
        DateTimeOffset ScheduledEndUtc,
        AppointmentStatus Status,
        string Reason,
        string? Notes,
        VisitType VisitType = VisitType.FirstVisit,
        Guid? ParentAppointmentId = null,
        DateTimeOffset? RevisionEligibleUntilUtc = null,
        decimal AppliedFee = 0m);

    public sealed record CreateMedicalRecordRequest(
        Guid PatientId,
        Guid DoctorId,
        Guid? AppointmentId,
        string DiagnosisCode,
        string DiagnosisSummary,
        string ClinicalNotes,
        string? VitalsJson);

    public sealed record MedicalRecordResponse(
        Guid Id,
        Guid PatientId,
        Guid DoctorId,
        Guid? AppointmentId,
        string DiagnosisCode,
        string DiagnosisSummary,
        string ClinicalNotes,
        string? VitalsJson,
        DateTimeOffset CreatedAtUtc);
}
