using ClinicFlow.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ClinicFlow.API.Middleware;

/// <summary>
/// Translates domain, concurrency, and PostgreSQL constraint errors into RFC 9457 ProblemDetails.
/// </summary>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail, code) = exception switch
        {
            EntityNotFoundException ex => (StatusCodes.Status404NotFound, "Resource Not Found", ex.Message, ex.Code),
            ConflictException ex => (StatusCodes.Status409Conflict, "Conflict", ex.Message, ex.Code),
            ForbiddenAccessException ex => (StatusCodes.Status403Forbidden, "Forbidden", ex.Message, ex.Code),
            DomainException ex => (StatusCodes.Status400BadRequest, "Domain Rule Violation", ex.Message, ex.Code),
            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "Concurrency Conflict",
                "The record was modified by another user. Reload and retry.",
                "CONCURRENCY_CONFLICT"),
            DbUpdateException { InnerException: PostgresException { SqlState: "23P01" } } => (
                StatusCodes.Status409Conflict,
                "Scheduling Conflict",
                "Database exclusion constraint prevented an overlapping doctor appointment.",
                "DOCTOR_SLOT_OVERLAP"),
            DbUpdateException { InnerException: PostgresException { SqlState: "23505" } } => (
                StatusCodes.Status409Conflict,
                "Duplicate Resource",
                "A record with the same unique key already exists.",
                "UNIQUE_CONSTRAINT_VIOLATION"),
            _ => (
                StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                "An unexpected error occurred while processing the request.",
                "INTERNAL_ERROR")
        };

        if (status >= 500)
            logger.LogError(exception, "Unhandled exception on {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };
        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
