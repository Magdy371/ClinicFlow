using ClinicFlow.Application.Common;
using ClinicFlow.Application.DTOs;
using ClinicFlow.Application.Interfaces;
using ClinicFlow.Domain.Entities;
using ClinicFlow.Domain.Enums;

namespace ClinicFlow.Application.Services
{
    public sealed class PrescriptionService(
        IPrescriptionRepository prescriptions,
        IPatientRepository patients,
        ICacheService cache,
        NotificationService notifications,
        IUnitOfWork unitOfWork)
    {
        public async Task<Result<IReadOnlyList<PrescriptionResponse>>> GetByPatientAsync(
            Guid clinicId, Guid patientId, CancellationToken ct = default)
        {
            PrescriptionResponse[] items = await cache.GetOrCreateAsync(
                CacheKeys.PatientPrescriptions(clinicId, patientId),
                async token =>
                {
                    IReadOnlyList<Prescription> list = await prescriptions.GetByPatientAsync(clinicId, patientId, token);
                    return list.Select(p => Map(p, null)).ToArray();
                },
                expiration: TimeSpan.FromMinutes(10),
                tags: [CacheKeys.ClinicTag(clinicId), CacheKeys.PatientTag(patientId)],
                ct: ct);

            return Result<IReadOnlyList<PrescriptionResponse>>.Success(items);
        }

        public async Task<Result<PrescriptionResponse>> IssueAsync(
            Guid clinicId, IssuePrescriptionRequest req, CancellationToken ct = default)
        {
            Patient? patient = await patients.GetByIdAsync(clinicId, req.PatientId, ct);
            if (patient is null)
            {
                return Result<PrescriptionResponse>.NotFound($"Patient '{req.PatientId}' was not found.");
            }

            string? allergyWarning = null;
            if (!string.IsNullOrWhiteSpace(patient.AllergiesJson) &&
                patient.AllergiesJson.Contains(req.MedicationName, StringComparison.OrdinalIgnoreCase))
            {
                allergyWarning = $"WARNING: Patient allergy profile references '{req.MedicationName}'.";
            }

            var entity = new Prescription(
                clinicId, req.MedicalRecordId, req.PatientId, req.DoctorId,
                req.MedicationName, req.Dosage, req.Frequency, req.DurationDays, req.Instructions);

            await prescriptions.AddAsync(entity, ct);
            await unitOfWork.SaveChangesAsync(ct);

            await cache.RemoveByTagAsync(CacheKeys.PatientTag(req.PatientId), ct);

            await notifications.SendAsync(clinicId, req.PatientId, new SendNotificationRequest(
                NotificationType.PrescriptionIssued,
                "New Prescription Issued",
                $"Prescription issued for {req.MedicationName} ({req.Dosage}, {req.Frequency} for {req.DurationDays} days)."), ct);

            return Result<PrescriptionResponse>.Success(Map(entity, allergyWarning));
        }

        public async Task<Result<PrescriptionResponse>> UpdateStatusAsync(
            Guid clinicId, Guid prescriptionId, UpdatePrescriptionStatusRequest req, CancellationToken ct = default)
        {
            Prescription? entity = await prescriptions.GetByIdAsync(clinicId, prescriptionId, ct);
            if (entity is null)
            {
                return Result<PrescriptionResponse>.NotFound($"Prescription '{prescriptionId}' was not found.");
            }

            entity.UpdateStatus(req.Status);
            await unitOfWork.SaveChangesAsync(ct);
            await cache.RemoveByTagAsync(CacheKeys.PatientTag(entity.PatientId), ct);

            return Result<PrescriptionResponse>.Success(Map(entity, null));
        }

        internal static PrescriptionResponse Map(Prescription p, string? allergyWarning)
        {
            return new(
            p.Id, p.MedicalRecordId, p.PatientId, p.DoctorId,
            p.MedicationName, p.Dosage, p.Frequency, p.DurationDays,
            p.Instructions, p.Status, p.IssuedAtUtc, allergyWarning);
        }
    }

