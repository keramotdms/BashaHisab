using System.ComponentModel.DataAnnotations;
using BashaHishab.Application.Administration;

namespace BashaHishab.Web.ViewModels.Administration;

public sealed class AccountApprovalForm
{
    [Required] public string ExpectedConcurrencyStamp { get; set; } = string.Empty;
}

public sealed class AccountEnabledForm
{
    [Required] public string ExpectedConcurrencyStamp { get; set; } = string.Empty;
    [Required, StringLength(500)] public string Reason { get; set; } = string.Empty;
}

public sealed record AccountAdministrationDetailViewModel(AccountDetail Detail, AccountHistoryPage History, AccountEnabledForm Form);
