using ClinicFlow.Application.Common;
using ClinicFlow.Application.Interfaces;
using ClinicFlow.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicFlow.API.Extensions;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequirePermissionAttribute(string permission)
    : AuthorizeAttribute($"{PermissionPolicyProvider.PolicyPrefix}{permission}");

public static class ControllerResultExtensions
{
    public static IActionResult ToActionResult<T>(
        this Result<T> result,
        ControllerBase controller,
        Func<T, IActionResult>? onSuccess = null)
        => result.Match(
            value => onSuccess is not null ? onSuccess(value) : controller.Ok(value),
            error => controller.Problem(
                statusCode: error.StatusCode,
                title: error.Code,
                detail: error.Message));

    public static bool CanAccessClinic(this ICurrentUserService user, Guid clinicId)
        => user.IsSuperAdmin || (user.ClinicId.HasValue && user.ClinicId.Value == clinicId);
}
