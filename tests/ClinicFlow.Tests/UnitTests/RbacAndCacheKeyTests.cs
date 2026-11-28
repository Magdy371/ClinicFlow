using ClinicFlow.Application.Common;
using ClinicFlow.Domain.Constants;

namespace ClinicFlow.Tests.UnitTests;

public sealed class RbacAndCacheKeyTests
{
    [Fact]
    public void SuperAdmin_ContainsEverySystemPermission()
    {
        var superAdminPerms = SystemRoles.DefaultRolePermissions[SystemRoles.SuperAdmin];
        Assert.All(Permissions.All, perm => Assert.Contains(perm, superAdminPerms));
    }

    [Fact]
    public void Receptionist_CannotWriteMedicalRecordsOrIssuePrescriptions()
    {
        var perms = SystemRoles.DefaultRolePermissions[SystemRoles.Receptionist];
        Assert.DoesNotContain(Permissions.MedicalRecordsWrite, perms);
        Assert.DoesNotContain(Permissions.PrescriptionsIssue, perms);
    }

    [Fact]
    public void CacheKeys_AreDeterministicallyTenantNamespaced()
    {
        var clinicId = Guid.Parse("01936a1b-1111-7000-8000-000000000001");
        var patientId = Guid.Parse("01936a1b-2222-7000-8000-000000000002");

        var key = CacheKeys.PatientById(clinicId, patientId);
        Assert.Equal($"clinicflow:v1:clinic:{clinicId}:patient:{patientId}", key);
    }
}
