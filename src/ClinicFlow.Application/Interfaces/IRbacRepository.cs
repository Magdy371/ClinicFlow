using ClinicFlow.Domain.Entities;

namespace ClinicFlow.Application.Interfaces
{
    public sealed record UserPermissionResolution(
        IReadOnlyList<Guid> RoleIds,
        IReadOnlyList<string> EffectivePermissions);

    public interface IRbacRepository
    {
        // Permissions
        Task<IReadOnlyList<Permission>> GetPermissionsAsync(string? module, CancellationToken ct = default);
        Task<Permission?> GetPermissionByIdAsync(Guid id, CancellationToken ct = default);
        Task<Permission?> GetPermissionByCodeAsync(string code, CancellationToken ct = default);
        Task<IReadOnlyList<Permission>> GetPermissionsByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default);
        Task AddPermissionAsync(Permission permission, CancellationToken ct = default);

        // Roles
        Task<IReadOnlyList<Role>> GetRolesWithPermissionsAsync(CancellationToken ct = default);
        Task<Role?> GetRoleWithPermissionsAsync(Guid roleId, CancellationToken ct = default);
        Task<Role?> GetRoleByNameAsync(string name, CancellationToken ct = default);
        Task AddRoleAsync(Role role, CancellationToken ct = default);

        // Users & Effective Resolution
        Task<User?> GetUserWithAccessAsync(Guid userId, CancellationToken ct = default);
        Task<UserPermissionResolution> ResolveUserPermissionsAsync(Guid userId, CancellationToken ct = default);
    }
}
