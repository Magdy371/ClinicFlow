using ClinicFlow.Application.Common;
using ClinicFlow.Application.DTOs;
using ClinicFlow.Application.Interfaces;
using ClinicFlow.Domain.Constants;
using ClinicFlow.Domain.Entities;

namespace ClinicFlow.Application.Services
{
    public sealed class RbacService(
        IRbacRepository rbac,
        ICurrentUserService currentUser,
        ICacheService cache,
        IUnitOfWork unitOfWork)
    {
        // ------------------------------------------------------------------------
        // Permissions
        // ------------------------------------------------------------------------
        public async Task<Result<IReadOnlyList<PermissionDto>>> GetPermissionsAsync(
            string? module = null, CancellationToken ct = default)
        {
            IReadOnlyList<Permission> items = await rbac.GetPermissionsAsync(module, ct);
            return Result<IReadOnlyList<PermissionDto>>.Success(
                items.Select(p => new PermissionDto(p.Id, p.Code, p.Module, p.Description, p.IsSystem)).ToArray());
        }

        public async Task<Result<PermissionDto>> CreatePermissionAsync(
            CreatePermissionRequest req, CancellationToken ct = default)
        {
            Permission? existing = await rbac.GetPermissionByCodeAsync(req.Code, ct);
            if (existing is not null)
            {
                return Result<PermissionDto>.Conflict("PERMISSION_EXISTS", $"Permission '{req.Code}' already exists.");
            }

            var perm = new Permission(req.Code, req.Module, req.Description, isSystem: false);
            await rbac.AddPermissionAsync(perm, ct);

            // Automatically grant any newly created dynamic permission to MasterAdmin
            Role? masterAdmin = await rbac.GetRoleByNameAsync(SystemRoles.MasterAdmin, ct);
            if (masterAdmin is not null)
            {
                masterAdmin.RolePermissions.Add(new RolePermission
                {
                    RoleId = masterAdmin.Id,
                    Permission = perm,
                    AssignedBy = currentUser.Email
                });
            }

            await unitOfWork.SaveChangesAsync(ct);
            await cache.RemoveByTagAsync(CacheKeys.AllRbacTag, ct);

            return Result<PermissionDto>.Success(new PermissionDto(perm.Id, perm.Code, perm.Module, perm.Description, perm.IsSystem));
        }

        public async Task<Result<PermissionDto>> UpdatePermissionAsync(
            Guid permissionId, UpdatePermissionRequest req, CancellationToken ct = default)
        {
            Permission? perm = await rbac.GetPermissionByIdAsync(permissionId, ct);
            if (perm is null)
            {
                return Result<PermissionDto>.NotFound($"Permission '{permissionId}' was not found.");
            }

            perm.Update(req.Module, req.Description);
            await unitOfWork.SaveChangesAsync(ct);

            return Result<PermissionDto>.Success(new PermissionDto(perm.Id, perm.Code, perm.Module, perm.Description, perm.IsSystem));
        }

        // ------------------------------------------------------------------------
        // Roles & Role-Permission Assignments
        // ------------------------------------------------------------------------
        public async Task<Result<IReadOnlyList<RoleDto>>> GetRolesAsync(CancellationToken ct = default)
        {
            IReadOnlyList<Role> roles = await rbac.GetRolesWithPermissionsAsync(ct);
            return Result<IReadOnlyList<RoleDto>>.Success(roles.Select(MapRole).ToArray());
        }

        public async Task<Result<RoleDto>> GetRoleByIdAsync(Guid roleId, CancellationToken ct = default)
        {
            Role? role = await rbac.GetRoleWithPermissionsAsync(roleId, ct);
            return role is null
                ? Result<RoleDto>.NotFound($"Role '{roleId}' was not found.")
                : Result<RoleDto>.Success(MapRole(role));
        }

        public async Task<Result<RoleDto>> CreateRoleAsync(CreateRoleRequest req, CancellationToken ct = default)
        {
            if (await rbac.GetRoleByNameAsync(req.Name, ct) is not null)
            {
                return Result<RoleDto>.Conflict("ROLE_EXISTS", $"Role '{req.Name}' already exists.");
            }

            var role = new Role(req.Name, req.Description, isSystem: false, clinicId: req.ClinicId);

            if (req.PermissionIds is { Count: > 0 })
            {
                IReadOnlyList<Permission> perms = await rbac.GetPermissionsByIdsAsync(req.PermissionIds.Distinct(), ct);
                foreach (Permission p in perms)
                {
                    role.RolePermissions.Add(new RolePermission
                    {
                        Role = role,
                        PermissionId = p.Id,
                        Permission = p,
                        AssignedBy = currentUser.Email
                    });
                }
            }

            await rbac.AddRoleAsync(role, ct);
            await unitOfWork.SaveChangesAsync(ct);

            return Result<RoleDto>.Success(MapRole(role));
        }

        public async Task<Result<RoleDto>> UpdateRoleAsync(Guid roleId, UpdateRoleRequest req, CancellationToken ct = default)
        {
            Role? role = await rbac.GetRoleWithPermissionsAsync(roleId, ct);
            if (role is null)
            {
                return Result<RoleDto>.NotFound($"Role '{roleId}' was not found.");
            }

            role.Update(req.Name, req.Description);
            await unitOfWork.SaveChangesAsync(ct);
            await cache.RemoveByTagAsync(CacheKeys.AllRbacTag, ct);

            return Result<RoleDto>.Success(MapRole(role));
        }

        public async Task<Result<bool>> DeleteRoleAsync(Guid roleId, CancellationToken ct = default)
        {
            Role? role = await rbac.GetRoleWithPermissionsAsync(roleId, ct);
            if (role is null)
            {
                return Result<bool>.NotFound($"Role '{roleId}' was not found.");
            }

            if (role.IsSystem)
            {
                return Result<bool>.Conflict("SYSTEM_ROLE_PROTECTED", $"System role '{role.Name}' cannot be deleted.");
            }

            role.SoftDelete(currentUser.Email);
            await unitOfWork.SaveChangesAsync(ct);
            await cache.RemoveByTagAsync(CacheKeys.AllRbacTag, ct);

            return Result<bool>.Success(true);
        }

        public async Task<Result<RoleDto>> ReplaceRolePermissionsAsync(
            Guid roleId, AssignRolePermissionsRequest req, CancellationToken ct = default)
        {
            Role? role = await rbac.GetRoleWithPermissionsAsync(roleId, ct);
            if (role is null)
            {
                return Result<RoleDto>.NotFound($"Role '{roleId}' was not found.");
            }

            if (role.Name.Equals(SystemRoles.MasterAdmin, StringComparison.OrdinalIgnoreCase))
            {
                return Result<RoleDto>.Conflict("MASTER_ADMIN_LOCKED", "MasterAdmin automatically holds all permissions and cannot be restricted.");
            }

            var desiredIds = req.PermissionIds.Distinct().ToHashSet();
            IReadOnlyList<Permission> validPerms = await rbac.GetPermissionsByIdsAsync(desiredIds, ct);

            if (validPerms.Count != desiredIds.Count)
            {
                return Result<RoleDto>.NotFound("One or more permission IDs do not exist.");
            }

            role.RolePermissions.Clear();
            foreach (Permission p in validPerms)
            {
                role.RolePermissions.Add(new RolePermission
                {
                    RoleId = role.Id,
                    PermissionId = p.Id,
                    Permission = p,
                    AssignedBy = currentUser.Email
                });
            }

            await unitOfWork.SaveChangesAsync(ct);
            await cache.RemoveByTagAsync(CacheKeys.AllRbacTag, ct);

            return Result<RoleDto>.Success(MapRole(role));
        }

        public async Task<Result<RoleDto>> AddPermissionToRoleAsync(
            Guid roleId, Guid permissionId, CancellationToken ct = default)
        {
            Role? role = await rbac.GetRoleWithPermissionsAsync(roleId, ct);
            if (role is null)
            {
                return Result<RoleDto>.NotFound($"Role '{roleId}' was not found.");
            }

            Permission? perm = await rbac.GetPermissionByIdAsync(permissionId, ct);
            if (perm is null)
            {
                return Result<RoleDto>.NotFound($"Permission '{permissionId}' was not found.");
            }

            if (role.RolePermissions.All(rp => rp.PermissionId != permissionId))
            {
                role.RolePermissions.Add(new RolePermission
                {
                    RoleId = role.Id,
                    PermissionId = perm.Id,
                    Permission = perm,
                    AssignedBy = currentUser.Email
                });
                await unitOfWork.SaveChangesAsync(ct);
                await cache.RemoveByTagAsync(CacheKeys.AllRbacTag, ct);
            }

            return Result<RoleDto>.Success(MapRole(role));
        }

        public async Task<Result<RoleDto>> RemovePermissionFromRoleAsync(
            Guid roleId, Guid permissionId, CancellationToken ct = default)
        {
            Role? role = await rbac.GetRoleWithPermissionsAsync(roleId, ct);
            if (role is null)
            {
                return Result<RoleDto>.NotFound($"Role '{roleId}' was not found.");
            }

            if (role.Name.Equals(SystemRoles.MasterAdmin, StringComparison.OrdinalIgnoreCase))
            {
                return Result<RoleDto>.Conflict("MASTER_ADMIN_LOCKED", "Cannot revoke permissions from MasterAdmin.");
            }

            RolePermission? link = role.RolePermissions.FirstOrDefault(rp => rp.PermissionId == permissionId);
            if (link is not null)
            {
                role.RolePermissions.Remove(link);
                await unitOfWork.SaveChangesAsync(ct);
                await cache.RemoveByTagAsync(CacheKeys.AllRbacTag, ct);
            }

            return Result<RoleDto>.Success(MapRole(role));
        }

        // ------------------------------------------------------------------------
        // User Roles & Direct User Permission Overrides
        // ------------------------------------------------------------------------
        public async Task<Result<UserAccessSummaryDto>> GetUserAccessAsync(Guid userId, CancellationToken ct = default)
        {
            User? user = await rbac.GetUserWithAccessAsync(userId, ct);
            if (user is null)
            {
                return Result<UserAccessSummaryDto>.NotFound($"User '{userId}' was not found.");
            }

            UserPermissionResolution resolved = await rbac.ResolveUserPermissionsAsync(userId, ct);
            return Result<UserAccessSummaryDto>.Success(new UserAccessSummaryDto(
                user.Id,
                user.Email,
                user.FullName,
                user.UserRoles.Select(ur => ur.Role.Name).OrderBy(n => n).ToArray(),
                user.UserPermissions
                    .Select(up => new UserPermissionOverrideDto(
                        up.PermissionId, up.Permission.Code, up.IsGranted, up.Reason, up.ExpiresAtUtc))
                    .OrderBy(o => o.PermissionCode)
                    .ToArray(),
                resolved.EffectivePermissions));
        }

        public async Task<Result<UserAccessSummaryDto>> AssignUserRolesAsync(
            Guid userId, AssignUserRolesRequest req, CancellationToken ct = default)
        {
            User? user = await rbac.GetUserWithAccessAsync(userId, ct);
            if (user is null)
            {
                return Result<UserAccessSummaryDto>.NotFound($"User '{userId}' was not found.");
            }

            IReadOnlyList<Role> allRoles = await rbac.GetRolesWithPermissionsAsync(ct);
            var roleMap = allRoles.ToDictionary(r => r.Id);
            Guid[] desiredIds = req.RoleIds.Distinct().ToArray();

            if (desiredIds.Any(id => !roleMap.ContainsKey(id)))
            {
                return Result<UserAccessSummaryDto>.NotFound("One or more role IDs do not exist.");
            }

            user.UserRoles.Clear();
            foreach (Guid id in desiredIds)
            {
                user.UserRoles.Add(new UserRole
                {
                    UserId = user.Id,
                    RoleId = id,
                    Role = roleMap[id],
                    AssignedBy = currentUser.Email
                });
            }

            await unitOfWork.SaveChangesAsync(ct);
            await cache.RemoveByTagAsync(CacheKeys.UserPermissionsTag(user.Id), ct);

            return await GetUserAccessAsync(userId, ct);
        }

        public async Task<Result<UserAccessSummaryDto>> UpsertUserPermissionAsync(
            Guid userId, UpsertUserPermissionRequest req, CancellationToken ct = default)
        {
            User? user = await rbac.GetUserWithAccessAsync(userId, ct);
            if (user is null)
            {
                return Result<UserAccessSummaryDto>.NotFound($"User '{userId}' was not found.");
            }

            Permission? perm = await rbac.GetPermissionByIdAsync(req.PermissionId, ct);
            if (perm is null)
            {
                return Result<UserAccessSummaryDto>.NotFound($"Permission '{req.PermissionId}' was not found.");
            }

            UserPermission? existing = user.UserPermissions.FirstOrDefault(up => up.PermissionId == req.PermissionId);
            if (existing is null)
            {
                user.UserPermissions.Add(new UserPermission
                {
                    UserId = user.Id,
                    PermissionId = perm.Id,
                    Permission = perm,
                    IsGranted = req.IsGranted,
                    Reason = req.Reason?.Trim(),
                    ExpiresAtUtc = req.ExpiresAtUtc,
                    AssignedBy = currentUser.Email
                });
            }
            else
            {
                existing.IsGranted = req.IsGranted;
                existing.Reason = req.Reason?.Trim();
                existing.ExpiresAtUtc = req.ExpiresAtUtc;
                existing.AssignedAtUtc = DateTimeOffset.UtcNow;
                existing.AssignedBy = currentUser.Email;
            }

            await unitOfWork.SaveChangesAsync(ct);
            await cache.RemoveByTagAsync(CacheKeys.UserPermissionsTag(user.Id), ct);

            return await GetUserAccessAsync(userId, ct);
        }

        public async Task<Result<UserAccessSummaryDto>> RemoveUserPermissionOverrideAsync(
            Guid userId, Guid permissionId, CancellationToken ct = default)
        {
            User? user = await rbac.GetUserWithAccessAsync(userId, ct);
            if (user is null)
            {
                return Result<UserAccessSummaryDto>.NotFound($"User '{userId}' was not found.");
            }

            UserPermission? existing = user.UserPermissions.FirstOrDefault(up => up.PermissionId == permissionId);
            if (existing is not null)
            {
                user.UserPermissions.Remove(existing);
                await unitOfWork.SaveChangesAsync(ct);
                await cache.RemoveByTagAsync(CacheKeys.UserPermissionsTag(user.Id), ct);
            }

            return await GetUserAccessAsync(userId, ct);
        }

        private static RoleDto MapRole(Role r)
        {
            return new(
            r.Id,
            r.ClinicId,
            r.Name,
            r.Description,
            r.IsSystem,
            r.RolePermissions.Select(rp => rp.Permission.Code).OrderBy(c => c).ToArray());
        }
    }
}
