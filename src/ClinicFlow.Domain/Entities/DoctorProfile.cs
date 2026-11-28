using ClinicFlow.Domain.Common;

namespace ClinicFlow.Domain.Entities;

public sealed class DoctorProfile : AuditableEntity
{
    public Guid UserId { get; private set; }
    public Guid ClinicId { get; private set; }
    public Guid DepartmentId { get; private set; }
    public string LicenseNumber { get; private set; } = string.Empty;
    public string Specialization { get; private set; } = string.Empty;
    public decimal ConsultationFee { get; private set; }
    public bool IsAcceptingAppointments { get; private set; } = true;

    public User User { get; private set; } = null!;
    public Clinic Clinic { get; private set; } = null!;
    public Department Department { get; private set; } = null!;

    private DoctorProfile() { }

    public DoctorProfile(
        Guid userId,
        Guid clinicId,
        Guid departmentId,
        string licenseNumber,
        string specialization,
        decimal consultationFee)
    {
        UserId = userId;
        ClinicId = clinicId;
        DepartmentId = departmentId;
        LicenseNumber = licenseNumber.Trim().ToUpperInvariant();
        Specialization = specialization.Trim();
        ConsultationFee = consultationFee;
    }
}
