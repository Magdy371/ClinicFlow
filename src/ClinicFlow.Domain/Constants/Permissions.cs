namespace ClinicFlow.Domain.Constants;

/// <summary>
/// Granular RBAC permissions decoupled from role names so roles can evolve without code changes.
/// </summary>
public static class Permissions
{
    public const string ClinicsRead = "clinics:read";
    public const string ClinicsWrite = "clinics:write";

    public const string PatientsRead = "patients:read";
    public const string PatientsWrite = "patients:write";

    public const string AppointmentsRead = "appointments:read";
    public const string AppointmentsSchedule = "appointments:schedule";
    public const string AppointmentsManageStatus = "appointments:manage_status";

    public const string MedicalRecordsRead = "emr:read";
    public const string MedicalRecordsWrite = "emr:write";

    public const string PrescriptionsRead = "prescriptions:read";
    public const string PrescriptionsIssue = "prescriptions:issue";

    public const string LabOrdersRead = "lab_orders:read";
    public const string LabOrdersWrite = "lab_orders:write";

    public const string BillingRead = "billing:read";
    public const string BillingManage = "billing:manage";

    public const string InventoryRead = "inventory:read";
    public const string InventoryManage = "inventory:manage";

    public const string UsersManage = "users:manage";
    public const string AuditLogsRead = "audit:read";

    public static readonly IReadOnlyList<string> All =
    [
        ClinicsRead, ClinicsWrite,
        PatientsRead, PatientsWrite,
        AppointmentsRead, AppointmentsSchedule, AppointmentsManageStatus,
        MedicalRecordsRead, MedicalRecordsWrite,
        PrescriptionsRead, PrescriptionsIssue,
        LabOrdersRead, LabOrdersWrite,
        BillingRead, BillingManage,
        InventoryRead, InventoryManage,
        UsersManage, AuditLogsRead
    ];
}
