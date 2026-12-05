using ClinicFlow.Application.Common;
using ClinicFlow.Application.DTOs;
using ClinicFlow.Application.Interfaces;
using ClinicFlow.Domain.Entities;

namespace ClinicFlow.Application.Services
{
    public sealed class MedicalRecordService(
        IMedicalRecordRepository records,
        IUnitOfWork unitOfWork)
    {
        public async Task<Result<IReadOnlyList<MedicalRecordResponse>>> GetByPatientAsync(
            Guid clinicId, Guid patientId, CancellationToken ct = default)
        {
            IReadOnlyList<MedicalRecord> list = await records.GetByPatientAsync(clinicId, patientId, ct);
            return Result<IReadOnlyList<MedicalRecordResponse>>.Success(list.Select(Map).ToArray());
        }

        public async Task<Result<MedicalRecordResponse>> CreateAsync(
            Guid clinicId, CreateMedicalRecordRequest request, CancellationToken ct = default)
        {
            var record = new MedicalRecord(
                clinicId,
                request.PatientId,
                request.DoctorId,
                request.AppointmentId,
                request.DiagnosisCode,
                request.DiagnosisSummary,
                request.ClinicalNotes,
                request.VitalsJson);

            await records.AddAsync(record, ct);
            await unitOfWork.SaveChangesAsync(ct);

            return Result<MedicalRecordResponse>.Success(Map(record));
        }

        private static MedicalRecordResponse Map(MedicalRecord m)
        {
            return new(
            m.Id,
            m.PatientId,
            m.DoctorId,
            m.AppointmentId,
            m.DiagnosisCode,
            m.DiagnosisSummary,
            m.ClinicalNotes,
            m.VitalsJson,
            m.CreatedAtUtc);
        }
    }
}
