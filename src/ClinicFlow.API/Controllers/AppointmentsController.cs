using ClinicFlow.API.Extensions;
using ClinicFlow.Application.DTOs;
using ClinicFlow.Application.Interfaces;
using ClinicFlow.Application.Services;
using ClinicFlow.Domain.Constants;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace ClinicFlow.API.Controllers;

[ApiController]
[Route("api/v1/clinics/{clinicId:guid}/appointments")]
public sealed class AppointmentsController(
    AppointmentService appointmentService,
    ICurrentUserService currentUser,
    IValidator<ScheduleAppointmentRequest> validator) : ControllerBase
{
    [RequirePermission(Permissions.AppointmentsRead)]
    [HttpGet("doctors/{doctorId:guid}/daily")]
    public async Task<IActionResult> GetDoctorDailySchedule(
        Guid clinicId, Guid doctorId, [FromQuery] DateOnly date, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        return (await appointmentService.GetDoctorDailyScheduleAsync(clinicId, doctorId, date, ct)).ToActionResult(this);
    }

    [RequirePermission(Permissions.AppointmentsRead)]
    [HttpGet("{appointmentId:guid}/revision-eligibility")]
    public async Task<IActionResult> CheckRevisionEligibility(Guid clinicId, Guid appointmentId, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        return (await appointmentService.CheckRevisionEligibilityAsync(clinicId, appointmentId, ct)).ToActionResult(this);
    }

    [RequirePermission(Permissions.AppointmentsSchedule)]
    [HttpPost]
    public async Task<IActionResult> Schedule(Guid clinicId, [FromBody] ScheduleAppointmentRequest req, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        var validation = await validator.ValidateAsync(req, ct);
        if (!validation.IsValid) return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        return (await appointmentService.ScheduleAsync(clinicId, req, ct))
            .ToActionResult(this, a => Created($"/api/v1/clinics/{clinicId}/appointments/{a.Id}", a));
    }

    [RequirePermission(Permissions.AppointmentsManageStatus)]
    [HttpPatch("{appointmentId:guid}/status")]
    public async Task<IActionResult> TransitionStatus(
        Guid clinicId, Guid appointmentId, [FromBody] TransitionAppointmentStatusRequest req, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        return (await appointmentService.TransitionStatusAsync(clinicId, appointmentId, req, ct)).ToActionResult(this);
    }
}