    public sealed class ImagingService(
        IMedicalAttachmentRepository attachments,
        IFileStorageService storage,
        ICacheService cache,
        NotificationService notifications,
        IUnitOfWork unitOfWork)
    {
        public async Task<Result<IReadOnlyList<MedicalAttachmentResponse>>> GetByPatientAsync(
            Guid clinicId, Guid patientId, CancellationToken ct = default)
        {
            MedicalAttachmentResponse[] items = await cache.GetOrCreateAsync(
                CacheKeys.PatientImaging(clinicId, patientId),
                async token =>
                {
                    IReadOnlyList<MedicalAttachment> list = await attachments.GetByPatientAsync(clinicId, patientId, token);
                    return list.Select(Map).ToArray();
                },
                expiration: TimeSpan.FromMinutes(10),
                tags: [CacheKeys.ClinicTag(clinicId), CacheKeys.PatientTag(patientId)],
                ct: ct);

            return Result<IReadOnlyList<MedicalAttachmentResponse>>.Success(items);
        }

        public async Task<Result<MedicalAttachmentResponse>> UploadAsync(
            Guid clinicId,
            Guid patientId,
            Guid? medicalRecordId,
            Guid uploadedByUserId,
            ImagingModality modality,
            string? bodyPart,
            string fileName,
            string contentType,
            long fileSizeBytes,
            Stream content,
            string? radiologistNotes,
            CancellationToken ct = default)
        {
            var storageKey = await storage.SaveAsync(clinicId, patientId, fileName, content, ct);
            var entity = new MedicalAttachment(
                clinicId, patientId, medicalRecordId, uploadedByUserId,
                modality, bodyPart, fileName, contentType, storageKey, fileSizeBytes, radiologistNotes);

            await attachments.AddAsync(entity, ct);
            await unitOfWork.SaveChangesAsync(ct);
            await cache.RemoveByTagAsync(CacheKeys.PatientTag(patientId), ct);

            await notifications.SendAsync(clinicId, patientId, new SendNotificationRequest(
                NotificationType.ImagingReady,
                $"{modality} Visual Uploaded",
                $"Your {modality} image ({fileName}) is now available in your clinical history."), ct);

            return Result<MedicalAttachmentResponse>.Success(Map(entity));
        }

        public async Task<Result<(Stream Stream, string ContentType, string FileName)>> DownloadAsync(
            Guid clinicId, Guid attachmentId, CancellationToken ct = default)
        {
            MedicalAttachment? meta = await attachments.GetByIdAsync(clinicId, attachmentId, ct);
            if (meta is null)
            {
                return Result<(Stream, string, string)>.NotFound($"Attachment '{attachmentId}' was not found.");
            }

            Stream? stream = await storage.OpenReadAsync(meta.StorageKey, ct);
            if (stream is null)
            {
                return Result<(Stream, string, string)>.NotFound("Stored file could not be located.");
            }

            return Result<(Stream, string, string)>.Success((stream, meta.ContentType, meta.FileName));
        }

        public async Task<Result<MedicalAttachmentResponse>> UpdateNotesAsync(
            Guid clinicId, Guid attachmentId, UpdateAttachmentNotesRequest req, CancellationToken ct = default)
        {
            MedicalAttachment? entity = await attachments.GetByIdAsync(clinicId, attachmentId, ct);
            if (entity is null)
            {
                return Result<MedicalAttachmentResponse>.NotFound($"Attachment '{attachmentId}' was not found.");
            }

            entity.UpdateNotes(req.RadiologistNotes);
            await unitOfWork.SaveChangesAsync(ct);
            await cache.RemoveByTagAsync(CacheKeys.PatientTag(entity.PatientId), ct);

            return Result<MedicalAttachmentResponse>.Success(Map(entity));
        }

        internal static MedicalAttachmentResponse Map(MedicalAttachment a)
        {
            return new(
            a.Id, a.ClinicId, a.PatientId, a.MedicalRecordId, a.Modality, a.BodyPart,
            a.FileName, a.ContentType, a.FileSizeBytes, a.RadiologistNotes,
            $"/api/v1/clinics/{a.ClinicId}/imaging/{a.Id}/download", a.CreatedAtUtc);
        }
    }

