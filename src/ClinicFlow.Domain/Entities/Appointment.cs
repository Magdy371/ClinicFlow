using ClinicFlow.Domain.Common;
using ClinicFlow.Domain.Enums;
using ClinicFlow.Domain.Exceptions;

namespace ClinicFlow.Domain.Entities;

public sealed class Appointment : AuditableEntity
{
    public Guid ClinicId { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid DoctorId { get; private set; }
    public DateTimeOffset ScheduledStartUtc { get; private set; }
    public DateTimeOffset ScheduledEndUtc { get; private set; }
    public AppointmentStatus Status { get; private set; } = AppointmentStatus.Scheduled;
    public VisitType VisitType { get; private set; } = VisitType.FirstVisit;
    public Guid? ParentAppointmentId { get; private set; }
    public DateTimeOffset? RevisionEligibleUntilUtc { get; private set; }
    public decimal AppliedFee { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string? Notes { get; private set; }
    public string? IdempotencyKey { get; private set; }

    public Clinic Clinic { get; private set; } = null!;
    public Patient Patient { get; private set; } = null!;
    public DoctorProfile Doctor { get; private set; } = null!;

    private Appointment() { }

    public Appointment(
        Guid clinicId,
        Guid patientId,
        Guid doctorId,
        DateTimeOffset scheduledStartUtc,
        DateTimeOffset scheduledEndUtc,
        string reason,
        string? idempotencyKey = null,
        VisitType visitType = VisitType.FirstVisit,
        Guid? parentAppointmentId = null,
        decimal appliedFee = 0m)
    {
        if (scheduledEndUtc <= scheduledStartUtc)
            throw new DomainException("INVALID_TIME_RANGE", "Appointment end time must be after start time.");

        if ((scheduledEndUtc - scheduledStartUtc) > TimeSpan.FromHours(4))
            throw new DomainException("SLOT_TOO_LONG", "Outpatient appointments cannot exceed 4 hours.");

        if (visitType == VisitType.Revision && parentAppointmentId is null)
            throw new DomainException("PARENT_APPOINTMENT_REQUIRED", "Revision visits must reference an original completed appointment.");

        ClinicId = clinicId;
        PatientId = patientId;
        DoctorId = doctorId;
        ScheduledStartUtc = scheduledStartUtc;
        ScheduledEndUtc = scheduledEndUtc;
        Reason = reason.Trim();
        IdempotencyKey = string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim();
        VisitType = visitType;
        ParentAppointmentId = parentAppointmentId;
        AppliedFee = Math.Max(0m, appliedFee);
    }

    public void TransitionTo(AppointmentStatus nextStatus, string? notes = null)
    {
        var allowed = (Status, nextStatus) switch
        {
            (AppointmentStatus.Scheduled, AppointmentStatus.CheckedIn) => true,
            (AppointmentStatus.Scheduled, AppointmentStatus.Cancelled) => true,
            (AppointmentStatus.Scheduled, AppointmentStatus.NoShow) => true,
            (AppointmentStatus.CheckedIn, AppointmentStatus.InProgress) => true,
            (AppointmentStatus.CheckedIn, AppointmentStatus.Cancelled) => true,
            (AppointmentStatus.InProgress, AppointmentStatus.Completed) => true,
            _ => false
        };

        if (!allowed)
            throw new DomainException(
                "INVALID_STATUS_TRANSITION",
                $"Cannot transition appointment from {Status} to {nextStatus}.");

        Status = nextStatus;
        if (!string.IsNullOrWhiteSpace(notes))
            Notes = notes.Trim();
    }

    public void OpenRevisionWindow(int windowDays)
    {
        if (Status != AppointmentStatus.Completed || VisitType != VisitType.FirstVisit || windowDays <= 0)
            return;

        RevisionEligibleUntilUtc = DateTimeOffset.UtcNow.AddDays(windowDays);
    }

    public bool IsRevisionEligible(DateTimeOffset atUtc)
        => Status == AppointmentStatus.Completed
           && VisitType == VisitType.FirstVisit
           && RevisionEligibleUntilUtc.HasValue
           && atUtc <= RevisionEligibleUntilUtc.Value;
}
