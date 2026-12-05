using ClinicFlow.Application.DTOs;
using ClinicFlow.Domain.Entities;

namespace ClinicFlow.Application.Interfaces
{
    public interface ICurrentUserService
    {
        Guid? UserId { get; }
        Guid? ClinicId { get; }
        string Email { get; }
        IReadOnlyCollection<string> Roles { get; }
        bool IsSuperAdmin { get; }
    }

    public interface ICacheService
    {
        ValueTask<T> GetOrCreateAsync<T>(
            string key,
            Func<CancellationToken, ValueTask<T>> factory,
            TimeSpan? expiration = null,
            IEnumerable<string>? tags = null,
            CancellationToken ct = default);

        ValueTask RemoveAsync(string key, CancellationToken ct = default);
        ValueTask RemoveByTagAsync(string tag, CancellationToken ct = default);
    }

    public interface IPasswordHasher
    {
        string Hash(string password);
        bool Verify(string password, string hash);
    }

    public interface ITokenService
    {
        string GenerateAccessToken(User user, IReadOnlyCollection<string> roles, IReadOnlyCollection<string> permissions);
        (string PlainToken, string TokenHash) GenerateRefreshToken();
        string HashToken(string plainToken);
    }

    public interface IUnitOfWork
    {
        Task<int> SaveChangesAsync(CancellationToken ct = default);
    }

    public interface IFileStorageService
    {
        Task<string> SaveAsync(Guid clinicId, Guid patientId, string fileName, Stream content, CancellationToken ct = default);
        Task<Stream?> OpenReadAsync(string storageKey, CancellationToken ct = default);
    }

    public interface ISseNotificationBroker
    {
        Task PublishAsync(Guid clinicId, Guid patientId, NotificationEventDto evt, CancellationToken ct = default);
        IAsyncEnumerable<NotificationEventDto> SubscribeAsync(Guid clinicId, Guid patientId, CancellationToken ct);
    }

    public interface IPatientHistoryQueryService
    {
        Task<PatientHistorySnapshot> LoadParallelSnapshotAsync(Guid clinicId, Guid patientId, CancellationToken ct = default);
    }

    public sealed record PatientHistorySnapshot(
        Patient? Patient,
        IReadOnlyList<Appointment> Appointments,
        IReadOnlyList<MedicalRecord> MedicalRecords,
        IReadOnlyList<Prescription> Prescriptions,
        IReadOnlyList<MedicalAttachment> Attachments,
        IReadOnlyList<Invoice> Invoices);

    public interface IUserRepository
    {
        Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
        Task<User?> GetByIdWithRolesAsync(Guid userId, CancellationToken ct = default);
        Task<IReadOnlyList<string>> GetEffectivePermissionsAsync(Guid userId, CancellationToken ct = default);
        Task<RefreshToken?> GetRefreshTokenByHashAsync(string tokenHash, CancellationToken ct = default);
        Task<Role?> GetRoleByNameAsync(string roleName, CancellationToken ct = default);
        Task AddUserAsync(User user, CancellationToken ct = default);
        Task AddRefreshTokenAsync(RefreshToken token, CancellationToken ct = default);
    }

    public interface IDoctorRepository
    {
        Task<DoctorProfile?> GetByIdAsync(Guid clinicId, Guid doctorId, CancellationToken ct = default);
    }

    public interface IPatientRepository
    {
        Task<Patient?> GetByIdAsync(Guid clinicId, Guid patientId, CancellationToken ct = default);
        Task<bool> ExistsByMrnAsync(Guid clinicId, string mrn, CancellationToken ct = default);
        Task<(IReadOnlyList<Patient> Items, long TotalCount)> SearchAsync(
            Guid clinicId, string? query, int page, int pageSize, CancellationToken ct = default);
        Task AddAsync(Patient patient, CancellationToken ct = default);
    }

    public interface IAppointmentRepository
    {
        Task<Appointment?> GetByIdAsync(Guid clinicId, Guid appointmentId, CancellationToken ct = default);
        Task<Appointment?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct = default);
        Task<bool> HasDoctorOverlapAsync(
            Guid doctorId, DateTimeOffset startUtc, DateTimeOffset endUtc, CancellationToken ct = default);
        Task<IReadOnlyList<Appointment>> GetDoctorDailyScheduleAsync(
            Guid clinicId, Guid doctorId, DateOnly date, CancellationToken ct = default);
        Task<IReadOnlyList<Appointment>> GetUpcomingAppointmentsAsync(
            DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct = default);
        Task<IReadOnlyList<Appointment>> GetExpiringRevisionWindowsAsync(
            DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct = default);
        Task AddAsync(Appointment appointment, CancellationToken ct = default);
    }

    public interface IMedicalRecordRepository
    {
        Task<IReadOnlyList<MedicalRecord>> GetByPatientAsync(Guid clinicId, Guid patientId, CancellationToken ct = default);
        Task AddAsync(MedicalRecord record, CancellationToken ct = default);
    }

    public interface IPrescriptionRepository
    {
        Task<Prescription?> GetByIdAsync(Guid clinicId, Guid prescriptionId, CancellationToken ct = default);
        Task<IReadOnlyList<Prescription>> GetByPatientAsync(Guid clinicId, Guid patientId, CancellationToken ct = default);
        Task AddAsync(Prescription prescription, CancellationToken ct = default);
    }

    public interface IMedicalAttachmentRepository
    {
        Task<MedicalAttachment?> GetByIdAsync(Guid clinicId, Guid attachmentId, CancellationToken ct = default);
        Task<IReadOnlyList<MedicalAttachment>> GetByPatientAsync(Guid clinicId, Guid patientId, CancellationToken ct = default);
        Task AddAsync(MedicalAttachment attachment, CancellationToken ct = default);
    }

    public interface IBillingRepository
    {
        Task<Invoice?> GetInvoiceByIdAsync(Guid clinicId, Guid invoiceId, CancellationToken ct = default);
        Task<IReadOnlyList<Invoice>> GetInvoicesByPatientAsync(Guid clinicId, Guid patientId, CancellationToken ct = default);
        Task<Payment?> GetPaymentByIdAsync(Guid clinicId, Guid paymentId, CancellationToken ct = default);
        Task<Payment?> GetPaymentByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct = default);
        Task<decimal> GetDailyRevenueAsync(Guid clinicId, DateOnly date, CancellationToken ct = default);
        Task AddInvoiceAsync(Invoice invoice, CancellationToken ct = default);
        Task AddPaymentAsync(Payment payment, CancellationToken ct = default);
    }

    public interface INotificationRepository
    {
        Task<PatientNotification?> GetByIdAsync(Guid clinicId, Guid patientId, Guid notificationId, CancellationToken ct = default);
        Task<IReadOnlyList<PatientNotification>> GetByPatientAsync(Guid clinicId, Guid patientId, int limit = 50, CancellationToken ct = default);
        Task<IReadOnlyList<PatientNotification>> GetSinceAsync(Guid clinicId, Guid patientId, DateTimeOffset afterUtc, CancellationToken ct = default);
        Task<bool> ExistsForAppointmentAndTypeAsync(Guid appointmentId, ClinicFlow.Domain.Enums.NotificationType type, CancellationToken ct = default);
        Task AddAsync(PatientNotification notification, CancellationToken ct = default);
    }
}
