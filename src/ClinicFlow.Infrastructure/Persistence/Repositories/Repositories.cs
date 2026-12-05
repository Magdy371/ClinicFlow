using ClinicFlow.Application.Interfaces;
using ClinicFlow.Domain.Entities;
using ClinicFlow.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ClinicFlow.Infrastructure.Persistence.Repositories;

public sealed class UserRepository(ClinicFlowDbContext db) : IUserRepository
{
    public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        var normalized = email.Trim().ToUpperInvariant();
        return db.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalized, ct);
    }

    public Task<User?> GetByIdWithRolesAsync(Guid userId, CancellationToken ct = default)
        => db.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

    public async Task<IReadOnlyList<string>> GetEffectivePermissionsAsync(Guid userId, CancellationToken ct = default)
    {
        var resolved = await new RbacRepository(db).ResolveUserPermissionsAsync(userId, ct);
        return resolved.EffectivePermissions;
    }

    public Task<RefreshToken?> GetRefreshTokenByHashAsync(string tokenHash, CancellationToken ct = default)
        => db.RefreshTokens.FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, ct);

    public Task<Role?> GetRoleByNameAsync(string roleName, CancellationToken ct = default)
        => db.Roles.FirstOrDefaultAsync(r => r.Name == roleName, ct);

    public Task AddUserAsync(User user, CancellationToken ct = default)
    {
        db.Users.Add(user);
        return Task.CompletedTask;
    }

    public Task AddRefreshTokenAsync(RefreshToken token, CancellationToken ct = default)
    {
        db.RefreshTokens.Add(token);
        return Task.CompletedTask;
    }
}

public sealed class PatientRepository(ClinicFlowDbContext db) : IPatientRepository
{
    public Task<Patient?> GetByIdAsync(Guid clinicId, Guid patientId, CancellationToken ct = default)
        => db.Patients
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.ClinicId == clinicId && p.Id == patientId, ct);

    public Task<bool> ExistsByMrnAsync(Guid clinicId, string mrn, CancellationToken ct = default)
    {
        var upper = mrn.Trim().ToUpperInvariant();
        return db.Patients.AnyAsync(p => p.ClinicId == clinicId && p.MedicalRecordNumber == upper, ct);
    }

    public async Task<(IReadOnlyList<Patient> Items, long TotalCount)> SearchAsync(
        Guid clinicId, string? query, int page, int pageSize, CancellationToken ct = default)
    {
        var q = db.Patients.AsNoTracking().Where(p => p.ClinicId == clinicId);

        if (!string.IsNullOrWhiteSpace(query))
        {
            var pattern = $"%{query.Trim()}%";
            // Leverages PostgreSQL GIN pg_trgm indexes on last_name / first_name + MRN index
            q = q.Where(p =>
                EF.Functions.ILike(p.LastName, pattern) ||
                EF.Functions.ILike(p.FirstName, pattern) ||
                EF.Functions.ILike(p.MedicalRecordNumber, pattern) ||
                EF.Functions.ILike(p.Phone, pattern));
        }

        var total = await q.LongCountAsync(ct);
        var items = await q
            .OrderByDescending(p => p.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToArrayAsync(ct);

        return (items, total);
    }

    public Task AddAsync(Patient patient, CancellationToken ct = default)
    {
        db.Patients.Add(patient);
        return Task.CompletedTask;
    }
}

public sealed class AppointmentRepository(ClinicFlowDbContext db) : IAppointmentRepository
{
    public Task<Appointment?> GetByIdAsync(Guid clinicId, Guid appointmentId, CancellationToken ct = default)
        => db.Appointments.FirstOrDefaultAsync(a => a.ClinicId == clinicId && a.Id == appointmentId, ct);

    public Task<Appointment?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct = default)
        => db.Appointments
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.IdempotencyKey == idempotencyKey, ct);

    public Task<bool> HasDoctorOverlapAsync(
        Guid doctorId, DateTimeOffset startUtc, DateTimeOffset endUtc, CancellationToken ct = default)
        => db.Appointments
            .AsNoTracking()
            .AnyAsync(a =>
                a.DoctorId == doctorId &&
                a.Status != AppointmentStatus.Cancelled &&
                a.Status != AppointmentStatus.NoShow &&
                a.ScheduledStartUtc < endUtc &&
                a.ScheduledEndUtc > startUtc, ct);

    public async Task<IReadOnlyList<Appointment>> GetDoctorDailyScheduleAsync(
        Guid clinicId, Guid doctorId, DateOnly date, CancellationToken ct = default)
    {
        var dayStart = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        var dayEnd = dayStart.AddDays(1);

        // Hits covering B-Tree index ix_appointments_doctor_schedule_covering
        return await db.Appointments
            .AsNoTracking()
            .Where(a =>
                a.ClinicId == clinicId &&
                a.DoctorId == doctorId &&
                a.ScheduledStartUtc >= dayStart &&
                a.ScheduledStartUtc < dayEnd)
            .OrderBy(a => a.ScheduledStartUtc)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<Appointment>> GetUpcomingAppointmentsAsync(
        DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct = default)
        => await db.Appointments.AsNoTracking()
            .Where(a => a.Status == AppointmentStatus.Scheduled
                        && a.ScheduledStartUtc >= fromUtc
                        && a.ScheduledStartUtc <= toUtc)
            .ToArrayAsync(ct);

    public async Task<IReadOnlyList<Appointment>> GetExpiringRevisionWindowsAsync(
        DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct = default)
        => await db.Appointments.AsNoTracking()
            .Where(a => a.Status == AppointmentStatus.Completed
                        && a.VisitType == VisitType.FirstVisit
                        && a.RevisionEligibleUntilUtc != null
                        && a.RevisionEligibleUntilUtc >= fromUtc
                        && a.RevisionEligibleUntilUtc <= toUtc)
            .ToArrayAsync(ct);

    public Task AddAsync(Appointment appointment, CancellationToken ct = default)
    {
        db.Appointments.Add(appointment);
        return Task.CompletedTask;
    }
}

public sealed class MedicalRecordRepository(ClinicFlowDbContext db) : IMedicalRecordRepository
{
    public async Task<IReadOnlyList<MedicalRecord>> GetByPatientAsync(
        Guid clinicId, Guid patientId, CancellationToken ct = default)
        => await db.MedicalRecords
            .AsNoTracking()
            .Where(m => m.ClinicId == clinicId && m.PatientId == patientId)
            .OrderByDescending(m => m.CreatedAtUtc)
            .ToArrayAsync(ct);

    public Task AddAsync(MedicalRecord record, CancellationToken ct = default)
    {
        db.MedicalRecords.Add(record);
        return Task.CompletedTask;
    }
}
