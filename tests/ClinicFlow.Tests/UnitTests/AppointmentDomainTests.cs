using ClinicFlow.Domain.Entities;
using ClinicFlow.Domain.Enums;
using ClinicFlow.Domain.Exceptions;

namespace ClinicFlow.Tests.UnitTests;

public sealed class AppointmentDomainTests
{
    [Fact]
    public void Constructor_Throws_WhenEndBeforeStart()
    {
        var start = DateTimeOffset.UtcNow.AddHours(2);
        var end = start.AddMinutes(-30);

        Assert.Throws<DomainException>(() =>
            new Appointment(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), start, end, "Checkup"));
    }

    [Fact]
    public void TransitionTo_ValidWorkflow_Succeeds()
    {
        var start = DateTimeOffset.UtcNow.AddHours(1);
        var appt = new Appointment(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), start, start.AddMinutes(30), "Follow-up");

        appt.TransitionTo(AppointmentStatus.CheckedIn);
        appt.TransitionTo(AppointmentStatus.InProgress);
        appt.TransitionTo(AppointmentStatus.Completed, "Vitals normal.");

        Assert.Equal(AppointmentStatus.Completed, appt.Status);
        Assert.Equal("Vitals normal.", appt.Notes);
    }

    [Fact]
    public void TransitionTo_InvalidJump_ThrowsDomainException()
    {
        var start = DateTimeOffset.UtcNow.AddHours(1);
        var appt = new Appointment(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), start, start.AddMinutes(30), "Consult");

        Assert.Throws<DomainException>(() => appt.TransitionTo(AppointmentStatus.Completed));
    }
}