    public sealed class PaymentService(
        IBillingRepository billing,
        ICacheService cache,
        NotificationService notifications,
        IUnitOfWork unitOfWork)
    {
        public async Task<Result<IReadOnlyList<InvoiceResponse>>> GetPatientInvoicesAsync(
            Guid clinicId, Guid patientId, CancellationToken ct = default)
        {
            InvoiceResponse[] items = await cache.GetOrCreateAsync(
                CacheKeys.PatientInvoices(clinicId, patientId),
                async token =>
                {
                    IReadOnlyList<Invoice> list = await billing.GetInvoicesByPatientAsync(clinicId, patientId, token);
                    return list.Select(MapInvoice).ToArray();
                },
                expiration: TimeSpan.FromMinutes(5),
                tags: [CacheKeys.ClinicTag(clinicId), CacheKeys.PatientTag(patientId), CacheKeys.ClinicBillingTag(clinicId)],
                ct: ct);

            return Result<IReadOnlyList<InvoiceResponse>>.Success(items);
        }

        public async Task<Result<DailyRevenueResponse>> GetDailyRevenueAsync(
            Guid clinicId, DateOnly date, CancellationToken ct = default)
        {
            var total = await cache.GetOrCreateAsync(
                CacheKeys.ClinicDailyRevenue(clinicId, date),
                async token => await billing.GetDailyRevenueAsync(clinicId, date, token),
                expiration: TimeSpan.FromMinutes(2),
                tags: [CacheKeys.ClinicTag(clinicId), CacheKeys.ClinicBillingTag(clinicId)],
                ct: ct);

            return Result<DailyRevenueResponse>.Success(new DailyRevenueResponse(clinicId, date, total));
        }

        public async Task<Result<InvoiceResponse>> CreateInvoiceAsync(
            Guid clinicId, CreateInvoiceRequest req, CancellationToken ct = default)
        {
            var invoice = new Invoice(clinicId, req.PatientId, req.AppointmentId, req.Subtotal, req.InsuranceCovered);
            await billing.AddInvoiceAsync(invoice, ct);
            await unitOfWork.SaveChangesAsync(ct);

            await Task.WhenAll(
                cache.RemoveByTagAsync(CacheKeys.PatientTag(req.PatientId), ct).AsTask(),
                cache.RemoveByTagAsync(CacheKeys.ClinicBillingTag(clinicId), ct).AsTask());

            return Result<InvoiceResponse>.Success(MapInvoice(invoice));
        }

        public async Task<Result<PaymentResponse>> RecordPaymentAsync(
            Guid clinicId, Guid invoiceId, RecordPaymentRequest req, CancellationToken ct = default)
        {
            if (!string.IsNullOrWhiteSpace(req.IdempotencyKey))
            {
                Payment? existing = await billing.GetPaymentByIdempotencyKeyAsync(req.IdempotencyKey, ct);
                if (existing is not null)
                {
                    return Result<PaymentResponse>.Success(MapPayment(existing));
                }
            }

            Invoice? invoice = await billing.GetInvoiceByIdAsync(clinicId, invoiceId, ct);
            if (invoice is null)
            {
                return Result<PaymentResponse>.NotFound($"Invoice '{invoiceId}' was not found.");
            }

            invoice.ApplyPayment(req.Amount);
            var payment = new Payment(clinicId, invoice.Id, invoice.PatientId, req.Amount, req.Method, req.TransactionReference, req.IdempotencyKey);

            await billing.AddPaymentAsync(payment, ct);
            await unitOfWork.SaveChangesAsync(ct);

            await Task.WhenAll(
                cache.RemoveByTagAsync(CacheKeys.PatientTag(invoice.PatientId), ct).AsTask(),
                cache.RemoveByTagAsync(CacheKeys.ClinicBillingTag(clinicId), ct).AsTask());

            await notifications.SendAsync(clinicId, invoice.PatientId, new SendNotificationRequest(
                NotificationType.PaymentReceived,
                "Payment Confirmed",
                $"Payment of {req.Amount:F2} received via {req.Method}. Remaining balance: {invoice.BalanceDue:F2}."), ct);

            return Result<PaymentResponse>.Success(MapPayment(payment));
        }

        public async Task<Result<PaymentResponse>> RefundPaymentAsync(
            Guid clinicId, Guid paymentId, CancellationToken ct = default)
        {
            Payment? payment = await billing.GetPaymentByIdAsync(clinicId, paymentId, ct);
            if (payment is null)
            {
                return Result<PaymentResponse>.NotFound($"Payment '{paymentId}' was not found.");
            }

            Invoice? invoice = await billing.GetInvoiceByIdAsync(clinicId, payment.InvoiceId, ct);
            if (invoice is null)
            {
                return Result<PaymentResponse>.NotFound($"Invoice '{payment.InvoiceId}' was not found.");
            }

            payment.MarkRefunded();
            invoice.RecordRefund(payment.Amount);
            await unitOfWork.SaveChangesAsync(ct);

            await Task.WhenAll(
                cache.RemoveByTagAsync(CacheKeys.PatientTag(invoice.PatientId), ct).AsTask(),
                cache.RemoveByTagAsync(CacheKeys.ClinicBillingTag(clinicId), ct).AsTask());

            return Result<PaymentResponse>.Success(MapPayment(payment));
        }

        internal static InvoiceResponse MapInvoice(Invoice i)
        {
            return new(
            i.Id, i.ClinicId, i.PatientId, i.AppointmentId,
            i.Subtotal, i.InsuranceCovered, i.PatientResponsibility,
            i.AmountPaid, i.BalanceDue, i.Status, i.IssuedAtUtc, i.PaidAtUtc);
        }

        internal static PaymentResponse MapPayment(Payment p)
        {
            return new(
            p.Id, p.InvoiceId, p.PatientId, p.Amount, p.Method, p.Status, p.TransactionReference, p.PaidAtUtc);
        }
    }

