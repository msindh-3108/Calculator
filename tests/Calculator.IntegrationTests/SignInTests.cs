using System.Net;
using Calculator.Web.Data;
using Microsoft.AspNetCore.Identity;
using NUnit.Framework;

namespace Calculator.IntegrationTests;

[TestFixture]
public sealed class SignInTests : AppTestBase
{
    [Test]
    public async Task CalculatorRequiresThePasscode()
    {
        var response = await App.NewBrowser().GetAsync("/");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location!.PathAndQuery, Is.EqualTo("/Login?ReturnUrl=%2F"));
    }

    [Test]
    public async Task CorrectPasscodeOpensTheCalculator()
    {
        var browser = App.NewBrowser();

        var response = await browser.UnlockAsync();

        Assert.That(response.Headers.Location!.OriginalString, Is.EqualTo("/"));
        var page = await browser.GetAsync("/");
        Assert.That(page.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(page.Headers.CacheControl!.NoStore, Is.True);
        Assert.That(await browser.HtmlAsync("/"), Does.Contain("id=\"calculator-app\""));
        Assert.That((await browser.GetAsync("/Login")).Headers.Location!.OriginalString, Is.EqualTo("/"));
    }

    [TestCase("/?from=test", "/?from=test")]
    [TestCase("https://example.com/", "/")]
    [TestCase("//example.com/", "/")]
    public async Task FollowsOnlyLocalReturnUrls(string returnUrl, string expected)
    {
        var response = await App.NewBrowser().UnlockAsync(url: $"/Login?ReturnUrl={Uri.EscapeDataString(returnUrl)}");

        Assert.That(response.Headers.Location!.OriginalString, Is.EqualTo(expected));
    }

    [Test]
    public async Task EmptyPasscodeIsRejected()
    {
        var response = await App.NewBrowser().UnlockAsync("");

        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("Enter the passcode."));
    }

    [Test]
    public async Task ThreeWrongAttemptsLockTheForm()
    {
        var browser = App.NewBrowser();

        var first = await (await browser.UnlockAsync("wrong-1")).Content.ReadAsStringAsync();
        var second = await (await browser.UnlockAsync("wrong-2")).Content.ReadAsStringAsync();
        var locking = await browser.UnlockAsync("wrong-3");

        Assert.That(first, Does.Contain("Wrong passcode. 2 attempts left."));
        Assert.That(second, Does.Contain("Wrong passcode. 1 attempt left."));

        // Redirected, so that refreshing the locked page does not resend the form.
        Assert.That(locking.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(locking.Headers.Location!.OriginalString, Is.EqualTo("/Login"));
        var locked = await browser.HtmlAsync("/Login");
        Assert.That(locked, Does.Contain("Try again in 1 minute.").And.Contain("disabled=\"disabled\""));
        Assert.That(locked, Does.Contain("http-equiv=\"refresh\""));

        // Even the right passcode is refused while locked.
        Assert.That((await browser.UnlockAsync()).Headers.Location!.OriginalString, Is.EqualTo("/Login"));
        Assert.That((await browser.GetAsync("/")).StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
    }

    [Test]
    public async Task LockExpiresAndTheCountStartsAgain()
    {
        var browser = App.NewBrowser();
        for (var i = 0; i < 3; i++) await browser.UnlockAsync("wrong");
        await App.WithUsersAsync(async users =>
        {
            var account = (await users.FindByNameAsync(AccessPasscode.AccountName))!;
            await users.SetLockoutEndDateAsync(account, DateTimeOffset.UtcNow.AddSeconds(-1));
        });

        Assert.That(await browser.HtmlAsync("/Login"), Does.Not.Contain("Too many wrong attempts."));
        var wrong = await (await browser.UnlockAsync("wrong")).Content.ReadAsStringAsync();
        Assert.That(wrong, Does.Contain("2 attempts left."));
    }

    [Test]
    public async Task MissingAccountFailsSafely()
    {
        var browser = App.NewBrowser();
        await App.WithUsersAsync(async users =>
            await users.DeleteAsync((await users.FindByNameAsync(AccessPasscode.AccountName))!));

        Assert.That(await browser.HtmlAsync("/Login"), Does.Not.Contain("Too many wrong attempts."));
        var response = await browser.UnlockAsync();
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("Wrong passcode."));
    }

    [Test]
    public async Task LockButtonEndsAccess()
    {
        var browser = App.NewBrowser();
        await browser.SignInAsync();

        // A link or image must not be able to sign the user out.
        Assert.That((await browser.GetAsync("/Logout")).Headers.Location!.OriginalString, Is.EqualTo("/"));
        Assert.That((await browser.GetAsync("/")).StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var response = await browser.PostFormAsync("/Logout", new(), formPage: "/");

        Assert.That(response.Headers.Location!.OriginalString, Is.EqualTo("/Login"));
        Assert.That((await browser.GetAsync("/")).StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
    }

    [Test]
    public Task StoresTheConfiguredHashAndReplacesItWhenItChanges() => App.WithUsersAsync(async users =>
    {
        async Task<string> StoredAsync() => (await users.FindByNameAsync(AccessPasscode.AccountName))!.PasswordHash!;

        Assert.That(await StoredAsync(), Is.EqualTo(TestApp.PasscodeHash));

        // No setting, or the same one, leaves the stored hash alone.
        await AccessPasscode.SeedAsync(users, null);
        await AccessPasscode.SeedAsync(users, TestApp.PasscodeHash);
        Assert.That(await StoredAsync(), Is.EqualTo(TestApp.PasscodeHash));

        await AccessPasscode.SeedAsync(users, TestApp.Hash("another-passcode"));
        var account = (await users.FindByNameAsync(AccessPasscode.AccountName))!;
        Assert.That(await users.CheckPasswordAsync(account, "another-passcode"), Is.True);
        Assert.That(await users.CheckPasswordAsync(account, TestApp.Passcode), Is.False);
    });

    [Test]
    public Task RefusesToStartWithoutAPasscode() => App.WithUsersAsync(async users =>
    {
        await users.DeleteAsync((await users.FindByNameAsync(AccessPasscode.AccountName))!);

        Assert.ThrowsAsync<InvalidOperationException>(() => AccessPasscode.SeedAsync(users, " "));

        users.UserValidators.Add(new Rejecting());
        var error = Assert.ThrowsAsync<InvalidOperationException>(
            () => AccessPasscode.SeedAsync(users, TestApp.PasscodeHash));
        Assert.That(error!.Message, Does.Contain("Rejected for the test."));
    });

    private sealed class Rejecting : IUserValidator<IdentityUser>
    {
        public Task<IdentityResult> ValidateAsync(UserManager<IdentityUser> manager, IdentityUser user) =>
            Task.FromResult(IdentityResult.Failed(new IdentityError { Description = "Rejected for the test." }));
    }
}
