using ClinicFlow.Domain.Common;
using ClinicFlow.Domain.Exceptions;

namespace ClinicFlow.Domain.Entities;

public sealed class User : AuditableEntity
{
    public Guid? ClinicId { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string NormalizedEmail { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;
    public DateTimeOffset? LastLoginAtUtc { get; private set; }

    public ICollection<UserRole> UserRoles { get; private set; } = [];
    public ICollection<UserPermission> UserPermissions { get; private set; } = [];
    public ICollection<RefreshToken> RefreshTokens { get; private set; } = [];

    private User() { }

    public User(Guid? clinicId, string email, string fullName, string passwordHash)
    {
        ClinicId = clinicId;
        Email = email.Trim();
        NormalizedEmail = Email.ToUpperInvariant();
        FullName = fullName.Trim();
        PasswordHash = passwordHash;
    }

    public void RecordLogin() => LastLoginAtUtc = DateTimeOffset.UtcNow;
    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}

public sealed class Permission : AuditableEntity
{
    public string Code { get; private set; } = string.Empty;
    public string Module { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public bool IsSystem { get; private set; }

    public ICollection<RolePermission> RolePermissions { get; private set; } = [];
    public ICollection<UserPermission> UserPermissions { get; private set; } = [];

    private Permission() { }

    public Permission(string code, string module, string description, bool isSystem = false)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("INVALID_PERMISSION_CODE", "Permission code is required.");

        Code = code.Trim().ToLowerInvariant();
        Module = module.Trim();
        Description = description.Trim();
        IsSystem = isSystem;
    }

    public void Update(string module, string description)
    {
        Module = module.Trim();
        Description = description.Trim();
    }
}

public sealed class Role : AuditableEntity
{
    public Guid? ClinicId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string NormalizedName { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public bool IsSystem { get; private set; }

    public ICollection<RolePermission> RolePermissions { get; private set; } = [];
    public ICollection<UserRole> UserRoles { get; private set; } = [];

    private Role() { }

    public Role(string name, string description, bool isSystem = false, Guid? clinicId = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("INVALID_ROLE_NAME", "Role name is required.");

        ClinicId = clinicId;
        Name = name.Trim();
        NormalizedName = Name.ToUpperInvariant();
        Description = description.Trim();
        IsSystem = isSystem;
    }

    public void Update(string name, string description)
    {
        if (IsSystem && !Name.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new DomainException("SYSTEM_ROLE_IMMUTABLE", $"System role '{Name}' cannot be renamed.");

        Name = name.Trim();
        NormalizedName = Name.ToUpperInvariant();
        Description = description.Trim();
    }
}

public sealed class UserRole
{
    public Guid UserId { get; set; }
    public Guid RoleId { get; set; }
    public DateTimeOffset AssignedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public string AssignedBy { get; set; } = "system";

    public User User { get; set; } = null!;
    public Role Role { get; set; } = null!;
}

public sealed class RolePermission
{
    public Guid RoleId { get; set; }
    public Guid PermissionId { get; set; }
    public DateTimeOffset AssignedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public string AssignedBy { get; set; } = "system";

    public Role Role { get; set; } = null!;
    public Permission Permission { get; set; } = null!;
}

/// <summary>
/// Direct per-user permission override. IsGranted = true adds a permission beyond the user's roles;
/// IsGranted = false explicitly denies/revokes a permission even if inherited from a role.
/// Optional ExpiresAtUtc supports time-boxed temporary elevation.
/// </summary>
public sealed class UserPermission
{
    public Guid UserId { get; set; }
    public Guid PermissionId { get; set; }
    public bool IsGranted { get; set; } = true;
    public string? Reason { get; set; }
    public DateTimeOffset? ExpiresAtUtc { get; set; }
    public DateTimeOffset AssignedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public string AssignedBy { get; set; } = "system";

    public User User { get; set; } = null!;
    public Permission Permission { get; set; } = null!;
}

public sealed class RefreshToken : BaseEntity
{
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public string? ReplacedByTokenHash { get; private set; }

    public User User { get; private set; } = null!;
    public bool IsActive => RevokedAtUtc is null && DateTimeOffset.UtcNow < ExpiresAtUtc;

    private RefreshToken() { }

    public RefreshToken(Guid userId, string tokenHash, DateTimeOffset expiresAtUtc)
    {
        UserId = userId;
        TokenHash = tokenHash;
        ExpiresAtUtc = expiresAtUtc;
    }

    public void Revoke(string? replacedByHash = null)
    {
        RevokedAtUtc = DateTimeOffset.UtcNow;
        ReplacedByTokenHash = replacedByHash;
    }
}
