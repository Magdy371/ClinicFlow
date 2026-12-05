namespace ClinicFlow.Application.Common
{
    public static class CacheKeys
    {
        private const string Prefix = "clinicflow:v1";

        public static string UserPermissions(Guid userId)
        {
            return $"{Prefix}:rbac:user:{userId}:permissions";
        }

        public static string UserPermissionsTag(Guid userId)
        {
            return $"rbac:user:{userId}";
        }

        public static string RolePermissionsTag(Guid roleId)
        {
            return $"rbac:role:{roleId}";
        }

        public const string AllRbacTag = "rbac:all";

        public static string ClinicById(Guid clinicId)
        {
            return $"{Prefix}:clinic:{clinicId}";
        }

        public static string ClinicTag(Guid clinicId)
        {
            return $"clinic:{clinicId}";
        }

        public static string PatientById(Guid clinicId, Guid patientId)
        {
            return $"{Prefix}:clinic:{clinicId}:patient:{patientId}";
        }

        public static string PatientHistory(Guid clinicId, Guid patientId)
        {
            return $"{Prefix}:clinic:{clinicId}:patient:{patientId}:history";
        }

        public static string PatientPrescriptions(Guid clinicId, Guid patientId)
        {
            return $"{Prefix}:clinic:{clinicId}:patient:{patientId}:prescriptions";
        }

        public static string PatientImaging(Guid clinicId, Guid patientId)
        {
            return $"{Prefix}:clinic:{clinicId}:patient:{patientId}:imaging";
        }

        public static string PatientInvoices(Guid clinicId, Guid patientId)
        {
            return $"{Prefix}:clinic:{clinicId}:patient:{patientId}:invoices";
        }

        public static string PatientTag(Guid patientId)
        {
            return $"patient:{patientId}";
        }

        public static string DoctorDailySchedule(Guid doctorId, DateOnly date)
        {
            return $"{Prefix}:doctor:{doctorId}:schedule:{date:yyyy-MM-dd}";
        }

        public static string DoctorScheduleTag(Guid doctorId)
        {
            return $"doctor:{doctorId}:schedule";
        }

        public static string ClinicDailyRevenue(Guid clinicId, DateOnly date)
        {
            return $"{Prefix}:clinic:{clinicId}:revenue:{date:yyyy-MM-dd}";
        }

        public static string ClinicBillingTag(Guid clinicId)
        {
            return $"clinic:{clinicId}:billing";
        }

        public static string PatientSseChannel(Guid clinicId, Guid patientId)
        {
            return $"{Prefix}:sse:clinic:{clinicId}:patient:{patientId}";
        }
    }
}
