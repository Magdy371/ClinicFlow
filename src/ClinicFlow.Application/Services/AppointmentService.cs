using ClinicFlow.Application.Common;
using ClinicFlow.Application.DTOs;
using ClinicFlow.Application.Interfaces;
using ClinicFlow.Domain.Entities;

namespace ClinicFlow.Application.Services;

public sealed class AppointmentService(
    IAppointmentRepository appointments,
    ICacheService cache,
    IUnitOfWork unitOfWork)
{
    public async Task<Result<IReadOnlyList<AppointmentResponse>>> GetDoctorDailyScheduleAsync(
        Guid clinicId, Guid doctorId, DateOnly date, CancellationToken ct = default)
    {
        var items = await cache.GetOrCreateAsync(
            CacheKeys.DoctorDailySchedule(doctorId, date),
            async token =>
            {
                var list = await appointments.GetDoctorDailyScheduleAsync(clinicId, doctorId, date, token);
                return list.Select(Map).ToArray();
            },
            expiration: TimeSpan.FromMinutes(3),
            tags: [CacheKeys.ClinicTag(clinicId), CacheKeys.DoctorScheduleTag(doctorId)],
            ct: ct);

        return Result<IReadOnlyList<AppointmentResponse>>.Success(items);
    }

    public async Task<Result<AppointmentResponse>> ScheduleAsync(
        Guid clinicId, ScheduleAppointmentRequest request, CancellationToken ct = default)
    {
        // Idempotent booking: return existing appointment if client retries with same Idempotency-Key
        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            var existing = await appointments.GetByIdempotencyKeyAsync(request.IdempotencyKey, ct);
            if (existing is not null)
                return Result<AppointmentResponse>.Success(Map(existing));
        }

        // Fast-path overlap check (backed by PostgreSQL btree_gist EXCLUDE constraint for race safety)
        if (await appointments.HasDoctorOverlapAsync(request.DoctorId, request.ScheduledStartUtc, request.ScheduledEndUtc, ct))
            return Result<AppointmentResponse>.Conflict(
                "DOCTOR_SLOT_CONFLICT",
                "The selected doctor already has an overlapping appointment in this time window.");

        var appointment = new Appointment(
            clinicId,
            request.PatientId,
            request.DoctorId,
            request.ScheduledStartUtc,
            request.ScheduledEndUtc,
            request.Reason,
            request.IdempotencyKey);

        await appointments.AddAsync(appointment, ct);
        await unitOfWork.SaveChangesAsync(ct);

        await cache.RemoveByTagAsync(CacheKeys.DoctorScheduleTag(request.DoctorId), ct);
        return Result<AppointmentResponse>.Success(Map(appointment));
    }

    public async Task<Result<AppointmentResponse>> TransitionStatusAsync(
        Guid clinicId, Guid appointmentId, TransitionAppointmentStatusRequest request, CancellationToken ct = default)
    {
        var appointment = await appointments.GetByIdAsync(clinicId, appointmentId, ct);
        if (appointment is null)
            return Result<AppointmentResponse>.NotFound($"Appointment '{appointmentId}' was not found.");

        appointment.TransitionTo(request.NextStatus, request.Notes);
        await unitOfWork.SaveChangesAsync(ct);

        await cache.RemoveByTagAsync(CacheKeys.DoctorScheduleTag(appointment.DoctorId), ct);
        return Result<AppointmentResponse>.Success(Map(appointment));
    }

    private static AppointmentResponse Map(Appointment a) => new(
        a.Id,
        a.ClinicId,
        a.PatientId,
        a.DoctorId,
        a.ScheduledStartUtc,
        a.ScheduledEndUtc,
        a.Status,
        a.Reason,
        a.Notes);
}
