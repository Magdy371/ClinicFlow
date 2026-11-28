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
    public decimal PatientResponsibility => Math.Max(0, Subtotal - InsuranceCovered);
    public InvoiceStatus Status { get; private set; } = InvoiceStatus.Issued;
    public DateTimeOffset IssuedAtUtc { get; private set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? PaidAtUtc { get; private set; }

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

    public void MarkPaid()
    {
        Status = InvoiceStatus.Paid;
        PaidAtUtc = DateTimeOffset.UtcNow;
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

/// <summary>
/// Append-only HIPAA/compliance audit log entry persisted automatically by EF Core interceptor.
/// </summary>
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
