using ClinicFlow.Application.Interfaces;
using ClinicFlow.Domain.Entities;
using ClinicFlow.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicFlow.Infrastructure.Persistence.Repositories;

public sealed class DoctorRepository(ClinicFlowDbContext db) : IDoctorRepository
{
    public Task<DoctorProfile?> GetByIdAsync(Guid clinicId, Guid doctorId, CancellationToken ct = default)
        => db.DoctorProfiles.AsNoTracking()
            .FirstOrDefaultAsync(d => d.ClinicId == clinicId && d.Id == doctorId, ct);
}

public sealed class PrescriptionRepository(ClinicFlowDbContext db) : IPrescriptionRepository
{
    public Task<Prescription?> GetByIdAsync(Guid clinicId, Guid prescriptionId, CancellationToken ct = default)
        => db.Prescriptions.FirstOrDefaultAsync(p => p.ClinicId == clinicId && p.Id == prescriptionId, ct);

    public async Task<IReadOnlyList<Prescription>> GetByPatientAsync(Guid clinicId, Guid patientId, CancellationToken ct = default)
        => await db.Prescriptions.AsNoTracking()
            .Where(p => p.ClinicId == clinicId && p.PatientId == patientId)
            .OrderByDescending(p => p.IssuedAtUtc)
            .ToArrayAsync(ct);

    public Task AddAsync(Prescription prescription, CancellationToken ct = default)
    {
        db.Prescriptions.Add(prescription);
        return Task.CompletedTask;
    }
}

public sealed class MedicalAttachmentRepository(ClinicFlowDbContext db) : IMedicalAttachmentRepository
{
    public Task<MedicalAttachment?> GetByIdAsync(Guid clinicId, Guid attachmentId, CancellationToken ct = default)
        => db.MedicalAttachments.FirstOrDefaultAsync(a => a.ClinicId == clinicId && a.Id == attachmentId, ct);

    public async Task<IReadOnlyList<MedicalAttachment>> GetByPatientAsync(Guid clinicId, Guid patientId, CancellationToken ct = default)
        => await db.MedicalAttachments.AsNoTracking()
            .Where(a => a.ClinicId == clinicId && a.PatientId == patientId)
            .OrderByDescending(a => a.CreatedAtUtc)
            .ToArrayAsync(ct);

    public Task AddAsync(MedicalAttachment attachment, CancellationToken ct = default)
    {
        db.MedicalAttachments.Add(attachment);
        return Task.CompletedTask;
    }
}

public sealed class BillingRepository(ClinicFlowDbContext db) : IBillingRepository
{
    public Task<Invoice?> GetInvoiceByIdAsync(Guid clinicId, Guid invoiceId, CancellationToken ct = default)
        => db.Invoices.FirstOrDefaultAsync(i => i.ClinicId == clinicId && i.Id == invoiceId, ct);

    public async Task<IReadOnlyList<Invoice>> GetInvoicesByPatientAsync(Guid clinicId, Guid patientId, CancellationToken ct = default)
        => await db.Invoices.AsNoTracking()
            .Where(i => i.ClinicId == clinicId && i.PatientId == patientId)
            .OrderByDescending(i => i.IssuedAtUtc)
            .ToArrayAsync(ct);

    public Task<Payment?> GetPaymentByIdAsync(Guid clinicId, Guid paymentId, CancellationToken ct = default)
        => db.Payments.FirstOrDefaultAsync(p => p.ClinicId == clinicId && p.Id == paymentId, ct);

    public Task<Payment?> GetPaymentByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct = default)
        => db.Payments.AsNoTracking().FirstOrDefaultAsync(p => p.IdempotencyKey == idempotencyKey, ct);

    public async Task<decimal> GetDailyRevenueAsync(Guid clinicId, DateOnly date, CancellationToken ct = default)
    {
        var start = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var end = start.AddDays(1);
        return await db.Payments.AsNoTracking()
            .Where(p => p.ClinicId == clinicId && p.Status == PaymentStatus.Completed && p.PaidAtUtc >= start && p.PaidAtUtc < end)
            .SumAsync(p => (decimal?)p.Amount, ct) ?? 0m;
    }

    public Task AddInvoiceAsync(Invoice invoice, CancellationToken ct = default)
    {
        db.Invoices.Add(invoice);
        return Task.CompletedTask;
    }

    public Task AddPaymentAsync(Payment payment, CancellationToken ct = default)
    {
        db.Payments.Add(payment);
        return Task.CompletedTask;
    }
}

