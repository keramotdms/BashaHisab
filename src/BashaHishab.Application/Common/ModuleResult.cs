namespace BashaHishab.Application.Common;

public sealed record ModuleResult<T>(T? Data, ValidationResult Validation, bool NotFound = false)
{
    public bool Succeeded => !NotFound && Validation.IsValid;
    public static ModuleResult<T> Success(T data) => new(data, new([]));
    public static ModuleResult<T> Missing() => new(default, new([]), true);
    public static ModuleResult<T> Failure(ValidationResult validation) => new(default, validation);
}

public sealed record ModulePage<T>(IReadOnlyList<T> Items, long Total, int Page);

public static class ModuleRules
{
    public static ValidationResult Page(int page) => page is >= 1 and <= 1000000 ? new([])
        : Error("Page", "page", "Choose a page between 1 and 1000000.");
    public static ValidationResult Error(string field, string code, string message,
        ValidationIssueKind kind = ValidationIssueKind.Input) => new([new(field, code, message, kind)]);
    public static ValidationResult Stale(string? expected, byte[] actual)
    {
        try
        {
            return expected is not null && Convert.FromBase64String(expected).SequenceEqual(actual) ? new([])
                : Error("ExpectedVersion", "stale", "This record changed. Reload before trying again.", ValidationIssueKind.BusinessRule);
        }
        catch (FormatException) { return Error("ExpectedVersion", "version", "A valid record version is required."); }
    }
}
