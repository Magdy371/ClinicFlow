using ClinicFlow.Domain.Entities;
using ClinicFlow.Domain.Enums;

namespace ClinicFlow.Tests.UnitTests;

public sealed class OutpatientFeaturesTests
{
    [Fact]
    public void CompletedFirstVisit_OpensRevisionWindow_AndValidatesEligibility()
    {
        var start = DateTimeOffset.UtcNow.AddHours(-1);
        var appt = new Appointment(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), start, start.AddMinutes(30), "Initial consult");

        appt.TransitionTo(AppointmentStatus.CheckedIn);
        appt.TransitionTo(AppointmentStatus.InProgress);
        appt.TransitionTo(AppointmentStatus.Completed);
        appt.OpenRevisionWindow(7);

        Assert.True(appt.IsRevisionEligible(DateTimeOffset.UtcNow.AddDays(3)));
        Assert.False(appt.IsRevisionEligible(DateTimeOffset.UtcNow.AddDays(10)));
    }

    [Fact]
    public void Invoice_TracksPartialPayment_FullPayment_AndRefund()
    {
        var invoice = new Invoice(Guid.CreateVersion7(), Guid.CreateVersion7(), null, subtotal: 500m, insuranceCovered: 100m);
        Assert.Equal(400m, invoice.PatientResponsibility);

        invoice.ApplyPayment(150m);
        Assert.Equal(InvoiceStatus.PartiallyPaid, invoice.Status);
        Assert.Equal(250m, invoice.BalanceDue);

        invoice.ApplyPayment(250m);
        Assert.Equal(InvoiceStatus.Paid, invoice.Status);
        Assert.Equal(0m, invoice.BalanceDue);

        invoice.RecordRefund(100m);
        Assert.Equal(InvoiceStatus.PartiallyPaid, invoice.Status);
        Assert.Equal(100m, invoice.BalanceDue);
    }
}
