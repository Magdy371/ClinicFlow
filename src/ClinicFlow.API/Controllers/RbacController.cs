using ClinicFlow.API.Extensions;
using ClinicFlow.Application.DTOs;
using ClinicFlow.Application.Services;
using ClinicFlow.Domain.Constants;
using Microsoft.AspNetCore.Mvc;

namespace ClinicFlow.API.Controllers;

[ApiController]
[Route("api/v1/rbac")]
public sealed class RbacController(RbacService rbacService) : ControllerBase
{
    [RequirePermission(Permissions.PermissionsRead)]
    [HttpGet("permissions")]
    public async Task<IActionResult> GetPermissions([FromQuery] string? module = null, CancellationToken ct = default)
        => (await rbacService.GetPermissionsAsync(module, ct)).ToActionResult(this);

    [RequirePermission(Permissions.PermissionsWrite)]
    [HttpPost("permissions")]
    public async Task<IActionResult> CreatePermission([FromBody] CreatePermissionRequest req, CancellationToken ct)
        => (await rbacService.CreatePermissionAsync(req, ct))
            .ToActionResult(this, p => Created($"/api/v1/rbac/permissions/{p.Id}", p));

    [RequirePermission(Permissions.PermissionsWrite)]
    [HttpPut("permissions/{permissionId:guid}")]
    public async Task<IActionResult> UpdatePermission(Guid permissionId, [FromBody] UpdatePermissionRequest req, CancellationToken ct)
        => (await rbacService.UpdatePermissionAsync(permissionId, req, ct)).ToActionResult(this);

    [RequirePermission(Permissions.RolesRead)]
    [HttpGet("roles")]
    public async Task<IActionResult> GetRoles(CancellationToken ct)
        => (await rbacService.GetRolesAsync(ct)).ToActionResult(this);

    [RequirePermission(Permissions.RolesRead)]
    [HttpGet("roles/{roleId:guid}")]
    public async Task<IActionResult> GetRoleById(Guid roleId, CancellationToken ct)
        => (await rbacService.GetRoleByIdAsync(roleId, ct)).ToActionResult(this);

    [RequirePermission(Permissions.RolesWrite)]
    [HttpPost("roles")]
    public async Task<IActionResult> CreateRole([FromBody] CreateRoleRequest req, CancellationToken ct)
        => (await rbacService.CreateRoleAsync(req, ct))
            .ToActionResult(this, r => Created($"/api/v1/rbac/roles/{r.Id}", r));

    [RequirePermission(Permissions.RolesWrite)]
    [HttpPut("roles/{roleId:guid}")]
    public async Task<IActionResult> UpdateRole(Guid roleId, [FromBody] UpdateRoleRequest req, CancellationToken ct)
        => (await rbacService.UpdateRoleAsync(roleId, req, ct)).ToActionResult(this);

    [RequirePermission(Permissions.RolesDelete)]
    [HttpDelete("roles/{roleId:guid}")]
    public async Task<IActionResult> DeleteRole(Guid roleId, CancellationToken ct)
        => (await rbacService.DeleteRoleAsync(roleId, ct)).ToActionResult(this);

    [RequirePermission(Permissions.RbacAssign)]
    [HttpPut("roles/{roleId:guid}/permissions")]
    public async Task<IActionResult> ReplaceRolePermissions(Guid roleId, [FromBody] AssignRolePermissionsRequest req, CancellationToken ct)
        => (await rbacService.ReplaceRolePermissionsAsync(roleId, req, ct)).ToActionResult(this);

    [RequirePermission(Permissions.RbacAssign)]
    [HttpPost("roles/{roleId:guid}/permissions/{permissionId:guid}")]
    public async Task<IActionResult> AddPermissionToRole(Guid roleId, Guid permissionId, CancellationToken ct)
        => (await rbacService.AddPermissionToRoleAsync(roleId, permissionId, ct)).ToActionResult(this);

    [RequirePermission(Permissions.RbacAssign)]
    [HttpDelete("roles/{roleId:guid}/permissions/{permissionId:guid}")]
    public async Task<IActionResult> RemovePermissionFromRole(Guid roleId, Guid permissionId, CancellationToken ct)
        => (await rbacService.RemovePermissionFromRoleAsync(roleId, permissionId, ct)).ToActionResult(this);

    [RequirePermission(Permissions.UsersManage)]
    [HttpGet("users/{userId:guid}/access")]
    public async Task<IActionResult> GetUserAccess(Guid userId, CancellationToken ct)
        => (await rbacService.GetUserAccessAsync(userId, ct)).ToActionResult(this);

    [RequirePermission(Permissions.RbacAssign)]
    [HttpPut("users/{userId:guid}/roles")]
    public async Task<IActionResult> AssignUserRoles(Guid userId, [FromBody] AssignUserRolesRequest req, CancellationToken ct)
        => (await rbacService.AssignUserRolesAsync(userId, req, ct)).ToActionResult(this);

    [RequirePermission(Permissions.RbacAssign)]
    [HttpPut("users/{userId:guid}/permissions")]
    public async Task<IActionResult> UpsertUserPermission(Guid userId, [FromBody] UpsertUserPermissionRequest req, CancellationToken ct)
        => (await rbacService.UpsertUserPermissionAsync(userId, req, ct)).ToActionResult(this);

    [RequirePermission(Permissions.RbacAssign)]
    [HttpDelete("users/{userId:guid}/permissions/{permissionId:guid}")]
    public async Task<IActionResult> RemoveUserPermissionOverride(Guid userId, Guid permissionId, CancellationToken ct)
        => (await rbacService.RemoveUserPermissionOverrideAsync(userId, permissionId, ct)).ToActionResult(this);
}
