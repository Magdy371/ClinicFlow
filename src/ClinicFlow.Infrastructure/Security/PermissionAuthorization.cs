using System.Security.Claims;
using ClinicFlow.Application.Common;
using ClinicFlow.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ClinicFlow.Infrastructure.Security;

public sealed class PermissionRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}

/// <summary>
/// Dynamically materializes an AuthorizationPolicy for any permission string ("perm:patients:write"),
/// eliminating brittle hardcoded policy registrations.
/// </summary>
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
/// Evaluates RBAC permissions from HybridCache (L1 + Redis L2) so permission revocations
/// take effect immediately via tag invalidation without waiting for JWT expiration.
/// </summary>
public sealed class PermissionAuthorizationHandler(IServiceScopeFactory scopeFactory)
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
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();

        var permissions = await cache.GetOrCreateAsync(
            CacheKeys.UserPermissions(userId),
            async ct => (await users.GetEffectivePermissionsAsync(userId, ct)).ToArray(),
            expiration: TimeSpan.FromMinutes(15),
            tags: [CacheKeys.UserPermissionsTag(userId)]);

        if (permissions.Contains(requirement.Permission, StringComparer.OrdinalIgnoreCase))
            context.Succeed(requirement);
    }
}
