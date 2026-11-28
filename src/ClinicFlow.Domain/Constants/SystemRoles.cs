namespace ClinicFlow.Domain.Constants;

public static class SystemRoles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string ClinicAdmin = "ClinicAdmin";
    public const string Doctor = "Doctor";
    public const string Nurse = "Nurse";
    public const string Receptionist = "Receptionist";
    public const string BillingClerk = "BillingClerk";
    public const string Patient = "Patient";

    public static readonly IReadOnlyDictionary<string, string[]> DefaultRolePermissions =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [SuperAdmin] = [.. Permissions.All],
            [ClinicAdmin] =
            [
                Permissions.ClinicsRead, Permissions.ClinicsWrite,
                Permissions.PatientsRead, Permissions.PatientsWrite,
                Permissions.AppointmentsRead, Permissions.AppointmentsSchedule, Permissions.AppointmentsManageStatus,
                Permissions.MedicalRecordsRead, Permissions.PrescriptionsRead, Permissions.LabOrdersRead,
                Permissions.BillingRead, Permissions.BillingManage,
                Permissions.InventoryRead, Permissions.InventoryManage,
                Permissions.UsersManage, Permissions.AuditLogsRead
            ],
            [Doctor] =
            [
                Permissions.ClinicsRead,
                Permissions.PatientsRead, Permissions.PatientsWrite,
                Permissions.AppointmentsRead, Permissions.AppointmentsManageStatus,
                Permissions.MedicalRecordsRead, Permissions.MedicalRecordsWrite,
                Permissions.PrescriptionsRead, Permissions.PrescriptionsIssue,
                Permissions.LabOrdersRead, Permissions.LabOrdersWrite
            ],
            [Nurse] =
            [
                Permissions.ClinicsRead,
                Permissions.PatientsRead,
                Permissions.AppointmentsRead, Permissions.AppointmentsManageStatus,
                Permissions.MedicalRecordsRead, Permissions.PrescriptionsRead,
                Permissions.LabOrdersRead, Permissions.InventoryRead
            ],
            [Receptionist] =
            [
                Permissions.ClinicsRead,
                Permissions.PatientsRead, Permissions.PatientsWrite,
                Permissions.AppointmentsRead, Permissions.AppointmentsSchedule, Permissions.AppointmentsManageStatus
            ],
            [BillingClerk] =
            [
                Permissions.ClinicsRead,
                Permissions.PatientsRead,
                Permissions.AppointmentsRead,
                Permissions.BillingRead, Permissions.BillingManage
            ],
            [Patient] =
            [
                Permissions.ClinicsRead,
                Permissions.AppointmentsRead,
                Permissions.PrescriptionsRead,
                Permissions.BillingRead
            ]
        };
}
