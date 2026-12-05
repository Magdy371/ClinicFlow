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

public enum VisitType
{
    FirstVisit = 0,
    Revision = 1,
    Consultation = 2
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

public enum ImagingModality
{
    XRay = 0,
    CT = 1,
    MRI = 2,
    Ultrasound = 3,
    LabReport = 4,
    Other = 5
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

public enum PaymentMethod
{
    Cash = 0,
    Card = 1,
    Online = 2,
    Insurance = 3
}

public enum PaymentStatus
{
    Completed = 0,
    Refunded = 1,
    Failed = 2
}

public enum NotificationType
{
    AppointmentReminder = 0,
    RevisionWindowExpiring = 1,
    PrescriptionIssued = 2,
    ImagingReady = 3,
    PaymentReceived = 4,
    General = 5
}
