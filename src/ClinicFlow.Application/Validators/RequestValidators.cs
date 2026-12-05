using ClinicFlow.Application.DTOs;
using FluentValidation;

namespace ClinicFlow.Application.Validators
{
    public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
    {
        public LoginRequestValidator()
        {
            RuleFor(x => x.Email).NotEmpty().EmailAddress();
            RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        }
    }

    public sealed class CreatePatientRequestValidator : AbstractValidator<CreatePatientRequest>
    {
        public CreatePatientRequestValidator()
        {
            RuleFor(x => x.MedicalRecordNumber).NotEmpty().MaximumLength(32);
            RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
            RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
            RuleFor(x => x.DateOfBirth).LessThanOrEqualTo(DateOnly.FromDateTime(DateTime.UtcNow));
            RuleFor(x => x.Phone).NotEmpty().MaximumLength(30);
            RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        }
    }

    public sealed class ScheduleAppointmentRequestValidator : AbstractValidator<ScheduleAppointmentRequest>
    {
        public ScheduleAppointmentRequestValidator()
        {
            RuleFor(x => x.PatientId).NotEmpty();
            RuleFor(x => x.DoctorId).NotEmpty();
            RuleFor(x => x.ScheduledStartUtc).GreaterThan(DateTimeOffset.UtcNow.AddMinutes(-5));
            RuleFor(x => x.ScheduledEndUtc).GreaterThan(x => x.ScheduledStartUtc);
            RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
        }
    }

    public sealed class CreateMedicalRecordRequestValidator : AbstractValidator<CreateMedicalRecordRequest>
    {
        public CreateMedicalRecordRequestValidator()
        {
            RuleFor(x => x.PatientId).NotEmpty();
            RuleFor(x => x.DoctorId).NotEmpty();
            RuleFor(x => x.DiagnosisCode).NotEmpty().MaximumLength(32);
            RuleFor(x => x.DiagnosisSummary).NotEmpty().MaximumLength(500);
            RuleFor(x => x.ClinicalNotes).NotEmpty().MaximumLength(4000);
        }
    }
}
