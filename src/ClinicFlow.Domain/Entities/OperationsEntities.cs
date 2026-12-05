using ClinicFlow.Domain.Common;
using ClinicFlow.Domain.Enums;
using ClinicFlow.Domain.Exceptions;

namespace ClinicFlow.Domain.Entities;

public sealed class Invoice : AuditableEntity
{
    public Guid ClinicId { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid? AppointmentId { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal InsuranceCovered { get; private set; }
    public decimal AmountPaid { get; private set; }
    public decimal PatientResponsibility => Math.Max(0, Subtotal - InsuranceCovered);
    public decimal BalanceDue => Math.Max(0, PatientResponsibility - AmountPaid);
    public InvoiceStatus Status { get; private set; } = InvoiceStatus.Issued;
    public DateTimeOffset IssuedAtUtc { get; private set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? PaidAtUtc { get; private set; }

    public ICollection<Payment> Payments { get; private set; } = [];

    private Invoice() { }

    public Invoice(Guid clinicId, Guid patientId, Guid? appointmentId, decimal subtotal, decimal insuranceCovered)
    {
        if (subtotal < 0 || insuranceCovered < 0)
            throw new DomainException("INVALID_AMOUNT", "Invoice amounts must be non-negative.");

        ClinicId = clinicId;
        PatientId = patientId;
        AppointmentId = appointmentId;
        Subtotal = subtotal;
        InsuranceCovered = Math.Min(subtotal, insuranceCovered);
    }

    public void ApplyPayment(decimal amount)
    {
        if (amount <= 0)
            throw new DomainException("INVALID_PAYMENT", "Payment amount must be positive.");
        if (Status == InvoiceStatus.Voided)
            throw new DomainException("INVOICE_VOIDED", "Cannot pay a voided invoice.");

        AmountPaid += amount;
        if (AmountPaid >= PatientResponsibility)
        {
            Status = InvoiceStatus.Paid;
            PaidAtUtc = DateTimeOffset.UtcNow;
        }
        else
        {
            Status = InvoiceStatus.PartiallyPaid;
        }
    }

    public void RecordRefund(decimal amount)
    {
        if (amount <= 0 || amount > AmountPaid)
            throw new DomainException("INVALID_REFUND", "Refund amount exceeds paid balance.");

        AmountPaid -= amount;
        Status = AmountPaid == 0 ? InvoiceStatus.Issued : InvoiceStatus.PartiallyPaid;
        PaidAtUtc = null;
    }

    public void MarkPaid()
    {
        AmountPaid = PatientResponsibility;
        Status = InvoiceStatus.Paid;
        PaidAtUtc = DateTimeOffset.UtcNow;
    }
}

public sealed class Payment : AuditableEntity
{
    public Guid ClinicId { get; private set; }
    public Guid InvoiceId { get; private set; }
    public Guid PatientId { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentMethod Method { get; private set; }
    public PaymentStatus Status { get; private set; } = PaymentStatus.Completed;
    public string? TransactionReference { get; private set; }
    public string? IdempotencyKey { get; private set; }
    public DateTimeOffset PaidAtUtc { get; private set; } = DateTimeOffset.UtcNow;

    public Invoice Invoice { get; private set; } = null!;

    private Payment() { }

    public Payment(
        Guid clinicId,
        Guid invoiceId,
        Guid patientId,
        decimal amount,
        PaymentMethod method,
        string? transactionReference = null,
        string? idempotencyKey = null)
    {
        if (amount <= 0)
            throw new DomainException("INVALID_PAYMENT", "Payment amount must be positive.");

        ClinicId = clinicId;
        InvoiceId = invoiceId;
        PatientId = patientId;
        Amount = amount;
        Method = method;
        TransactionReference = transactionReference?.Trim();
        IdempotencyKey = string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim();
    }

    public void MarkRefunded() => Status = PaymentStatus.Refunded;
}

public sealed class PatientNotification : AuditableEntity
{
    public Guid ClinicId { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid? AppointmentId { get; private set; }
    public NotificationType Type { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public string? MetadataJson { get; private set; }
    public bool IsRead { get; private set; }
    public DateTimeOffset? ReadAtUtc { get; private set; }
    public DateTimeOffset SentAtUtc { get; private set; } = DateTimeOffset.UtcNow;

    private PatientNotification() { }

    public PatientNotification(
        Guid clinicId,
        Guid patientId,
        NotificationType type,
        string title,
        string message,
        Guid? appointmentId = null,
        string? metadataJson = null)
    {
        ClinicId = clinicId;
        PatientId = patientId;
        AppointmentId = appointmentId;
        Type = type;
        Title = title.Trim();
        Message = message.Trim();
        MetadataJson = metadataJson;
    }

    public void MarkRead()
    {
        IsRead = true;
        ReadAtUtc = DateTimeOffset.UtcNow;
    }
}

public sealed class InventoryItem : AuditableEntity
{
    public Guid ClinicId { get; private set; }
    public string Sku { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public int QuantityOnHand { get; private set; }
    public int ReorderThreshold { get; private set; }
    public decimal UnitPrice { get; private set; }
    public DateOnly? ExpiresOn { get; private set; }

    private InventoryItem() { }

    public InventoryItem(
        Guid clinicId,
        string sku,
        string name,
        string category,
        int quantityOnHand,
        int reorderThreshold,
        decimal unitPrice,
        DateOnly? expiresOn = null)
    {
        ClinicId = clinicId;
        Sku = sku.Trim().ToUpperInvariant();
        Name = name.Trim();
        Category = category.Trim();
        QuantityOnHand = quantityOnHand;
        ReorderThreshold = reorderThreshold;
        UnitPrice = unitPrice;
        ExpiresOn = expiresOn;
    }

    public void AdjustStock(int delta)
    {
        var next = QuantityOnHand + delta;
        if (next < 0)
            throw new DomainException("INSUFFICIENT_STOCK", $"Insufficient inventory for SKU '{Sku}'.");
        QuantityOnHand = next;
    }
}

public sealed class AuditLog : BaseEntity
{
    public DateTimeOffset TimestampUtc { get; init; } = DateTimeOffset.UtcNow;
    public Guid? ClinicId { get; init; }
    public Guid? UserId { get; init; }
    public string UserEmail { get; init; } = "system";
    public string Action { get; init; } = string.Empty;
    public string EntityName { get; init; } = string.Empty;
    public string EntityId { get; init; } = string.Empty;
    public string? ChangesJson { get; init; }
}
