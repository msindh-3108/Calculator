using Microsoft.AspNetCore.Identity;

namespace Calculator.Web.Data;

/// <summary>
/// The single passcode that opens the calculator. Only its salted hash is configured and
/// stored, held by one built-in Identity account so that lockout applies.
/// </summary>
public static class AccessPasscode
{
    public const string AccountName = "passcode@local";
    public const string ConfigurationKey = "Calculator:PasscodeHash";

    /// <summary>Stores the configured hash, replacing the stored one if it has changed.</summary>
    public static async Task SeedAsync(UserManager<IdentityUser> users, string? passcodeHash)
    {
        var account = await users.FindByNameAsync(AccountName);
        if (string.IsNullOrWhiteSpace(passcodeHash))
        {
            if (account is not null) return;
            throw new InvalidOperationException($"Set {ConfigurationKey} before the first start.");
        }

        if (account is null)
        {
            Check(await users.CreateAsync(new IdentityUser { UserName = AccountName, PasswordHash = passcodeHash }));
        }
        else if (account.PasswordHash != passcodeHash)
        {
            account.PasswordHash = passcodeHash;
            Check(await users.UpdateSecurityStampAsync(account));
        }
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "Could not store the passcode: " + string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
