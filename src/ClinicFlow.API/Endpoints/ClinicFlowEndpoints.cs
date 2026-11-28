using ClinicFlow.API.Extensions;
using ClinicFlow.Application.DTOs;
using ClinicFlow.Application.Interfaces;
using ClinicFlow.Application.Services;
using ClinicFlow.Domain.Constants;

namespace ClinicFlow.API.Endpoints;

public static class ClinicFlowEndpoints
{
    public static WebApplication MapClinicFlowEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api/v1");

        // --------------------------------------------------------------------
        // Auth & Staff Provisioning
        // --------------------------------------------------------------------
        var auth = api.MapGroup("/auth").WithTags("Auth");

        auth.MapPost("/login", async (LoginRequest req, AuthService svc, CancellationToken ct)
                => (await svc.LoginAsync(req, ct)).ToHttpResult())
            .AllowAnonymous()
            .RequireRateLimiting("auth-strict")
            .WithValidation<LoginRequest>();

        auth.MapPost("/refresh", async (RefreshTokenRequest req, AuthService svc, CancellationToken ct)
                => (await svc.RefreshAsync(req, ct)).ToHttpResult())
            .AllowAnonymous()
            .RequireRateLimiting("auth-strict");

        auth.MapPost("/staff", async (RegisterStaffRequest req, AuthService svc, CancellationToken ct)
                => (await svc.RegisterStaffAsync(req, ct)).ToHttpResult(id => Results.Created($"/api/v1/users/{id}", new { id })))
            .RequirePermission(Permissions.UsersManage);

        // --------------------------------------------------------------------
        // Patients (Multi-Clinic Tenant Scoped + Trigram Search + HybridCache)
        // --------------------------------------------------------------------
        var patients = api.MapGroup("/clinics/{clinicId:guid}/patients").WithTags("Patients");

        patients.MapGet("/", async (
                Guid clinicId,
                ICurrentUserService currentUser,
                PatientService svc,
                string? q = null,
                int page = 1,
                int pageSize = 20,
                CancellationToken ct = default) =>
            {
                if (!CanAccessClinic(currentUser, clinicId))
                    return Results.Forbid();

                return (await svc.SearchAsync(clinicId, q, page, pageSize, ct)).ToHttpResult();
            })
            .RequirePermission(Permissions.PatientsRead);

        patients.MapGet("/{patientId:guid}", async (
                Guid clinicId,
                Guid patientId,
                ICurrentUserService currentUser,
                PatientService svc,
                CancellationToken ct) =>
            {
                if (!CanAccessClinic(currentUser, clinicId))
                    return Results.Forbid();

                return (await svc.GetByIdAsync(clinicId, patientId, ct)).ToHttpResult();
            })
            .RequirePermission(Permissions.PatientsRead);

        patients.MapPost("/", async (
                Guid clinicId,
                CreatePatientRequest req,
                ICurrentUserService currentUser,
                PatientService svc,
                CancellationToken ct) =>
            {
                if (!CanAccessClinic(currentUser, clinicId))
                    return Results.Forbid();

                return (await svc.CreateAsync(clinicId, req, ct))
                    .ToHttpResult(p => Results.Created($"/api/v1/clinics/{clinicId}/patients/{p.Id}", p));
            })
            .RequirePermission(Permissions.PatientsWrite)
            .WithValidation<CreatePatientRequest>();

        // --------------------------------------------------------------------
        // Appointments (Idempotent + Covering Index + PG Exclusion Constraint)
        // --------------------------------------------------------------------
        var appointments = api.MapGroup("/clinics/{clinicId:guid}/appointments").WithTags("Appointments");

        appointments.MapGet("/doctors/{doctorId:guid}/daily", async (
                Guid clinicId,
                Guid doctorId,
                DateOnly date,
                ICurrentUserService currentUser,
                AppointmentService svc,
                CancellationToken ct) =>
            {
                if (!CanAccessClinic(currentUser, clinicId))
                    return Results.Forbid();

                return (await svc.GetDoctorDailyScheduleAsync(clinicId, doctorId, date, ct)).ToHttpResult();
            })
            .RequirePermission(Permissions.AppointmentsRead);

        appointments.MapPost("/", async (
                Guid clinicId,
                ScheduleAppointmentRequest req,
                ICurrentUserService currentUser,
                AppointmentService svc,
                CancellationToken ct) =>
            {
                if (!CanAccessClinic(currentUser, clinicId))
                    return Results.Forbid();

                return (await svc.ScheduleAsync(clinicId, req, ct))
                    .ToHttpResult(a => Results.Created($"/api/v1/clinics/{clinicId}/appointments/{a.Id}", a));
            })
            .RequirePermission(Permissions.AppointmentsSchedule)
            .WithValidation<ScheduleAppointmentRequest>();

        appointments.MapPatch("/{appointmentId:guid}/status", async (
                Guid clinicId,
                Guid appointmentId,
                TransitionAppointmentStatusRequest req,
                ICurrentUserService currentUser,
                AppointmentService svc,
                CancellationToken ct) =>
            {
                if (!CanAccessClinic(currentUser, clinicId))
                    return Results.Forbid();

                return (await svc.TransitionStatusAsync(clinicId, appointmentId, req, ct)).ToHttpResult();
            })
            .RequirePermission(Permissions.AppointmentsManageStatus);

        // --------------------------------------------------------------------
        // Electronic Medical Records (EMR)
        // --------------------------------------------------------------------
        var emr = api.MapGroup("/clinics/{clinicId:guid}/medical-records").WithTags("MedicalRecords");

        emr.MapGet("/patients/{patientId:guid}", async (
                Guid clinicId,
                Guid patientId,
                ICurrentUserService currentUser,
                MedicalRecordService svc,
                CancellationToken ct) =>
            {
                if (!CanAccessClinic(currentUser, clinicId))
                    return Results.Forbid();

                return (await svc.GetByPatientAsync(clinicId, patientId, ct)).ToHttpResult();
            })
            .RequirePermission(Permissions.MedicalRecordsRead);

        emr.MapPost("/", async (
                Guid clinicId,
                CreateMedicalRecordRequest req,
                ICurrentUserService currentUser,
                MedicalRecordService svc,
                CancellationToken ct) =>
            {
                if (!CanAccessClinic(currentUser, clinicId))
                    return Results.Forbid();

                return (await svc.CreateAsync(clinicId, req, ct))
                    .ToHttpResult(r => Results.Created($"/api/v1/clinics/{clinicId}/medical-records/{r.Id}", r));
            })
            .RequirePermission(Permissions.MedicalRecordsWrite)
            .WithValidation<CreateMedicalRecordRequest>();

        return app;
    }

    private static bool CanAccessClinic(ICurrentUserService user, Guid clinicId)
        => user.IsSuperAdmin || (user.ClinicId.HasValue && user.ClinicId.Value == clinicId);
}
