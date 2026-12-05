namespace ClinicFlow.Application.DTOs
{
    public sealed record PermissionDto(
        Guid Id,
        string Code,
        string Module,
        string Description,
        bool IsSystem);

    public sealed record CreatePermissionRequest(
        string Code,
        string Module,
        string Description);

    public sealed record UpdatePermissionRequest(
        string Module,
        string Description);

    public sealed record RoleDto(
        Guid Id,
        Guid? ClinicId,
        string Name,
        string Description,
        bool IsSystem,
        IReadOnlyList<string> Permissions);

    public sealed record CreateRoleRequest(
        string Name,
        string Description,
        Guid? ClinicId = null,
        IReadOnlyList<Guid>? PermissionIds = null);

    public sealed record UpdateRoleRequest(
        string Name,
        string Description);

    public sealed record AssignRolePermissionsRequest(
        IReadOnlyList<Guid> PermissionIds);

    public sealed record AssignUserRolesRequest(
        IReadOnlyList<Guid> RoleIds);

    public sealed record UpsertUserPermissionRequest(
        Guid PermissionId,
        bool IsGranted,
        string? Reason = null,
        DateTimeOffset? ExpiresAtUtc = null);

    public sealed record UserPermissionOverrideDto(
        Guid PermissionId,
        string PermissionCode,
        bool IsGranted,
        string? Reason,
        DateTimeOffset? ExpiresAtUtc);

    public sealed record UserAccessSummaryDto(
        Guid UserId,
        string Email,
        string FullName,
        IReadOnlyList<string> Roles,
        IReadOnlyList<UserPermissionOverrideDto> DirectOverrides,
        IReadOnlyList<string> EffectivePermissions);
}
