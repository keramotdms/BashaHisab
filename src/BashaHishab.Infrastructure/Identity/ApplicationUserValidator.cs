using BashaHishab.Application.Accounts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Identity;

// In addition to the framework validator: optional email cannot use RequireUniqueEmail,
// because that framework flag would also require a non-null email.
public sealed class ApplicationUserValidator : IUserValidator<ApplicationUser>
{
    public async Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user)
    {
        var errors = new List<IdentityError>();
        void Invalid(string code, string message) => errors.Add(new() { Code = code, Description = message });
        if (string.IsNullOrWhiteSpace(user.FullName) || user.FullName.Length > 120) Invalid("FullName", "Full name is required and must not exceed 120 characters.");
        if (AccountIdentityRules.MapActor(user.Id, user.PrimaryRole, user.ApprovalStatus, user.IsEnabled) is null) Invalid("AccountState", "Invalid account role or approval state.");
        if (AccountIdentityRules.CanonicalPhone(user.PhoneNumber) != user.PhoneNumber || user.PhoneNumber is null)
            Invalid("PhoneNumber", "Phone number must be in canonical international form.");
        else if (await manager.Users.AnyAsync(x => x.PhoneNumber == user.PhoneNumber && x.Id != user.Id))
            Invalid("DuplicatePhone", "The phone number is already registered.");
        if (!AccountIdentityRules.ValidEmail(user.Email) || user.Email != AccountIdentityRules.OptionalEmail(user.Email))
            Invalid("Email", "Invalid optional email address.");
        else if (user.Email is not null)
        {
            var existing = await manager.FindByEmailAsync(user.Email);
            if (existing is not null && existing.Id != user.Id) Invalid("DuplicateEmail", "The email address is already registered.");
        }
        return errors.Count == 0 ? IdentityResult.Success : IdentityResult.Failed(errors.ToArray());
    }
}
