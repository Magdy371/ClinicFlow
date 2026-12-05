namespace ClinicFlow.Application.DTOs
{
    public sealed record LoginRequest(string Email, string Password);

    public sealed record RefreshTokenRequest(string RefreshToken);

    public sealed record RegisterStaffRequest(
        Guid? ClinicId,
        string Email,
        string FullName,
        string Password,
        string RoleName);

    public sealed record AuthResponse(
        string AccessToken,
        string RefreshToken,
        DateTimeOffset AccessTokenExpiresAtUtc,
        Guid UserId,
        string Email,
        string FullName,
        Guid? ClinicId,
        IReadOnlyCollection<string> Roles,
        IReadOnlyCollection<string> Permissions);
}
