using ClinicFlow.API.Extensions;
using ClinicFlow.Application.DTOs;
using ClinicFlow.Application.Interfaces;
using ClinicFlow.Application.Services;
using ClinicFlow.Domain.Constants;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace ClinicFlow.API.Controllers;

[ApiController]
[Route("api/v1/clinics/{clinicId:guid}/medical-records")]
public sealed class MedicalRecordsController(
    MedicalRecordService medicalRecordService,
    ICurrentUserService currentUser,
    IValidator<CreateMedicalRecordRequest> validator) : ControllerBase
{
    [RequirePermission(Permissions.MedicalRecordsRead)]
    [HttpGet("patients/{patientId:guid}")]
    public async Task<IActionResult> GetByPatient(Guid clinicId, Guid patientId, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        return (await medicalRecordService.GetByPatientAsync(clinicId, patientId, ct)).ToActionResult(this);
    }

    [RequirePermission(Permissions.MedicalRecordsWrite)]
    [HttpPost]
    public async Task<IActionResult> Create(Guid clinicId, [FromBody] CreateMedicalRecordRequest req, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        var validation = await validator.ValidateAsync(req, ct);
        if (!validation.IsValid) return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        return (await medicalRecordService.CreateAsync(clinicId, req, ct))
            .ToActionResult(this, r => Created($"/api/v1/clinics/{clinicId}/medical-records/{r.Id}", r));
    }
}
