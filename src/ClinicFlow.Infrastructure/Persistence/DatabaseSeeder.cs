using ClinicFlow.Application.Interfaces;
using ClinicFlow.Domain.Constants;
using ClinicFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClinicFlow.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(ClinicFlowDbContext db, IPasswordHasher hasher, CancellationToken ct = default)
    {
        // 1. Seed RBAC roles and default permission matrix
        foreach (var (roleName, perms) in SystemRoles.DefaultRolePermissions)
        {
            var role = await db.Roles
                .Include(r => r.RolePermissions)
                .FirstOrDefaultAsync(r => r.Name == roleName, ct);

            if (role is null)
            {
                role = new Role(roleName, $"System role: {roleName}");
                db.Roles.Add(role);
            }

            var existing = role.RolePermissions.Select(p => p.Permission).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var perm in perms.Where(p => !existing.Contains(p)))
                role.RolePermissions.Add(new RolePermission { Role = role, Permission = perm });
        }

        await db.SaveChangesAsync(ct);

        // 2. Seed default clinic & department for local development
        var clinic = await db.Clinics.FirstOrDefaultAsync(c => c.Code == "MAIN-01", ct);
        if (clinic is null)
        {
            clinic = new Clinic("MAIN-01", "ClinicFlow Downtown Medical Center", "100 Health Ave", "UTC", "+1-555-0100");
            db.Clinics.Add(clinic);
            db.Departments.Add(new Department(clinic.Id, "GEN", "General Medicine"));
            db.Departments.Add(new Department(clinic.Id, "CARD", "Cardiology"));
            await db.SaveChangesAsync(ct);
        }

        // 3. Seed default SuperAdmin if no users exist (dev bootstrap only)
        if (!await db.Users.AnyAsync(ct))
        {
            var adminRole = await db.Roles.SingleAsync(r => r.Name == SystemRoles.SuperAdmin, ct);
            var admin = new User(clinic.Id, "admin@clinicflow.local", "ClinicFlow SuperAdmin", hasher.Hash("ChangeMe!12345"));
            admin.UserRoles.Add(new UserRole { User = admin, RoleId = adminRole.Id });
            db.Users.Add(admin);
            await db.SaveChangesAsync(ct);
        }
    }
}
