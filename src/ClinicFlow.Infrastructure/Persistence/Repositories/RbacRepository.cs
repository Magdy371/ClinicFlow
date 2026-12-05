using ClinicFlow.Application.Interfaces;
using ClinicFlow.Domain.Constants;
using ClinicFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClinicFlow.Infrastructure.Persistence.Repositories;

public sealed class RbacRepository(ClinicFlowDbContext db) : IRbacRepository
{
    public async Task<IReadOnlyList<Permission>> GetPermissionsAsync(string? module, CancellationToken ct = default)
    {
        var q = db.Permissions.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(module))
            q = q.Where(p => EF.Functions.ILike(p.Module, module.Trim()));

        return await q.OrderBy(p => p.Module).ThenBy(p => p.Code).ToArrayAsync(ct);
    }

    public Task<Permission?> GetPermissionByIdAsync(Guid id, CancellationToken ct = default)
        => db.Permissions.FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<Permission?> GetPermissionByCodeAsync(string code, CancellationToken ct = default)
    {
        var lower = code.Trim().ToLowerInvariant();
        return db.Permissions.FirstOrDefaultAsync(p => p.Code == lower, ct);
    }

    public async Task<IReadOnlyList<Permission>> GetPermissionsByIdsAsync(
        IEnumerable<Guid> ids, CancellationToken ct = default)
    {
        var idList = ids.ToArray();
        return await db.Permissions.Where(p => idList.Contains(p.Id)).ToArrayAsync(ct);
    }

    public Task AddPermissionAsync(Permission permission, CancellationToken ct = default)
    {
        db.Permissions.Add(permission);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<Role>> GetRolesWithPermissionsAsync(CancellationToken ct = default)
        => await db.Roles
            .AsNoTracking()
            .Include(r => r.RolePermissions)
            .ThenInclude(rp => rp.Permission)
            .OrderBy(r => r.Name)
            .ToArrayAsync(ct);

    public Task<Role?> GetRoleWithPermissionsAsync(Guid roleId, CancellationToken ct = default)
        => db.Roles
            .Include(r => r.RolePermissions)
            .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(r => r.Id == roleId, ct);

    public Task<Role?> GetRoleByNameAsync(string name, CancellationToken ct = default)
    {
        var normalized = name.Trim().ToUpperInvariant();
        return db.Roles
            .Include(r => r.RolePermissions)
            .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(r => r.NormalizedName == normalized, ct);
    }

    public Task AddRoleAsync(Role role, CancellationToken ct = default)
    {
        db.Roles.Add(role);
        return Task.CompletedTask;
    }

    public Task<User?> GetUserWithAccessAsync(Guid userId, CancellationToken ct = default)
        => db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Include(u => u.UserPermissions).ThenInclude(up => up.Permission)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

    public async Task<UserPermissionResolution> ResolveUserPermissionsAsync(
        Guid userId, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;

        var roles = await db.UserRoles
            .AsNoTracking()
            .Where(ur => ur.UserId == userId)
            .Select(ur => new { ur.RoleId, ur.Role.Name })
            .ToArrayAsync(ct);

        var roleIds = roles.Select(r => r.RoleId).ToArray();

        // MasterAdmin always holds every active permission in the catalog
        if (roles.Any(r => r.Name.Equals(SystemRoles.MasterAdmin, StringComparison.OrdinalIgnoreCase)))
        {
            var allCodes = await db.Permissions
                .AsNoTracking()
                .Select(p => p.Code)
                .OrderBy(c => c)
                .ToArrayAsync(ct);

            return new UserPermissionResolution(roleIds, allCodes);
        }

        var rolePerms = await db.RolePermissions
            .AsNoTracking()
            .Where(rp => roleIds.Contains(rp.RoleId))
            .Select(rp => rp.Permission.Code)
            .ToArrayAsync(ct);

        var directOverrides = await db.UserPermissions
            .AsNoTracking()
            .Where(up => up.UserId == userId && (up.ExpiresAtUtc == null || up.ExpiresAtUtc > now))
            .Select(up => new { up.Permission.Code, up.IsGranted })
            .ToArrayAsync(ct);

        var effective = new HashSet<string>(rolePerms, StringComparer.OrdinalIgnoreCase);

        foreach (var grant in directOverrides.Where(o => o.IsGranted))
            effective.Add(grant.Code);

        foreach (var deny in directOverrides.Where(o => !o.IsGranted))
            effective.Remove(deny.Code);

        return new UserPermissionResolution(roleIds, effective.OrderBy(c => c).ToArray());
    }
}
