namespace ClinicFlow.Application.Common;

/// <summary>
/// Deterministic, tenant-namespaced cache key and tag conventions for HybridCache (L1 + Redis L2).
/// </summary>
public static class CacheKeys
{
    private const string Prefix = "clinicflow:v1";

    public static string UserPermissions(Guid userId) => $"{Prefix}:rbac:user:{userId}:permissions";
    public static string UserPermissionsTag(Guid userId) => $"rbac:user:{userId}";

    public static string ClinicById(Guid clinicId) => $"{Prefix}:clinic:{clinicId}";
    public static string ClinicTag(Guid clinicId) => $"clinic:{clinicId}";

    public static string PatientById(Guid clinicId, Guid patientId)
        => $"{Prefix}:clinic:{clinicId}:patient:{patientId}";
    public static string PatientTag(Guid patientId) => $"patient:{patientId}";

    public static string DoctorDailySchedule(Guid doctorId, DateOnly date)
        => $"{Prefix}:doctor:{doctorId}:schedule:{date:yyyy-MM-dd}";
    public static string DoctorScheduleTag(Guid doctorId) => $"doctor:{doctorId}:schedule";
}
