using ClinicFlow.Application.Common;
using ClinicFlow.Application.DTOs;
using ClinicFlow.Application.Interfaces;
using ClinicFlow.Domain.Entities;

namespace ClinicFlow.Application.Services
{
    public sealed class PatientService(
        IPatientRepository patients,
        ICacheService cache,
        IUnitOfWork unitOfWork)
    {
        public async Task<Result<PatientResponse>> GetByIdAsync(Guid clinicId, Guid patientId, CancellationToken ct = default)
        {
            PatientResponse? dto = await cache.GetOrCreateAsync(
                CacheKeys.PatientById(clinicId, patientId),
                async token =>
                {
                    Patient? entity = await patients.GetByIdAsync(clinicId, patientId, token);
                    return entity is null ? null : Map(entity);
                },
                expiration: TimeSpan.FromMinutes(10),
                tags: [CacheKeys.ClinicTag(clinicId), CacheKeys.PatientTag(patientId)],
                ct: ct);

            return dto is null
                ? Result<PatientResponse>.NotFound($"Patient '{patientId}' was not found in clinic '{clinicId}'.")
                : Result<PatientResponse>.Success(dto);
        }

        public async Task<Result<PagedResult<PatientResponse>>> SearchAsync(
            Guid clinicId, string? query, int page, int pageSize, CancellationToken ct = default)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            (IReadOnlyList<Patient>? items, long total) = await patients.SearchAsync(clinicId, query, page, pageSize, ct);
            return Result<PagedResult<PatientResponse>>.Success(
                new PagedResult<PatientResponse>(items.Select(Map).ToArray(), page, pageSize, total));
        }

        public async Task<Result<PatientResponse>> CreateAsync(
            Guid clinicId, CreatePatientRequest request, CancellationToken ct = default)
        {
            if (await patients.ExistsByMrnAsync(clinicId, request.MedicalRecordNumber, ct))
            {
                return Result<PatientResponse>.Conflict(
                    "DUPLICATE_MRN",
                    $"Patient with MRN '{request.MedicalRecordNumber}' already exists in this clinic.");
            }

            var patient = new Patient(
                clinicId,
                request.MedicalRecordNumber,
                request.FirstName,
                request.LastName,
                request.DateOfBirth,
                request.Gender,
                request.Phone,
                request.Email,
                request.InsuranceProvider,
                request.InsurancePolicyNumber,
                request.AllergiesJson);

            await patients.AddAsync(patient, ct);
            await unitOfWork.SaveChangesAsync(ct);

            PatientResponse response = Map(patient);
            await cache.RemoveByTagAsync(CacheKeys.PatientTag(patient.Id), ct);
            return Result<PatientResponse>.Success(response);
        }

        private static PatientResponse Map(Patient p)
        {
            return new(
            p.Id,
            p.ClinicId,
            p.MedicalRecordNumber,
            p.FullName,
            p.DateOfBirth,
            p.Gender,
            p.Phone,
            p.Email,
            p.InsuranceProvider,
            p.InsurancePolicyNumber,
            p.CreatedAtUtc);
        }
    }
}
