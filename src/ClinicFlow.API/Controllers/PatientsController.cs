using ClinicFlow.API.Extensions;
using ClinicFlow.Application.DTOs;
using ClinicFlow.Application.Interfaces;
using ClinicFlow.Application.Services;
using ClinicFlow.Domain.Constants;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace ClinicFlow.API.Controllers;

[ApiController]
[Route("api/v1/clinics/{clinicId:guid}/patients")]
public sealed class PatientsController(
    PatientService patientService,
    PatientHistoryService historyService,
    ICurrentUserService currentUser,
    IValidator<CreatePatientRequest> validator) : ControllerBase
{
    [RequirePermission(Permissions.PatientsRead)]
    [HttpGet]
    public async Task<IActionResult> Search(
        Guid clinicId, [FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        return (await patientService.SearchAsync(clinicId, q, page, pageSize, ct)).ToActionResult(this);
    }

    [RequirePermission(Permissions.PatientsRead)]
    [HttpGet("{patientId:guid}")]
    public async Task<IActionResult> GetById(Guid clinicId, Guid patientId, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        return (await patientService.GetByIdAsync(clinicId, patientId, ct)).ToActionResult(this);
    }

    [RequirePermission(Permissions.PatientsRead)]
    [HttpGet("{patientId:guid}/history")]
    public async Task<IActionResult> GetFullHistory(Guid clinicId, Guid patientId, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        return (await historyService.GetFullHistoryAsync(clinicId, patientId, ct)).ToActionResult(this);
    }

    [RequirePermission(Permissions.PatientsWrite)]
    [HttpPost]
    public async Task<IActionResult> Create(Guid clinicId, [FromBody] CreatePatientRequest req, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        var validation = await validator.ValidateAsync(req, ct);
        if (!validation.IsValid) return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        return (await patientService.CreateAsync(clinicId, req, ct))
            .ToActionResult(this, p => Created($"/api/v1/clinics/{clinicId}/patients/{p.Id}", p));
    }
}
