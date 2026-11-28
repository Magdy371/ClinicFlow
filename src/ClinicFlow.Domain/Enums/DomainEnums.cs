namespace ClinicFlow.Domain.Enums;

public enum AppointmentStatus
{
    Scheduled = 0,
    CheckedIn = 1,
    InProgress = 2,
    Completed = 3,
    Cancelled = 4,
    NoShow = 5
}

public enum Gender
{
    Unspecified = 0,
    Female = 1,
    Male = 2,
    Other = 3
}

public enum PrescriptionStatus
{
    Active = 0,
    Dispensed = 1,
    Completed = 2,
    Cancelled = 3
}

public enum LabOrderStatus
{
    Ordered = 0,
    SampleCollected = 1,
    Processing = 2,
    Completed = 3,
    Cancelled = 4
}

public enum InvoiceStatus
{
    Draft = 0,
    Issued = 1,
    InsurancePending = 2,
    PartiallyPaid = 3,
    Paid = 4,
    Voided = 5
}
