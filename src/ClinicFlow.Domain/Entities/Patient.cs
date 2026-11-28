using ClinicFlow.Domain.Common;
using ClinicFlow.Domain.Enums;

namespace ClinicFlow.Domain.Entities;

public sealed class Patient : AuditableEntity
{
    public Guid ClinicId { get; private set; }
    public string MedicalRecordNumber { get; private set; } = string.Empty;
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public DateOnly DateOfBirth { get; private set; }
    public Gender Gender { get; private set; }
    public string? Email { get; private set; }
    public string Phone { get; private set; } = string.Empty;
    public string? InsuranceProvider { get; private set; }
    public string? InsurancePolicyNumber { get; private set; }
    public string? AllergiesJson { get; private set; }

    public Clinic Clinic { get; private set; } = null!;
    public ICollection<Appointment> Appointments { get; private set; } = [];
    public ICollection<MedicalRecord> MedicalRecords { get; private set; } = [];

    private Patient() { }

    public Patient(
        Guid clinicId,
        string medicalRecordNumber,
        string firstName,
        string lastName,
        DateOnly dateOfBirth,
        Gender gender,
        string phone,
        string? email = null,
        string? insuranceProvider = null,
        string? insurancePolicyNumber = null,
        string? allergiesJson = null)
    {
        ClinicId = clinicId;
        MedicalRecordNumber = medicalRecordNumber.Trim().ToUpperInvariant();
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        DateOfBirth = dateOfBirth;
        Gender = gender;
        Phone = phone.Trim();
        Email = email?.Trim().ToLowerInvariant();
        InsuranceProvider = insuranceProvider?.Trim();
        InsurancePolicyNumber = insurancePolicyNumber?.Trim();
        AllergiesJson = allergiesJson;
    }

    public string FullName => $"{FirstName} {LastName}";

    public void UpdateContactAndInsurance(
        string phone,
        string? email,
        string? insuranceProvider,
        string? insurancePolicyNumber,
        string? allergiesJson)
    {
        Phone = phone.Trim();
        Email = email?.Trim().ToLowerInvariant();
        InsuranceProvider = insuranceProvider?.Trim();
        InsurancePolicyNumber = insurancePolicyNumber?.Trim();
        AllergiesJson = allergiesJson;
    }
}
