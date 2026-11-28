using ClinicFlow.Application.Common;
using ClinicFlow.Infrastructure.Security;
using FluentValidation;

namespace ClinicFlow.API.Extensions;

public static class EndpointExtensions
{
    public static RouteHandlerBuilder RequirePermission(this RouteHandlerBuilder builder, string permission)
        => builder.RequireAuthorization($"{PermissionPolicyProvider.PolicyPrefix}{permission}");

    public static IResult ToHttpResult<T>(this Result<T> result, Func<T, IResult>? onSuccess = null)
        => result.Match(
            value => onSuccess is not null ? onSuccess(value) : Results.Ok(value),
            error => Results.Problem(
                statusCode: error.StatusCode,
                title: error.Code,
                detail: error.Message));

    public static RouteHandlerBuilder WithValidation<TRequest>(this RouteHandlerBuilder builder)
        => builder.AddEndpointFilter(async (context, next) =>
        {
            var validator = context.HttpContext.RequestServices.GetService<IValidator<TRequest>>();
            if (validator is null)
                return await next(context);

            var arg = context.Arguments.OfType<TRequest>().FirstOrDefault();
            if (arg is null)
                return await next(context);

            var validation = await validator.ValidateAsync(arg, context.HttpContext.RequestAborted);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            return await next(context);
        });
}
