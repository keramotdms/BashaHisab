using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Tenancies;

namespace BashaHishab.Application.Common;

internal sealed class Rules
{
    private readonly List<ValidationIssue> _issues = [];

    internal void Require(bool condition, string field, string code, string message,
        ValidationIssueKind kind = ValidationIssueKind.Input)
    {
        if (!condition) _issues.Add(new(field, code, message, kind));
    }

    internal void Text(string? value, string field, int? maximum = null, bool required = true)
    {
        Require(!required || !string.IsNullOrWhiteSpace(value), field, "required", "A nonblank value is required.");
        Require(value is null || maximum is null || value.Length <= maximum, field, "length", "The value exceeds the documented maximum length.");
    }

    internal void Id(long value, string field) => Require(value > 0, field, "identifier", "A positive identifier is required.");
    internal void Date(DateOnly? value, string field) => Require(value.HasValue, field, "required", "A date is required.");
    internal void Known<T>(T value, string field) where T : struct, Enum =>
        Require(Enum.IsDefined(value), field, "value", "Use a confirmed value.");

    internal void Money(decimal? amount, string field, bool positive = true, bool storedAmount = true)
    {
        Require(amount.HasValue, field, "required", "An amount is required.");
        if (amount is not { } value) return;
        Require(positive ? value > 0 : value >= 0, field, "amount", positive ? "Amount must be positive." : "Amount cannot be negative.");
        Require(decimal.Round(value, 2) == value, field, "precision", "Amounts support at most two decimal places.");
        if (storedAmount) Require(value <= 9999999999.99m, field, "storage", "Amount exceeds DECIMAL(12,2) storage.");
    }

    internal void Actor(BusinessActor actor, params AccountRole[] permitted)
    {
        Require(!string.IsNullOrWhiteSpace(actor.UserId) && Enum.IsDefined(actor.Role)
            && actor.Approval == AccountApproval.Approved && actor.IsEnabled, "Actor", "account",
            "An approved and enabled account is required.", ValidationIssueKind.Forbidden);
        Require(permitted.Contains(actor.Role), "Actor", "role", "This role cannot perform the operation.", ValidationIssueKind.Forbidden);
    }

    internal void Member(bool condition) => Require(condition, "Actor", "membership",
        "The actor must belong to the relevant business record.", ValidationIssueKind.Forbidden);

    internal void Active(TenancyStatus status)
    {
        Known(status, "TenancyStatus");
        if (status is TenancyStatus.Pending or TenancyStatus.Closed)
            Require(false, "TenancyStatus", "readOnly", "Pending and Closed tenancies are read-only for this operation.", ValidationIssueKind.BusinessRule);
    }

    internal ValidationResult Result() => new(_issues.ToArray());
}