    public sealed class NotificationService(
        INotificationRepository notifications,
        ISseNotificationBroker broker,
        IUnitOfWork unitOfWork)
    {
        public async Task<Result<IReadOnlyList<NotificationEventDto>>> GetByPatientAsync(
            Guid clinicId, Guid patientId, int limit = 50, CancellationToken ct = default)
        {
            IReadOnlyList<PatientNotification> list = await notifications.GetByPatientAsync(clinicId, patientId, limit, ct);
            return Result<IReadOnlyList<NotificationEventDto>>.Success(list.Select(Map).ToArray());
        }

        public async Task<IReadOnlyList<NotificationEventDto>> GetMissedSinceAsync(
            Guid clinicId, Guid patientId, DateTimeOffset afterUtc, CancellationToken ct = default)
        {
            IReadOnlyList<PatientNotification> list = await notifications.GetSinceAsync(clinicId, patientId, afterUtc, ct);
            return list.Select(Map).ToArray();
        }

        public async Task<Result<NotificationEventDto>> SendAsync(
            Guid clinicId, Guid patientId, SendNotificationRequest req, CancellationToken ct = default)
        {
            var entity = new PatientNotification(clinicId, patientId, req.Type, req.Title, req.Message, req.AppointmentId, req.MetadataJson);
            await notifications.AddAsync(entity, ct);
            await unitOfWork.SaveChangesAsync(ct);

            NotificationEventDto dto = Map(entity);
            await broker.PublishAsync(clinicId, patientId, dto, ct);
            return Result<NotificationEventDto>.Success(dto);
        }

        public async Task<Result<NotificationEventDto>> MarkReadAsync(
            Guid clinicId, Guid patientId, Guid notificationId, CancellationToken ct = default)
        {
            PatientNotification? entity = await notifications.GetByIdAsync(clinicId, patientId, notificationId, ct);
            if (entity is null)
            {
                return Result<NotificationEventDto>.NotFound($"Notification '{notificationId}' was not found.");
            }

            entity.MarkRead();
            await unitOfWork.SaveChangesAsync(ct);
            return Result<NotificationEventDto>.Success(Map(entity));
        }

        public IAsyncEnumerable<NotificationEventDto> SubscribeAsync(Guid clinicId, Guid patientId, CancellationToken ct)
        {
            return broker.SubscribeAsync(clinicId, patientId, ct);
        }

        private static NotificationEventDto Map(PatientNotification n)
        {
            return new(
            n.Id, n.ClinicId, n.PatientId, n.AppointmentId, n.Type, n.Title, n.Message, n.MetadataJson, n.IsRead, n.SentAtUtc);
        }
    }

    public sealed class PatientHistoryService(
        IPatientHistoryQueryService historyQuery,
        ICacheService cache)
    {
        public async Task<Result<PatientHistoryResponse>> GetFullHistoryAsync(
            Guid clinicId, Guid patientId, CancellationToken ct = default)
        {
            PatientHistoryResponse? cached = await cache.GetOrCreateAsync(
                CacheKeys.PatientHistory(clinicId, patientId),
                async token =>
                {
                    PatientHistorySnapshot snap = await historyQuery.LoadParallelSnapshotAsync(clinicId, patientId, token);
                    if (snap.Patient is null)
                    {
                        return null;
                    }

                    Patient p = snap.Patient;
                    var patientDto = new PatientResponse(
                        p.Id, p.ClinicId, p.MedicalRecordNumber, p.FullName, p.DateOfBirth,
                        p.Gender, p.Phone, p.Email, p.InsuranceProvider, p.InsurancePolicyNumber, p.CreatedAtUtc);

                    return new PatientHistoryResponse(
                        patientDto,
                        p.AllergiesJson,
                        snap.Appointments.Select(AppointmentService.Map).ToArray(),
                        snap.MedicalRecords.Select(m => new MedicalRecordResponse(
                            m.Id, m.PatientId, m.DoctorId, m.AppointmentId,
                            m.DiagnosisCode, m.DiagnosisSummary, m.ClinicalNotes, m.VitalsJson, m.CreatedAtUtc)).ToArray(),
                        snap.Prescriptions.Select(pr => PrescriptionService.Map(pr, null)).ToArray(),
                        snap.Attachments.Select(ImagingService.Map).ToArray(),
                        snap.Invoices.Select(PaymentService.MapInvoice).ToArray());
                },
                expiration: TimeSpan.FromMinutes(5),
                tags: [CacheKeys.ClinicTag(clinicId), CacheKeys.PatientTag(patientId)],
                ct: ct);

            return cached is null
                ? Result<PatientHistoryResponse>.NotFound($"Patient '{patientId}' was not found.")
                : Result<PatientHistoryResponse>.Success(cached);
        }
    }
}
