using System.ComponentModel.DataAnnotations;

namespace BashaHishab.Web.ViewModels.Accounts;

public sealed class LoginForm
{
    [Required] public string Identifier { get; set; } = string.Empty;
    [Required, DataType(DataType.Password)] public string Password { get; set; } = string.Empty;
    public string? ReturnUrl { get; set; }
}

public sealed class RegistrationForm
{
    [Required, StringLength(120)] public string FullName { get; set; } = string.Empty;
    [Required] public string PhoneNumber { get; set; } = string.Empty;
    [StringLength(256)] public string? Email { get; set; }
    [Required, DataType(DataType.Password)] public string Password { get; set; } = string.Empty;
    [Required, DataType(DataType.Password), Compare(nameof(Password))] public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class PasswordChangeForm
{
    [Required, DataType(DataType.Password)] public string CurrentPassword { get; set; } = string.Empty;
    [Required, DataType(DataType.Password)] public string NewPassword { get; set; } = string.Empty;
    [Required, DataType(DataType.Password), Compare(nameof(NewPassword))] public string ConfirmPassword { get; set; } = string.Empty;
}
