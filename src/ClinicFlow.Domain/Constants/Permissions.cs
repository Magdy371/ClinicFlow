namespace ClinicFlow.Domain.Constants;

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

    public const string ImagingRead = "imaging:read";
    public const string ImagingUpload = "imaging:upload";

    public const string LabOrdersRead = "lab_orders:read";
    public const string LabOrdersWrite = "lab_orders:write";

    public const string BillingRead = "billing:read";
    public const string BillingManage = "billing:manage";

    public const string NotificationsRead = "notifications:read";
    public const string NotificationsSend = "notifications:send";

    public const string InventoryRead = "inventory:read";
    public const string InventoryManage = "inventory:manage";

    public const string UsersManage = "users:manage";
    public const string AuditLogsRead = "audit:read";

    public const string RolesRead = "roles:read";
    public const string RolesWrite = "roles:write";
    public const string RolesDelete = "roles:delete";
    public const string PermissionsRead = "permissions:read";
    public const string PermissionsWrite = "permissions:write";
    public const string RbacAssign = "rbac:assign";

    public sealed record PermissionSeed(string Code, string Module, string Description);

    public static readonly IReadOnlyList<PermissionSeed> SeedCatalog =
    [
        new(ClinicsRead, "Clinics", "View clinic locations and departments"),
        new(ClinicsWrite, "Clinics", "Create or update clinic locations and departments"),
        new(PatientsRead, "Patients", "View and search patient profiles and clinical history"),
        new(PatientsWrite, "Patients", "Register and update patient profiles"),
        new(AppointmentsRead, "Appointments", "View appointments and doctor daily schedules"),
        new(AppointmentsSchedule, "Appointments", "Schedule new outpatient and revision appointments"),
        new(AppointmentsManageStatus, "Appointments", "Check-in, start, complete, or cancel appointments"),
        new(MedicalRecordsRead, "EMR", "Read patient electronic medical records"),
        new(MedicalRecordsWrite, "EMR", "Create and update clinical medical records"),
        new(PrescriptionsRead, "Prescriptions", "View patient prescriptions"),
        new(PrescriptionsIssue, "Prescriptions", "Issue and manage digital prescriptions"),
        new(ImagingRead, "Imaging", "View and download X-Ray, CT, MRI, and lab visual attachments"),
        new(ImagingUpload, "Imaging", "Upload X-Ray and medical imaging visuals"),
        new(LabOrdersRead, "LabOrders", "View laboratory orders and results"),
        new(LabOrdersWrite, "LabOrders", "Order lab tests and record results"),
        new(BillingRead, "Billing", "View patient invoices, payments, and daily revenue"),
        new(BillingManage, "Billing", "Issue invoices, record payments, and process refunds"),
        new(NotificationsRead, "Notifications", "View notifications and subscribe to SSE reminder streams"),
        new(NotificationsSend, "Notifications", "Send patient revisit and reminder notifications"),
        new(InventoryRead, "Inventory", "View clinic medication and supply inventory"),
        new(InventoryManage, "Inventory", "Adjust stock and manage inventory items"),
        new(UsersManage, "Users", "Provision and manage clinic staff accounts"),
        new(AuditLogsRead, "Audit", "Read compliance and security audit logs"),
        new(RolesRead, "RBAC", "View system and custom roles"),
        new(RolesWrite, "RBAC", "Create and update roles"),
        new(RolesDelete, "RBAC", "Delete custom non-system roles"),
        new(PermissionsRead, "RBAC", "View available permission catalog"),
        new(PermissionsWrite, "RBAC", "Create and update dynamic permissions"),
        new(RbacAssign, "RBAC", "Assign permissions to roles and roles/permissions to users")
    ];

    public static readonly IReadOnlyList<string> All = SeedCatalog.Select(p => p.Code).ToArray();
}
