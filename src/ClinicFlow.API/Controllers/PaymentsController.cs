using ClinicFlow.API.Extensions;
using ClinicFlow.Application.DTOs;
using ClinicFlow.Application.Interfaces;
using ClinicFlow.Application.Services;
using ClinicFlow.Domain.Constants;
using Microsoft.AspNetCore.Mvc;

namespace ClinicFlow.API.Controllers;

[ApiController]
[Route("api/v1/clinics/{clinicId:guid}/payments")]
public sealed class PaymentsController(
    PaymentService paymentService,
    ICurrentUserService currentUser) : ControllerBase
{
    [RequirePermission(Permissions.BillingRead)]
    [HttpGet("patients/{patientId:guid}/invoices")]
    public async Task<IActionResult> GetPatientInvoices(Guid clinicId, Guid patientId, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        return (await paymentService.GetPatientInvoicesAsync(clinicId, patientId, ct)).ToActionResult(this);
    }

    [RequirePermission(Permissions.BillingRead)]
    [HttpGet("revenue/daily")]
    public async Task<IActionResult> GetDailyRevenue(Guid clinicId, [FromQuery] DateOnly date, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        return (await paymentService.GetDailyRevenueAsync(clinicId, date, ct)).ToActionResult(this);
    }

    [RequirePermission(Permissions.BillingManage)]
    [HttpPost("invoices")]
    public async Task<IActionResult> CreateInvoice(Guid clinicId, [FromBody] CreateInvoiceRequest req, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        return (await paymentService.CreateInvoiceAsync(clinicId, req, ct))
            .ToActionResult(this, i => Created($"/api/v1/clinics/{clinicId}/payments/invoices/{i.Id}", i));
    }

    [RequirePermission(Permissions.BillingManage)]
    [HttpPost("invoices/{invoiceId:guid}/pay")]
    public async Task<IActionResult> RecordPayment(
        Guid clinicId, Guid invoiceId, [FromBody] RecordPaymentRequest req, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        return (await paymentService.RecordPaymentAsync(clinicId, invoiceId, req, ct)).ToActionResult(this);
    }

    [RequirePermission(Permissions.BillingManage)]
    [HttpPost("{paymentId:guid}/refund")]
    public async Task<IActionResult> RefundPayment(Guid clinicId, Guid paymentId, CancellationToken ct)
    {
        if (!currentUser.CanAccessClinic(clinicId)) return Forbid();
        return (await paymentService.RefundPaymentAsync(clinicId, paymentId, ct)).ToActionResult(this);
    }
}
