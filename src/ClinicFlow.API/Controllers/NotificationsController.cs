using System.Text.Json;
using ClinicFlow.API.Extensions;
using ClinicFlow.Application.DTOs;
using ClinicFlow.Application.Interfaces;
using ClinicFlow.Application.Services;
using ClinicFlow.Domain.Constants;
using Microsoft.AspNetCore.Mvc;

namespace ClinicFlow.API.Controllers;

[ApiController]
[Route("api/v1/clinics/{clinicId:guid}/patients/{patientId:guid}/notifications")]
public sealed class NotificationsController(
    NotificationService notificationService,
    ICurrentUserService currentUser) : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    [RequirePermission(Permissions.NotificationsRead)]
    [HttpGet]
    public async Task<IActionResult> GetNotifications(
        Guid clinicId, Guid patientId, [FromQuery] int limit = 50, CancellationToken ct = default)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        return (await notificationService.GetByPatientAsync(clinicId, patientId, limit, ct)).ToActionResult(this);
    }

    [RequirePermission(Permissions.NotificationsSend)]
    [HttpPost]
    public async Task<IActionResult> Send(
        Guid clinicId, Guid patientId, [FromBody] SendNotificationRequest req, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        return (await notificationService.SendAsync(clinicId, patientId, req, ct))
            .ToActionResult(this, n => Created($"/api/v1/clinics/{clinicId}/patients/{patientId}/notifications/{n.Id}", n));
    }

    [RequirePermission(Permissions.NotificationsRead)]
    [HttpPatch("{notificationId:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid clinicId, Guid patientId, Guid notificationId, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        return (await notificationService.MarkReadAsync(clinicId, patientId, notificationId, ct)).ToActionResult(this);
    }

    [RequirePermission(Permissions.NotificationsRead)]
    [HttpGet("stream")]
    public async Task StreamAsync(Guid clinicId, Guid patientId, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId))
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        Response.Headers.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Append("X-Accel-Buffering", "no");

        if (Request.Headers.TryGetValue("Last-Event-ID", out var lastIdRaw) &&
            long.TryParse(lastIdRaw.ToString(), out var lastUnixMs))
        {
            var missed = await notificationService.GetMissedSinceAsync(
                clinicId, patientId, DateTimeOffset.FromUnixTimeMilliseconds(lastUnixMs), ct);
            foreach (var evt in missed)
                await WriteSseEventAsync(evt, ct);
        }

        await Response.WriteAsync("event: connected\ndata: {\"status\":\"subscribed\"}\n\n", ct);
        await Response.Body.FlushAsync(ct);

        await foreach (var evt in notificationService.SubscribeAsync(clinicId, patientId, ct))
        {
            await WriteSseEventAsync(evt, ct);
        }
    }

    private async Task WriteSseEventAsync(NotificationEventDto evt, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(evt, JsonOpts);
        await Response.WriteAsync($"id: {evt.SentAtUtc.ToUnixTimeMilliseconds()}\n", ct);
        await Response.WriteAsync($"event: {evt.Type}\n", ct);
        await Response.WriteAsync($"data: {json}\n\n", ct);
        await Response.Body.FlushAsync(ct);
    }
}
