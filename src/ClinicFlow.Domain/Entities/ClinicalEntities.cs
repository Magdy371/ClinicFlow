using ClinicFlow.Domain.Common;
using ClinicFlow.Domain.Enums;

namespace ClinicFlow.Domain.Entities;

public sealed class MedicalRecord : AuditableEntity
{
    public Guid ClinicId { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid DoctorId { get; private set; }
    public Guid? AppointmentId { get; private set; }
    public string DiagnosisCode { get; private set; } = string.Empty;
    public string DiagnosisSummary { get; private set; } = string.Empty;
    public string ClinicalNotes { get; private set; } = string.Empty;
    public string? VitalsJson { get; private set; }

    public Patient Patient { get; private set; } = null!;
    public DoctorProfile Doctor { get; private set; } = null!;
    public ICollection<Prescription> Prescriptions { get; private set; } = [];
    public ICollection<LabOrder> LabOrders { get; private set; } = [];
    public ICollection<MedicalAttachment> Attachments { get; private set; } = [];

    private MedicalRecord() { }

    public MedicalRecord(
        Guid clinicId,
        Guid patientId,
        Guid doctorId,
        Guid? appointmentId,
        string diagnosisCode,
        string diagnosisSummary,
        string clinicalNotes,
        string? vitalsJson = null)
    {
        ClinicId = clinicId;
        PatientId = patientId;
        DoctorId = doctorId;
        AppointmentId = appointmentId;
        DiagnosisCode = diagnosisCode.Trim().ToUpperInvariant();
        DiagnosisSummary = diagnosisSummary.Trim();
        ClinicalNotes = clinicalNotes.Trim();
        VitalsJson = vitalsJson;
    }
}

public sealed class Prescription : AuditableEntity
{
    public Guid ClinicId { get; private set; }
    public Guid MedicalRecordId { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid DoctorId { get; private set; }
    public string MedicationName { get; private set; } = string.Empty;
    public string Dosage { get; private set; } = string.Empty;
    public string Frequency { get; private set; } = string.Empty;
    public int DurationDays { get; private set; }
    public string? Instructions { get; private set; }
    public PrescriptionStatus Status { get; private set; } = PrescriptionStatus.Active;
    public DateTimeOffset IssuedAtUtc { get; private set; } = DateTimeOffset.UtcNow;

    public MedicalRecord MedicalRecord { get; private set; } = null!;

    private Prescription() { }

    public Prescription(
        Guid clinicId,
        Guid medicalRecordId,
        Guid patientId,
        Guid doctorId,
        string medicationName,
        string dosage,
        string frequency,
        int durationDays,
        string? instructions = null)
    {
        ClinicId = clinicId;
        MedicalRecordId = medicalRecordId;
        PatientId = patientId;
        DoctorId = doctorId;
        MedicationName = medicationName.Trim();
        Dosage = dosage.Trim();
        Frequency = frequency.Trim();
        DurationDays = Math.Max(1, durationDays);
        Instructions = instructions?.Trim();
    }

    public void UpdateStatus(PrescriptionStatus status) => Status = status;
}

public sealed class LabOrder : AuditableEntity
{
    public Guid MedicalRecordId { get; private set; }
    public Guid PatientId { get; private set; }
    public string TestCode { get; private set; } = string.Empty;
    public string TestName { get; private set; } = string.Empty;
    public LabOrderStatus Status { get; private set; } = LabOrderStatus.Ordered;
    public string? ResultSummary { get; private set; }
    public DateTimeOffset OrderedAtUtc { get; private set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedAtUtc { get; private set; }

    public MedicalRecord MedicalRecord { get; private set; } = null!;

    private LabOrder() { }

    public LabOrder(Guid medicalRecordId, Guid patientId, string testCode, string testName)
    {
        MedicalRecordId = medicalRecordId;
        PatientId = patientId;
        TestCode = testCode.Trim().ToUpperInvariant();
        TestName = testName.Trim();
    }

    public void Complete(string resultSummary)
    {
        Status = LabOrderStatus.Completed;
        ResultSummary = resultSummary.Trim();
        CompletedAtUtc = DateTimeOffset.UtcNow;
    }
}

public sealed class MedicalAttachment : AuditableEntity
{
    public Guid ClinicId { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid? MedicalRecordId { get; private set; }
    public Guid UploadedByUserId { get; private set; }
    public ImagingModality Modality { get; private set; }
    public string? BodyPart { get; private set; }
    public string FileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public string StorageKey { get; private set; } = string.Empty;
    public long FileSizeBytes { get; private set; }
    public string? RadiologistNotes { get; private set; }

    public Patient Patient { get; private set; } = null!;
    public MedicalRecord? MedicalRecord { get; private set; }

    private MedicalAttachment() { }

    public MedicalAttachment(
        Guid clinicId,
        Guid patientId,
        Guid? medicalRecordId,
        Guid uploadedByUserId,
        ImagingModality modality,
        string? bodyPart,
        string fileName,
        string contentType,
        string storageKey,
        long fileSizeBytes,
        string? radiologistNotes = null)
    {
        ClinicId = clinicId;
        PatientId = patientId;
        MedicalRecordId = medicalRecordId;
        UploadedByUserId = uploadedByUserId;
        Modality = modality;
        BodyPart = bodyPart?.Trim();
        FileName = fileName.Trim();
        ContentType = contentType.Trim();
        StorageKey = storageKey.Trim();
        FileSizeBytes = fileSizeBytes;
        RadiologistNotes = radiologistNotes?.Trim();
    }

    public void UpdateNotes(string notes) => RadiologistNotes = notes.Trim();
}
