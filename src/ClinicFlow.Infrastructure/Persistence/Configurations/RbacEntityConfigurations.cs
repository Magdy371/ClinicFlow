using ClinicFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicFlow.Infrastructure.Persistence.Configurations;

public sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> b)
    {
        b.ToTable("permissions");
        b.HasKey(x => x.Id);
        b.Property(x => x.Code).HasMaxLength(100).IsRequired();
        b.Property(x => x.Module).HasMaxLength(64).IsRequired();
        b.Property(x => x.Description).HasMaxLength(300).IsRequired();

        b.HasIndex(x => x.Code)
            .IsUnique()
            .HasDatabaseName("ux_permissions_code_active")
            .HasFilter("\"IsDeleted\" = false");

        b.HasIndex(x => x.Module).HasDatabaseName("ix_permissions_module");
    }
}

public sealed class RoleDynamicConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> b)
    {
        b.ToTable("roles");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(64).IsRequired();
        b.Property(x => x.NormalizedName).HasMaxLength(64).IsRequired();
        b.Property(x => x.Description).HasMaxLength(300).IsRequired();

        b.HasIndex(x => x.NormalizedName)
            .IsUnique()
            .HasDatabaseName("ux_roles_normalized_name_active")
            .HasFilter("\"IsDeleted\" = false");
    }
}

public sealed class RolePermissionDynamicConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> b)
    {
        b.ToTable("role_permissions");
        b.HasKey(x => new { x.RoleId, x.PermissionId });
        b.Property(x => x.AssignedBy).HasMaxLength(256).IsRequired();

        b.HasOne(x => x.Role)
            .WithMany(r => r.RolePermissions)
            .HasForeignKey(x => x.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.Permission)
            .WithMany(p => p.RolePermissions)
            .HasForeignKey(x => x.PermissionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class UserPermissionConfiguration : IEntityTypeConfiguration<UserPermission>
{
    public void Configure(EntityTypeBuilder<UserPermission> b)
    {
        b.ToTable("user_permissions");
        b.HasKey(x => new { x.UserId, x.PermissionId });
        b.Property(x => x.Reason).HasMaxLength(300);
        b.Property(x => x.AssignedBy).HasMaxLength(256).IsRequired();

        b.HasOne(x => x.User)
            .WithMany(u => u.UserPermissions)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.Permission)
            .WithMany(p => p.UserPermissions)
            .HasForeignKey(x => x.PermissionId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => new { x.UserId, x.ExpiresAtUtc })
            .HasDatabaseName("ix_user_permissions_user_expiry")
            .HasFilter("\"ExpiresAtUtc\" IS NOT NULL");
    }
}
