using ClinicFlow.API.Extensions;
using ClinicFlow.Application.DTOs;
using ClinicFlow.Application.Interfaces;
using ClinicFlow.Application.Services;
using ClinicFlow.Domain.Constants;
using Microsoft.AspNetCore.Mvc;

namespace ClinicFlow.API.Controllers;

[ApiController]
[Route("api/v1/clinics/{clinicId:guid}/prescriptions")]
public sealed class PrescriptionsController(
    PrescriptionService prescriptionService,
    ICurrentUserService currentUser) : ControllerBase
{
    [RequirePermission(Permissions.PrescriptionsRead)]
    [HttpGet("patients/{patientId:guid}")]
    public async Task<IActionResult> GetByPatient(Guid clinicId, Guid patientId, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        return (await prescriptionService.GetByPatientAsync(clinicId, patientId, ct)).ToActionResult(this);
    }

    [RequirePermission(Permissions.PrescriptionsIssue)]
    [HttpPost]
    public async Task<IActionResult> Issue(Guid clinicId, [FromBody] IssuePrescriptionRequest req, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        return (await prescriptionService.IssueAsync(clinicId, req, ct))
            .ToActionResult(this, rx => Created($"/api/v1/clinics/{clinicId}/prescriptions/{rx.Id}", rx));
    }

    [RequirePermission(Permissions.PrescriptionsIssue)]
    [HttpPatch("{prescriptionId:guid}/status")]
    public async Task<IActionResult> UpdateStatus(
        Guid clinicId, Guid prescriptionId, [FromBody] UpdatePrescriptionStatusRequest req, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        return (await prescriptionService.UpdateStatusAsync(clinicId, prescriptionId, req, ct)).ToActionResult(this);
    }
}
