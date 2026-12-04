using System.ComponentModel.DataAnnotations;
using Calculator.Web.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Calculator.Web.Pages;

public sealed class LoginModel(SignInManager<IdentityUser> signIn, UserManager<IdentityUser> users) : PageModel
{
    [BindProperty, Required(ErrorMessage = "Enter the passcode."), StringLength(128), DataType(DataType.Password)]
    public string Passcode { get; set; } = "";

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    /// <summary>Seconds until another attempt is allowed; 0 when not locked out.</summary>
    public int LockedSeconds { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (signIn.IsSignedIn(User))
        {
            return RedirectToPage("/Index");
        }

        // Reloading the page must not make the form look usable again.
        LockedSeconds = await GetLockedSecondsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await signIn.PasswordSignInAsync(
            AccessPasscode.AccountName, Passcode, isPersistent: false, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            // Only follow local URLs, to prevent open redirects.
            return Url.IsLocalUrl(ReturnUrl) ? LocalRedirect(ReturnUrl) : RedirectToPage("/Index");
        }

        if (result.IsLockedOut)
        {
            // Redirect, so that refreshing the locked page never asks to resend the form.
            return RedirectToPage(new { ReturnUrl });
        }

        var left = await GetAttemptsLeftAsync();
        ModelState.AddModelError("", $"Wrong passcode. {left} {(left == 1 ? "attempt" : "attempts")} left.");
        return Page();
    }

    private async Task<int> GetAttemptsLeftAsync()
    {
        var account = await users.FindByNameAsync(AccessPasscode.AccountName);
        var failed = account is null ? 0 : await users.GetAccessFailedCountAsync(account);
        return users.Options.Lockout.MaxFailedAccessAttempts - failed;
    }

    private async Task<int> GetLockedSecondsAsync()
    {
        var account = await users.FindByNameAsync(AccessPasscode.AccountName);
        var lockedUntil = account is null ? null : await users.GetLockoutEndDateAsync(account);
        var remaining = (lockedUntil - DateTimeOffset.UtcNow)?.TotalSeconds ?? 0;
        return (int)Math.Ceiling(Math.Max(0, remaining));
    }
}
