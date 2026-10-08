using BashaHishab.Application.Common;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Billing;

namespace BashaHishab.Application.Billing;

public sealed class BillingValidationService : IBillingValidationService
{
    public ValidationResult ValidateBill(BillRequest request, BillingContext context, BusinessActor actor)
    {
        var rules = new Rules();
        TenancyAccess.Landlord(rules, context.Tenancy, actor);
        rules.Active(context.Tenancy.Status);
        rules.Id(request.TenancyId, nameof(request.TenancyId));
        rules.Require(request.TenancyId == context.Tenancy.TenancyId, "TenancyId", "context", "Tenancy context does not match.", ValidationIssueKind.BusinessRule);
        rules.Date(request.BillingMonth, nameof(request.BillingMonth));
        rules.Date(request.DueDate, nameof(request.DueDate));
        rules.Require(request.BillingMonth is null || request.BillingMonth.Value.Day == 1, "BillingMonth", "month", "Billing month must use its first day.");
        rules.Require(!context.MonthlyBillAlreadyExists, "BillingMonth", "duplicate", "A bill already exists for this tenancy/month.", ValidationIssueKind.BusinessRule);
        rules.Require(request.Lines is { Count: > 0 } && request.Lines.Any(x => x?.Type == ChargeType.Rent), "Lines", "rent", "At least one rent line is required.");
        if (request.Lines is { } lines)
        {
            foreach (var line in lines)
            {
                if (line is null)
                {
                    rules.Require(false, "Lines", "required", "A charge line cannot be null.");
                    continue;
                }
                rules.Known(line.Type, "Lines.Type");
                rules.Text(line.Description, "Lines.Description", 160);
                rules.Money(line.Amount, "Lines.Amount", positive: false);
            }
        }
        return rules.Result();
    }

    public BillBalanceResponse CalculateBalance(BillBalanceRequest request)
    {
        var rules = new Rules();
        rules.Money(request.Total, "Total", positive: false, storedAmount: false);
        rules.Money(request.Applied, "Applied", positive: false, storedAmount: false);
        rules.Require(request.Applied <= request.Total, "Applied", "overallocated", "Applied amounts cannot exceed the bill total.", ValidationIssueKind.BusinessRule);
        var validation = rules.Result();
        if (!validation.IsValid) return new(validation, null, null, null);
        var outstanding = request.Total - request.Applied;
        var paymentState = outstanding == 0 ? BillPaymentState.Paid
            : request.Applied == 0 ? BillPaymentState.Unpaid : BillPaymentState.PartiallyPaid;
        var dueState = outstanding > 0 && request.DueDate < request.BusinessDate ? BillDueState.Overdue : BillDueState.NotOverdue;
        return new(validation, outstanding, paymentState, dueState);
    }
}
