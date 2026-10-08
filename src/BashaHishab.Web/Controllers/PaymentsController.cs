using BashaHishab.Application.Accounts;
using BashaHishab.Application.Billing;
using BashaHishab.Application.Payments;
using BashaHishab.Domain.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BashaHishab.Web.Controllers;

[Authorize(Policy = AccountPermissions.Business), Route("payments")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class PaymentsController(IPaymentService service, IBillingService bills) : ModuleController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(int page = 1, CancellationToken cancellationToken = default) => Show(await service.ListAsync(page, cancellationToken), "~/Views/Payments/Index.cshtml");
    [HttpGet("submit/{billId:long}")]
    public async Task<IActionResult> Submit(long billId, CancellationToken cancellationToken)
    {
        var result = await bills.GetAsync(billId, cancellationToken);
        if (result.Succeeded && result.Data!.Bill.TenancyStatus != "Active") return RedirectToAction("Details", "Billing", new { id = billId });
        return Show(result, "~/Views/Payments/Submit.cshtml");
    }
    [HttpPost("submit/{billId:long}")]
    public async Task<IActionResult> Submit(long billId, long tenancyId, decimal? amount, DateOnly? paymentDate, PaymentMethod method, string? referenceNote, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return InvalidForm();
        var result = await service.SubmitAsync(new(tenancyId, billId, amount, paymentDate, method, referenceNote), cancellationToken);
        return result.Succeeded ? RedirectToAction(nameof(Index)) : Failure(result);
    }
    [HttpPost("{id:long}/review")]
    public async Task<IActionResult> Review(long id, bool confirm, string? note, Guid idempotencyKey, string expectedVersion, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return InvalidForm();
        var result = await service.ReviewAsync(id, confirm, note, idempotencyKey, expectedVersion, cancellationToken);
        return result.Succeeded ? RedirectToAction(nameof(Index)) : Failure(result);
    }
    [HttpGet("{id:long}/receipt")]
    public async Task<IActionResult> Receipt(long id, CancellationToken cancellationToken) => Show(await service.ReceiptAsync(id, cancellationToken), "~/Views/Payments/Receipt.cshtml");
}
