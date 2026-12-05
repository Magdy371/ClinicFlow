using ClinicFlow.Application.Common;
using ClinicFlow.Application.DTOs;
using ClinicFlow.Application.Interfaces;
using ClinicFlow.Domain.Entities;

namespace ClinicFlow.Application.Services
{
    public sealed class AuthService(
        IUserRepository users,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        ICacheService cache,
        IUnitOfWork unitOfWork)
    {
        private static readonly TimeSpan RefreshTokenTtl = TimeSpan.FromDays(7);

        public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default)
        {
            User? user = await users.GetByEmailAsync(request.Email, ct);
            if (user is null || !user.IsActive || !passwordHasher.Verify(request.Password, user.PasswordHash))
            {
                return Result<AuthResponse>.Unauthorized("Invalid email or password.");
            }

            user.RecordLogin();
            return await IssueTokensAsync(user, ct);
        }

        public async Task<Result<AuthResponse>> RefreshAsync(RefreshTokenRequest request, CancellationToken ct = default)
        {
            string hash = tokenService.HashToken(request.RefreshToken);
            RefreshToken? existing = await users.GetRefreshTokenByHashAsync(hash, ct);

            if (existing is null || !existing.IsActive)
            {
                return Result<AuthResponse>.Unauthorized("Refresh token is invalid or expired.");
            }

            User? user = await users.GetByIdWithRolesAsync(existing.UserId, ct);
            if (user is null || !user.IsActive)
            {
                return Result<AuthResponse>.Unauthorized("User account is inactive.");
            }

            (string? nextPlain, string? nextHash) = tokenService.GenerateRefreshToken();
            existing.Revoke(nextHash);
            await users.AddRefreshTokenAsync(new RefreshToken(user.Id, nextHash, DateTimeOffset.UtcNow.Add(RefreshTokenTtl)), ct);
            await unitOfWork.SaveChangesAsync(ct);

            string[] roles = [.. user.UserRoles.Select(ur => ur.Role.Name).Distinct()];
            IReadOnlyList<string> permissions = await users.GetEffectivePermissionsAsync(user.Id, ct);
            string accessToken = tokenService.GenerateAccessToken(user, roles, permissions);

            return Result<AuthResponse>.Success(new AuthResponse(
                accessToken,
                nextPlain,
                DateTimeOffset.UtcNow.AddMinutes(15),
                user.Id,
                user.Email,
                user.FullName,
                user.ClinicId,
                roles,
                permissions));
        }

        public async Task<Result<Guid>> RegisterStaffAsync(RegisterStaffRequest request, CancellationToken ct = default)
        {
            if (await users.GetByEmailAsync(request.Email, ct) is not null)
            {
                return Result<Guid>.Conflict("EMAIL_EXISTS", $"A user with email '{request.Email}' already exists.");
            }

            Role? role = await users.GetRoleByNameAsync(request.RoleName, ct);
            if (role is null)
            {
                return Result<Guid>.NotFound($"Role '{request.RoleName}' does not exist.");
            }

            var user = new User(request.ClinicId, request.Email, request.FullName, passwordHasher.Hash(request.Password));
            user.UserRoles.Add(new UserRole { User = user, RoleId = role.Id });

            await users.AddUserAsync(user, ct);
            await unitOfWork.SaveChangesAsync(ct);

            await cache.RemoveByTagAsync(CacheKeys.UserPermissionsTag(user.Id), ct);
            return Result<Guid>.Success(user.Id);
        }

        private async Task<Result<AuthResponse>> IssueTokensAsync(User user, CancellationToken ct)
        {
            string[] roles = user.UserRoles.Select(ur => ur.Role.Name).Distinct().ToArray();
            IReadOnlyList<string> permissions = await users.GetEffectivePermissionsAsync(user.Id, ct);
            string accessToken = tokenService.GenerateAccessToken(user, roles, permissions);
            (string? refreshPlain, string? refreshHash) = tokenService.GenerateRefreshToken();

            await users.AddRefreshTokenAsync(new RefreshToken(user.Id, refreshHash, DateTimeOffset.UtcNow.Add(RefreshTokenTtl)), ct);
            await unitOfWork.SaveChangesAsync(ct);

            return Result<AuthResponse>.Success(new AuthResponse(
                accessToken,
                refreshPlain,
                DateTimeOffset.UtcNow.AddMinutes(15),
                user.Id,
                user.Email,
                user.FullName,
                user.ClinicId,
                roles,
                permissions));
        }
    }
}
