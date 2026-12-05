using ClinicFlow.API.Extensions;
using ClinicFlow.Application.DTOs;
using ClinicFlow.Application.Interfaces;
using ClinicFlow.Application.Services;
using ClinicFlow.Domain.Constants;
using ClinicFlow.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace ClinicFlow.API.Controllers;

[ApiController]
[Route("api/v1/clinics/{clinicId:guid}/imaging")]
public sealed class ImagingController(
    ImagingService imagingService,
    ICurrentUserService currentUser) : ControllerBase
{
    [RequirePermission(Permissions.ImagingRead)]
    [HttpGet("patients/{patientId:guid}")]
    public async Task<IActionResult> GetByPatient(Guid clinicId, Guid patientId, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        return (await imagingService.GetByPatientAsync(clinicId, patientId, ct)).ToActionResult(this);
    }

    [RequirePermission(Permissions.ImagingUpload)]
    [HttpPost("patients/{patientId:guid}")]
    [RequestSizeLimit(50 * 1024 * 1024)]
    public async Task<IActionResult> Upload(
        Guid clinicId,
        Guid patientId,
        IFormFile file,
        [FromForm] ImagingModality modality = ImagingModality.XRay,
        [FromForm] Guid? medicalRecordId = null,
        [FromForm] string? bodyPart = null,
        [FromForm] string? radiologistNotes = null,
        CancellationToken ct = default)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        if (file is null || file.Length == 0) return BadRequest(new { message = "Image file is required." });

        await using var stream = file.OpenReadStream();
        return (await imagingService.UploadAsync(
            clinicId, patientId, medicalRecordId, currentUser.UserId ?? Guid.Empty,
            modality, bodyPart, file.FileName, file.ContentType, file.Length, stream, radiologistNotes, ct))
            .ToActionResult(this, a => Created($"/api/v1/clinics/{clinicId}/imaging/{a.Id}/download", a));
    }

    [RequirePermission(Permissions.ImagingRead)]
    [HttpGet("{attachmentId:guid}/download")]
    public async Task<IActionResult> Download(Guid clinicId, Guid attachmentId, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        var result = await imagingService.DownloadAsync(clinicId, attachmentId, ct);
        return result.Match<IActionResult>(
            ok => File(ok.Stream, ok.ContentType, ok.FileName),
            err => Problem(statusCode: err.StatusCode, title: err.Code, detail: err.Message));
    }

    [RequirePermission(Permissions.ImagingUpload)]
    [HttpPatch("{attachmentId:guid}/notes")]
    public async Task<IActionResult> UpdateNotes(
        Guid clinicId, Guid attachmentId, [FromBody] UpdateAttachmentNotesRequest req, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        return (await imagingService.UpdateNotesAsync(clinicId, attachmentId, req, ct)).ToActionResult(this);
    }
}
