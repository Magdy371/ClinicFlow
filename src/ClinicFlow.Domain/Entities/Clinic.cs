using ClinicFlow.Domain.Common;

namespace ClinicFlow.Domain.Entities;

public sealed class Clinic : AuditableEntity
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Address { get; private set; } = string.Empty;
    public string TimeZoneId { get; private set; } = "UTC";
    public string Phone { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;

    public ICollection<Department> Departments { get; private set; } = [];
    public ICollection<Patient> Patients { get; private set; } = [];

    private Clinic() { }

    public Clinic(string code, string name, string address, string timeZoneId, string phone)
    {
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Address = address.Trim();
        TimeZoneId = string.IsNullOrWhiteSpace(timeZoneId) ? "UTC" : timeZoneId.Trim();
        Phone = phone.Trim();
    }

    public void UpdateDetails(string name, string address, string timeZoneId, string phone, bool isActive)
    {
        Name = name.Trim();
        Address = address.Trim();
        TimeZoneId = timeZoneId.Trim();
        Phone = phone.Trim();
        IsActive = isActive;
    }
}

public sealed class Department : AuditableEntity
{
    public Guid ClinicId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;

    public Clinic Clinic { get; private set; } = null!;

    private Department() { }

    public Department(Guid clinicId, string code, string name)
    {
        ClinicId = clinicId;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
    }
}
