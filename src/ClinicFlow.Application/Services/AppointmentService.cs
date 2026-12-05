using ClinicFlow.Application.Common;
using ClinicFlow.Application.DTOs;
using ClinicFlow.Application.Interfaces;
using ClinicFlow.Domain.Entities;
using ClinicFlow.Domain.Enums;

namespace ClinicFlow.Application.Services
{
    public sealed class AppointmentService(
        IAppointmentRepository appointments,
        IDoctorRepository doctors,
        ICacheService cache,
        IUnitOfWork unitOfWork)
    {
        public async Task<Result<IReadOnlyList<AppointmentResponse>>> GetDoctorDailyScheduleAsync(
            Guid clinicId, Guid doctorId, DateOnly date, CancellationToken ct = default)
        {
            AppointmentResponse[] items = await cache.GetOrCreateAsync(
                CacheKeys.DoctorDailySchedule(doctorId, date),
                async token =>
                {
                    IReadOnlyList<Appointment> list = await appointments.GetDoctorDailyScheduleAsync(clinicId, doctorId, date, token);
                    return list.Select(Map).ToArray();
                },
                expiration: TimeSpan.FromMinutes(3),
                tags: [CacheKeys.ClinicTag(clinicId), CacheKeys.DoctorScheduleTag(doctorId)],
                ct: ct);

            return Result<IReadOnlyList<AppointmentResponse>>.Success(items);
        }

        public async Task<Result<RevisionEligibilityResponse>> CheckRevisionEligibilityAsync(
            Guid clinicId, Guid appointmentId, CancellationToken ct = default)
        {
            Appointment? appt = await appointments.GetByIdAsync(clinicId, appointmentId, ct);
            if (appt is null)
            {
                return Result<RevisionEligibilityResponse>.NotFound($"Appointment '{appointmentId}' was not found.");
            }

            DoctorProfile? doctor = await doctors.GetByIdAsync(clinicId, appt.DoctorId, ct);
            bool eligible = appt.IsRevisionEligible(DateTimeOffset.UtcNow);
            return Result<RevisionEligibilityResponse>.Success(new RevisionEligibilityResponse(
                appt.Id,
                eligible,
                appt.RevisionEligibleUntilUtc,
                doctor?.RevisionFee ?? 0m));
        }

        public async Task<Result<AppointmentResponse>> ScheduleAsync(
            Guid clinicId, ScheduleAppointmentRequest request, CancellationToken ct = default)
        {
            if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
            {
                Appointment? existing = await appointments.GetByIdempotencyKeyAsync(request.IdempotencyKey, ct);
                if (existing is not null)
                {
                    return Result<AppointmentResponse>.Success(Map(existing));
                }
            }

            if (await appointments.HasDoctorOverlapAsync(request.DoctorId, request.ScheduledStartUtc, request.ScheduledEndUtc, ct))
            {
                return Result<AppointmentResponse>.Conflict(
                    "DOCTOR_SLOT_CONFLICT",
                    "The selected doctor already has an overlapping appointment in this time window.");
            }

            DoctorProfile? doctor = await doctors.GetByIdAsync(clinicId, request.DoctorId, ct);
            decimal appliedFee = doctor?.ConsultationFee ?? 0m;

            if (request.VisitType == VisitType.Revision)
            {
                if (request.ParentAppointmentId is null)
                {
                    return Result<AppointmentResponse>.Failure(
                        new Error("PARENT_APPOINTMENT_REQUIRED", "Revision visits require a parent completed appointment.", 400));
                }

                Appointment? parent = await appointments.GetByIdAsync(clinicId, request.ParentAppointmentId.Value, ct);
                if (parent is null || parent.PatientId != request.PatientId)
                {
                    return Result<AppointmentResponse>.NotFound("Original appointment for revision was not found.");
                }

                if (!parent.IsRevisionEligible(request.ScheduledStartUtc))
                {
                    return Result<AppointmentResponse>.Failure(
                        new Error("REVISION_WINDOW_EXPIRED", "The free/discounted revision window has expired for this visit.", 400));
                }

                appliedFee = doctor?.RevisionFee ?? 0m;
            }

            Appointment appointment = new(
                clinicId,
                request.PatientId,
                request.DoctorId,
                request.ScheduledStartUtc,
                request.ScheduledEndUtc,
                request.Reason,
                request.IdempotencyKey,
                request.VisitType,
                request.ParentAppointmentId,
                appliedFee);

            await appointments.AddAsync(appointment, ct);
            await unitOfWork.SaveChangesAsync(ct);

            await Task.WhenAll(
                cache.RemoveByTagAsync(CacheKeys.DoctorScheduleTag(request.DoctorId), ct).AsTask(),
                cache.RemoveByTagAsync(CacheKeys.PatientTag(request.PatientId), ct).AsTask());

            return Result<AppointmentResponse>.Success(Map(appointment));
        }

        public async Task<Result<AppointmentResponse>> TransitionStatusAsync(
            Guid clinicId, Guid appointmentId, TransitionAppointmentStatusRequest request, CancellationToken ct = default)
        {
            Appointment? appointment = await appointments.GetByIdAsync(clinicId, appointmentId, ct);
            if (appointment is null)
            {
                return Result<AppointmentResponse>.NotFound($"Appointment '{appointmentId}' was not found.");
            }

            appointment.TransitionTo(request.NextStatus, request.Notes);

            if (request.NextStatus == AppointmentStatus.Completed && appointment.VisitType == VisitType.FirstVisit)
            {
                DoctorProfile? doctor = await doctors.GetByIdAsync(clinicId, appointment.DoctorId, ct);
                appointment.OpenRevisionWindow(doctor?.FreeRevisionWindowDays ?? 7);
            }

            await unitOfWork.SaveChangesAsync(ct);

            await Task.WhenAll(
                cache.RemoveByTagAsync(CacheKeys.DoctorScheduleTag(appointment.DoctorId), ct).AsTask(),
                cache.RemoveByTagAsync(CacheKeys.PatientTag(appointment.PatientId), ct).AsTask());

            return Result<AppointmentResponse>.Success(Map(appointment));
        }

        internal static AppointmentResponse Map(Appointment a)
        {
            return new(
            a.Id,
            a.ClinicId,
            a.PatientId,
            a.DoctorId,
            a.ScheduledStartUtc,
            a.ScheduledEndUtc,
            a.Status,
            a.Reason,
            a.Notes,
            a.VisitType,
            a.ParentAppointmentId,
            a.RevisionEligibleUntilUtc,
            a.AppliedFee);
        }
    }
}
