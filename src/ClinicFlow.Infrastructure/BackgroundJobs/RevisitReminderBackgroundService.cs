using ClinicFlow.Application.DTOs;
using ClinicFlow.Application.Interfaces;
using ClinicFlow.Application.Services;
using ClinicFlow.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ClinicFlow.Infrastructure.BackgroundJobs;

public sealed class RevisitReminderBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<RevisitReminderBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await ProcessRemindersAsync(stoppingToken);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                logger.LogError(ex, "RevisitReminderBackgroundService cycle failed.");
            }
        }
    }

    private async Task ProcessRemindersAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var appointments = scope.ServiceProvider.GetRequiredService<IAppointmentRepository>();
        var now = DateTimeOffset.UtcNow;

        var upcoming = await appointments.GetUpcomingAppointmentsAsync(now, now.AddHours(24), ct);
        var expiringRevisions = await appointments.GetExpiringRevisionWindowsAsync(now, now.AddHours(48), ct);

        await Parallel.ForEachAsync(upcoming, new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = ct }, async (appt, token) =>
        {
            using var itemScope = scopeFactory.CreateScope();
            var notifRepo = itemScope.ServiceProvider.GetRequiredService<INotificationRepository>();
            if (await notifRepo.ExistsForAppointmentAndTypeAsync(appt.Id, NotificationType.AppointmentReminder, token))
                return;

            var notifSvc = itemScope.ServiceProvider.GetRequiredService<NotificationService>();
            await notifSvc.SendAsync(appt.ClinicId, appt.PatientId, new SendNotificationRequest(
                NotificationType.AppointmentReminder,
                "Upcoming Appointment Reminder",
                $"Reminder: You have an appointment scheduled for {appt.ScheduledStartUtc:yyyy-MM-dd HH:mm} UTC.",
                appt.Id), token);
        });

        await Parallel.ForEachAsync(expiringRevisions, new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = ct }, async (appt, token) =>
        {
            using var itemScope = scopeFactory.CreateScope();
            var notifRepo = itemScope.ServiceProvider.GetRequiredService<INotificationRepository>();
            if (await notifRepo.ExistsForAppointmentAndTypeAsync(appt.Id, NotificationType.RevisionWindowExpiring, token))
                return;

            var notifSvc = itemScope.ServiceProvider.GetRequiredService<NotificationService>();
            await notifSvc.SendAsync(appt.ClinicId, appt.PatientId, new SendNotificationRequest(
                NotificationType.RevisionWindowExpiring,
                "Revision Window Expiring Soon",
                $"Your follow-up revision eligibility expires on {appt.RevisionEligibleUntilUtc:yyyy-MM-dd}. Book your revisit before it expires.",
                appt.Id), token);
        });
    }
}
