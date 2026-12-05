using ClinicFlow.Application.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicFlow.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
            services.AddScoped<AuthService>();
            services.AddScoped<RbacService>();
            services.AddScoped<PatientService>();
            services.AddScoped<PatientHistoryService>();
            services.AddScoped<AppointmentService>();
            services.AddScoped<MedicalRecordService>();
            services.AddScoped<PrescriptionService>();
            services.AddScoped<ImagingService>();
            services.AddScoped<PaymentService>();
            services.AddScoped<NotificationService>();
            return services;
        }
    }
}
