using ClinicFlow.API.Extensions;
using ClinicFlow.Application.DTOs;
using ClinicFlow.Application.Services;
using ClinicFlow.Domain.Constants;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClinicFlow.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(AuthService authService, IValidator<LoginRequest> loginValidator) : ControllerBase
{
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req, CancellationToken ct)
    {
        var validation = await loginValidator.ValidateAsync(req, ct);
        if (!validation.IsValid) return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));
        return (await authService.LoginAsync(req, ct)).ToActionResult(this);
    }

    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest req, CancellationToken ct)
        => (await authService.RefreshAsync(req, ct)).ToActionResult(this);

    [RequirePermission(Permissions.UsersManage)]
    [HttpPost("staff")]
    public async Task<IActionResult> RegisterStaff([FromBody] RegisterStaffRequest req, CancellationToken ct)
        => (await authService.RegisterStaffAsync(req, ct))
            .ToActionResult(this, id => Created($"/api/v1/users/{id}", new { id }));
}
