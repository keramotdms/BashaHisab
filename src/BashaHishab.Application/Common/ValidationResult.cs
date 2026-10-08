namespace BashaHishab.Application.Common;

public enum ValidationIssueKind { Input, BusinessRule, Forbidden, DecisionRequired }

public sealed record ValidationIssue(string Field, string Code, string Message, ValidationIssueKind Kind);

// A valid result is preflight validation, never proof of a committed operation.
public sealed record ValidationResult(IReadOnlyList<ValidationIssue> Issues)
{
    public bool IsValid => Issues.Count == 0;
    public bool RequiresDecision => Issues.Any(x => x.Kind == ValidationIssueKind.DecisionRequired);
}
