using ClinicFlow.Application.Interfaces;
using ClinicFlow.Domain.Constants;
using ClinicFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClinicFlow.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(ClinicFlowDbContext db, IPasswordHasher hasher, CancellationToken ct = default)
    {
        // 1. Seed canonical Permission catalog into 'permissions' table
        var existingPerms = await db.Permissions.ToDictionaryAsync(p => p.Code, StringComparer.OrdinalIgnoreCase, ct);
        foreach (var item in Permissions.SeedCatalog)
        {
            if (!existingPerms.TryGetValue(item.Code, out var perm))
            {
                perm = new Permission(item.Code, item.Module, item.Description, isSystem: true);
                db.Permissions.Add(perm);
                existingPerms[item.Code] = perm;
            }
        }
        await db.SaveChangesAsync(ct);

        // 2. Seed system roles (including MasterAdmin) and 'role_permissions' join table
        foreach (var (roleName, permCodes) in SystemRoles.DefaultRolePermissions)
        {
            var normalized = roleName.ToUpperInvariant();
            var role = await db.Roles
                .Include(r => r.RolePermissions)
                .FirstOrDefaultAsync(r => r.NormalizedName == normalized, ct);

            if (role is null)
            {
                role = new Role(roleName, $"System role: {roleName}", isSystem: true);
                db.Roles.Add(role);
            }

            var linkedIds = role.RolePermissions.Select(rp => rp.PermissionId).ToHashSet();
            foreach (var code in permCodes)
            {
                if (existingPerms.TryGetValue(code, out var perm) && !linkedIds.Contains(perm.Id))
                {
                    role.RolePermissions.Add(new RolePermission
                    {
                        Role = role,
                        PermissionId = perm.Id,
                        AssignedBy = "seeder"
                    });
                }
            }
        }
        await db.SaveChangesAsync(ct);

        // 3. Seed default clinic & departments
        var clinic = await db.Clinics.FirstOrDefaultAsync(c => c.Code == "MAIN-01", ct);
        if (clinic is null)
        {
            clinic = new Clinic("MAIN-01", "ClinicFlow Downtown Medical Center", "100 Health Ave", "UTC", "+1-555-0100");
            db.Clinics.Add(clinic);
            db.Departments.Add(new Department(clinic.Id, "GEN", "General Medicine"));
            db.Departments.Add(new Department(clinic.Id, "CARD", "Cardiology"));
            await db.SaveChangesAsync(ct);
        }

        // 4. Seed bootstrap MasterAdmin user
        if (!await db.Users.AnyAsync(ct))
        {
            var masterRole = await db.Roles.SingleAsync(r => r.NormalizedName == SystemRoles.MasterAdmin.ToUpperInvariant(), ct);
            var masterAdmin = new User(clinic.Id, "admin@clinicflow.local", "ClinicFlow MasterAdmin", hasher.Hash("ChangeMe!12345"));
            masterAdmin.UserRoles.Add(new UserRole { User = masterAdmin, RoleId = masterRole.Id, AssignedBy = "seeder" });
            db.Users.Add(masterAdmin);
            await db.SaveChangesAsync(ct);
        }
    }
}
