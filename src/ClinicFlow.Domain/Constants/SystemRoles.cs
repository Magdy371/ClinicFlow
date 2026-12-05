namespace ClinicFlow.Domain.Constants;

public static class SystemRoles
{
    public const string MasterAdmin = "MasterAdmin";
    public const string ClinicAdmin = "ClinicAdmin";
    public const string Doctor = "Doctor";
    public const string Nurse = "Nurse";
    public const string Receptionist = "Receptionist";
    public const string BillingClerk = "BillingClerk";
    public const string Patient = "Patient";

    public static readonly IReadOnlyDictionary<string, string[]> DefaultRolePermissions =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [MasterAdmin] = [.. Permissions.All],
            [ClinicAdmin] =
            [
                Permissions.ClinicsRead, Permissions.ClinicsWrite,
                Permissions.PatientsRead, Permissions.PatientsWrite,
                Permissions.AppointmentsRead, Permissions.AppointmentsSchedule, Permissions.AppointmentsManageStatus,
                Permissions.MedicalRecordsRead, Permissions.PrescriptionsRead, Permissions.ImagingRead, Permissions.LabOrdersRead,
                Permissions.BillingRead, Permissions.BillingManage,
                Permissions.NotificationsRead, Permissions.NotificationsSend,
                Permissions.InventoryRead, Permissions.InventoryManage,
                Permissions.UsersManage, Permissions.AuditLogsRead,
                Permissions.RolesRead, Permissions.PermissionsRead
            ],
            [Doctor] =
            [
                Permissions.ClinicsRead,
                Permissions.PatientsRead, Permissions.PatientsWrite,
                Permissions.AppointmentsRead, Permissions.AppointmentsManageStatus,
                Permissions.MedicalRecordsRead, Permissions.MedicalRecordsWrite,
                Permissions.PrescriptionsRead, Permissions.PrescriptionsIssue,
                Permissions.ImagingRead, Permissions.ImagingUpload,
                Permissions.LabOrdersRead, Permissions.LabOrdersWrite,
                Permissions.NotificationsRead, Permissions.NotificationsSend
            ],
            [Nurse] =
            [
                Permissions.ClinicsRead,
                Permissions.PatientsRead,
                Permissions.AppointmentsRead, Permissions.AppointmentsManageStatus,
                Permissions.MedicalRecordsRead, Permissions.PrescriptionsRead,
                Permissions.ImagingRead, Permissions.ImagingUpload,
                Permissions.LabOrdersRead, Permissions.InventoryRead,
                Permissions.NotificationsRead
            ],
            [Receptionist] =
            [
                Permissions.ClinicsRead,
                Permissions.PatientsRead, Permissions.PatientsWrite,
                Permissions.AppointmentsRead, Permissions.AppointmentsSchedule, Permissions.AppointmentsManageStatus,
                Permissions.NotificationsRead, Permissions.NotificationsSend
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
                Permissions.ImagingRead,
                Permissions.BillingRead,
                Permissions.NotificationsRead
            ]
        };
}
