using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Advances;

namespace BashaHishab.Application.Advances;

public sealed class LedgerValidationService : ILedgerValidationService
{
    public ValidationResult ValidatePrepaid(PrepaidRequest request, LedgerContext context, BusinessActor actor)
    {
        var rules = Common(request.TenancyId, request.Amount, request.Note, request.IdempotencyKey, context, actor, request.Type == PrepaidEntryType.Refunded);
        rules.Known(request.Type, "Type");
        rules.Money(context.PrepaidBalance, "PrepaidBalance", positive: false, storedAmount: false);
        if (request.BillId is { } billId)
        {
            rules.Id(billId, "BillId");
            rules.Require(context.Bill is { } bill && bill.BillId == billId && bill.TenancyId == context.Tenancy.TenancyId,
                "BillId", "context", "Any supplied bill must belong to the same tenancy.", ValidationIssueKind.BusinessRule);
        }
        if (request.Type == PrepaidEntryType.Applied)
        {
            rules.Require(request.BillId.HasValue && context.Bill is not null, "BillId", "required", "Application requires an explicit target bill.");
            if (context.Bill is { } bill)
            {
                rules.Money(bill.Outstanding, "Outstanding", positive: false, storedAmount: false);
                rules.Require(request.Amount <= bill.Outstanding, "Amount", "excessBill", "Application cannot exceed current outstanding.", ValidationIssueKind.BusinessRule);
            }
        }
        if (request.Type is PrepaidEntryType.Applied or PrepaidEntryType.Refunded)
            rules.Require(request.Amount <= context.PrepaidBalance, "Amount", "excessPrepaid", "The prepaid balance cannot become negative.", ValidationIssueKind.BusinessRule);
        return rules.Result();
    }

    public ValidationResult ValidateDeposit(DepositRequest request, LedgerContext context, BusinessActor actor)
    {
        var rules = Common(request.TenancyId, request.Amount, request.Note, request.IdempotencyKey, context, actor, request.Type == DepositEntryType.Refunded);
        rules.Known(request.Type, "Type");
        rules.Money(context.DepositBalance, "DepositBalance", positive: false, storedAmount: false);
        if (request.Type == DepositEntryType.Refunded)
            rules.Require(request.Amount <= context.DepositBalance, "Amount", "excessDeposit", "The deposit balance cannot become negative.", ValidationIssueKind.BusinessRule);
        return rules.Result();
    }

    private static Rules Common(long id, decimal? amount, string? note, Guid key, LedgerContext context, BusinessActor actor, bool refund)
    {
        var rules = new Rules();
        TenancyAccess.Landlord(rules, context.Tenancy, actor);
        if (!(refund && context.Tenancy.Status == BashaHishab.Domain.Tenancies.TenancyStatus.Closed)) rules.Active(context.Tenancy.Status);
        rules.Id(id, "TenancyId");
        rules.Require(id == context.Tenancy.TenancyId, "TenancyId", "context", "Tenancy context does not match.", ValidationIssueKind.BusinessRule);
        rules.Money(amount, "Amount");
        rules.Text(note, "Note", 255, required: false);
        rules.Require(key != Guid.Empty, "IdempotencyKey", "key", "A nonempty UUID command key is required.");
        return rules;
    }
}
