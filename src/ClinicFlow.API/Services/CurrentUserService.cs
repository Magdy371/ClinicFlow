using System.Security.Claims;
using ClinicFlow.Application.Interfaces;
using ClinicFlow.Domain.Constants;

namespace ClinicFlow.API.Services;

public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public Guid? UserId
    {
        get
        {
            var raw = Principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? Principal?.FindFirstValue("sub");
            return Guid.TryParse(raw, out var id) ? id : null;
        }
    }

    public Guid? ClinicId
    {
        get
        {
            var raw = Principal?.FindFirstValue("clinic_id");
            return Guid.TryParse(raw, out var id) ? id : null;
        }
    }

    public string Email => Principal?.FindFirstValue(ClaimTypes.Email) ?? Principal?.FindFirstValue("email") ?? "system";

    public IReadOnlyCollection<string> Roles
        => Principal?.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray() ?? [];

    public bool IsSuperAdmin => Roles.Contains(SystemRoles.MasterAdmin, StringComparer.OrdinalIgnoreCase);
}
