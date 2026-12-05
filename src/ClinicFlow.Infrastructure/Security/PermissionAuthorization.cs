using System.Security.Claims;
using ClinicFlow.Application.Common;
using ClinicFlow.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ClinicFlow.Infrastructure.Security;

public sealed class PermissionRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}

public sealed class PermissionPolicyProvider(IOptions<AuthorizationOptions> options)
    : DefaultAuthorizationPolicyProvider(options)
{
    public const string PolicyPrefix = "perm:";

    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (!policyName.StartsWith(PolicyPrefix, StringComparison.OrdinalIgnoreCase))
            return await base.GetPolicyAsync(policyName);

        var permission = policyName[PolicyPrefix.Length..];
        return new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new PermissionRequirement(permission))
            .Build();
    }
}

/// <summary>
/// Stateless Redis-first permission authorization handler with automatic PostgreSQL fallback.
/// </summary>
public sealed class PermissionAuthorizationHandler(
    IServiceScopeFactory scopeFactory,
    ILogger<PermissionAuthorizationHandler> logger)
    : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        var sub = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? context.User.FindFirstValue("sub");

        if (!Guid.TryParse(sub, out var userId))
            return;

        using var scope = scopeFactory.CreateScope();
        var cache = scope.ServiceProvider.GetRequiredService<ICacheService>();
        var rbac = scope.ServiceProvider.GetRequiredService<IRbacRepository>();

        UserPermissionResolution resolution;
        try
        {
            resolution = await cache.GetOrCreateAsync(
                CacheKeys.UserPermissions(userId),
                async ct => await rbac.ResolveUserPermissionsAsync(userId, ct),
                expiration: TimeSpan.FromMinutes(15),
                tags: [CacheKeys.UserPermissionsTag(userId), CacheKeys.AllRbacTag]);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis permission lookup failed for user {UserId}; falling back to PostgreSQL.", userId);
            resolution = await rbac.ResolveUserPermissionsAsync(userId);
        }

        if (resolution.EffectivePermissions.Contains(requirement.Permission, StringComparer.OrdinalIgnoreCase))
            context.Succeed(requirement);
    }
}
