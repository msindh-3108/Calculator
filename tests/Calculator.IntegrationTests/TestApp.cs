using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Calculator.Core;
using Calculator.Web.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace Calculator.IntegrationTests;

/// <summary>The real application against a throwaway SQLite database.</summary>
internal sealed class TestApp(string environment = "Development") : WebApplicationFactory<Program>
{
    // Generated for each run, and used only in the temporary test database.
    public static readonly string Passcode = Guid.NewGuid().ToString("N");
    public static readonly string PasscodeHash = Hash(Passcode);

    public static string Hash(string passcode) =>
        new PasswordHasher<IdentityUser>().HashPassword(new IdentityUser(), passcode);

    private readonly string database = Path.Combine(Path.GetTempPath(), $"calculator-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={database}");
        builder.UseSetting(AccessPasscode.ConfigurationKey, PasscodeHash);
    }

    public Browser NewBrowser() => new(CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false
    }));

    /// <summary>Runs code against the application's own services.</summary>
    public async Task WithUsersAsync(Func<UserManager<IdentityUser>, Task> action)
    {
        using var scope = Services.CreateScope();
        await action(scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>());
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        File.Delete(database);
    }
}

/// <summary>A cookie-keeping client that behaves like the browser pages and script.</summary>
internal sealed partial class Browser(HttpClient client)
{
    public const string Api = "/api/calculations";

    private string? apiToken;

    public Task<HttpResponseMessage> GetAsync(string url) => client.GetAsync(url);

    public async Task<string> HtmlAsync(string url) =>
        WebUtility.HtmlDecode(await client.GetStringAsync(url));

    public async Task<HttpResponseMessage> PostFormAsync(
        string url, Dictionary<string, string> fields, string? formPage = null)
    {
        var body = new Dictionary<string, string>(fields)
        {
            ["__RequestVerificationToken"] = await TokenAsync(formPage ?? url)
        };
        return await client.PostAsync(url, new FormUrlEncodedContent(body));
    }

    public Task<HttpResponseMessage> PostWithoutTokenAsync(string url) =>
        client.PostAsync(url, new FormUrlEncodedContent(new Dictionary<string, string>()));

    public Task<HttpResponseMessage> UnlockAsync(string? passcode = null, string url = "/Login") =>
        PostFormAsync(url, new() { ["Passcode"] = passcode ?? TestApp.Passcode });

    public async Task SignInAsync()
    {
        await UnlockAsync();
        // The same route the Blazor client uses.
        apiToken = (await client.GetFromJsonAsync<AntiforgeryTokenResponse>($"{Api}/token"))!.Token;
    }

    public Task<HttpResponseMessage> CalculateAsync(string expression, string angleUnit = "Degrees") =>
        SendAsync(HttpMethod.Post, JsonContent.Create(new { expression, angleUnit }));

    public Task<HttpResponseMessage> SendAsync(HttpMethod method, HttpContent? content = null, bool withToken = true)
    {
        var request = new HttpRequestMessage(method, Api) { Content = content };
        if (withToken && apiToken is not null) request.Headers.Add("RequestVerificationToken", apiToken);
        return client.SendAsync(request);
    }

    private async Task<string> TokenAsync(string page) =>
        AntiforgeryToken().Match(await client.GetStringAsync(page)).Groups[1].Value;

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryToken();
}