public sealed class NotificationRepository(ClinicFlowDbContext db) : INotificationRepository
{
    public Task<PatientNotification?> GetByIdAsync(Guid clinicId, Guid patientId, Guid notificationId, CancellationToken ct = default)
        => db.PatientNotifications.FirstOrDefaultAsync(n => n.ClinicId == clinicId && n.PatientId == patientId && n.Id == notificationId, ct);

    public async Task<IReadOnlyList<PatientNotification>> GetByPatientAsync(Guid clinicId, Guid patientId, int limit = 50, CancellationToken ct = default)
        => await db.PatientNotifications.AsNoTracking()
            .Where(n => n.ClinicId == clinicId && n.PatientId == patientId)
            .OrderByDescending(n => n.SentAtUtc)
            .Take(Math.Clamp(limit, 1, 200))
            .ToArrayAsync(ct);

    public async Task<IReadOnlyList<PatientNotification>> GetSinceAsync(Guid clinicId, Guid patientId, DateTimeOffset afterUtc, CancellationToken ct = default)
        => await db.PatientNotifications.AsNoTracking()
            .Where(n => n.ClinicId == clinicId && n.PatientId == patientId && n.SentAtUtc > afterUtc)
            .OrderBy(n => n.SentAtUtc)
            .Take(100)
            .ToArrayAsync(ct);

    public Task<bool> ExistsForAppointmentAndTypeAsync(Guid appointmentId, NotificationType type, CancellationToken ct = default)
        => db.PatientNotifications.AnyAsync(n => n.AppointmentId == appointmentId && n.Type == type, ct);

    public Task AddAsync(PatientNotification notification, CancellationToken ct = default)
    {
        db.PatientNotifications.Add(notification);
        return Task.CompletedTask;
    }
}

public sealed class ParallelPatientHistoryQueryService(IServiceScopeFactory scopeFactory) : IPatientHistoryQueryService
{
    public async Task<PatientHistorySnapshot> LoadParallelSnapshotAsync(Guid clinicId, Guid patientId, CancellationToken ct = default)
    {
        var patientTask = RunScopedAsync(db =>
            db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.ClinicId == clinicId && p.Id == patientId, ct));

        var apptTask = RunScopedAsync(async db => (IReadOnlyList<Appointment>)await db.Appointments.AsNoTracking()
            .Where(a => a.ClinicId == clinicId && a.PatientId == patientId)
            .OrderByDescending(a => a.ScheduledStartUtc).Take(100).ToArrayAsync(ct));

        var emrTask = RunScopedAsync(async db => (IReadOnlyList<MedicalRecord>)await db.MedicalRecords.AsNoTracking()
            .Where(m => m.ClinicId == clinicId && m.PatientId == patientId)
            .OrderByDescending(m => m.CreatedAtUtc).Take(100).ToArrayAsync(ct));

        var rxTask = RunScopedAsync(async db => (IReadOnlyList<Prescription>)await db.Prescriptions.AsNoTracking()
            .Where(p => p.ClinicId == clinicId && p.PatientId == patientId)
            .OrderByDescending(p => p.IssuedAtUtc).Take(100).ToArrayAsync(ct));

        var imgTask = RunScopedAsync(async db => (IReadOnlyList<MedicalAttachment>)await db.MedicalAttachments.AsNoTracking()
            .Where(a => a.ClinicId == clinicId && a.PatientId == patientId)
            .OrderByDescending(a => a.CreatedAtUtc).Take(100).ToArrayAsync(ct));

        var invTask = RunScopedAsync(async db => (IReadOnlyList<Invoice>)await db.Invoices.AsNoTracking()
            .Where(i => i.ClinicId == clinicId && i.PatientId == patientId)
            .OrderByDescending(i => i.IssuedAtUtc).Take(100).ToArrayAsync(ct));

        await Task.WhenAll(patientTask, apptTask, emrTask, rxTask, imgTask, invTask);

        return new PatientHistorySnapshot(
            await patientTask,
            await apptTask,
            await emrTask,
            await rxTask,
            await imgTask,
            await invTask);
    }

    private async Task<T> RunScopedAsync<T>(Func<ClinicFlowDbContext, Task<T>> query)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicFlowDbContext>();
        return await query(db);
    }
}
