using System.Net;
using Calculator.Core;
using Calculator.Web.Data;
using Calculator.Web.Infrastructure;
using Calculator.Web.Pages;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Calculator.IntegrationTests;

[TestFixture]
public sealed class InfrastructureTests : AppTestBase
{
    [Test]
    public async Task SendsSecurityHeaders()
    {
        var response = await App.NewBrowser().GetAsync("/Login");

        Assert.That(response.Headers.GetValues("X-Content-Type-Options"), Does.Contain("nosniff"));
        Assert.That(response.Headers.GetValues("X-Frame-Options"), Does.Contain("DENY"));
        Assert.That(response.Headers.GetValues("Referrer-Policy"), Does.Contain("same-origin"));
        Assert.That(response.Headers.GetValues("Content-Security-Policy").Single(),
            Does.Contain("frame-ancestors 'none'"));
    }

    [Test]
    public async Task ServesTheBlazorClientWithoutHandWrittenScripts()
    {
        var browser = App.NewBrowser();
        await browser.SignInAsync();

        var page = await browser.HtmlAsync("/");
        var loader = await browser.GetAsync("/_framework/blazor.webassembly.js");
        var policy = (await browser.GetAsync("/")).Headers.GetValues("Content-Security-Policy").Single();

        Assert.That(page.Split("<script"), Has.Length.EqualTo(2));
        Assert.That(loader.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(policy, Does.Contain("script-src 'self' 'wasm-unsafe-eval';"));
    }

    [Test]
    public async Task UnknownPageShowsFriendly404()
    {
        var response = await App.NewBrowser().GetAsync("/nope");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("Page not found"));
    }

    [Test]
    public async Task RejectedFormShowsFriendlyError()
    {
        var response = await App.NewBrowser().PostWithoutTokenAsync("/Login");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("Your session may have expired."));
    }

    [TestCase(404, "Page not found", "does not exist")]
    [TestCase(400, "Something went wrong", "session may have expired")]
    [TestCase(500, "Something went wrong", "try again later")]
    public void ErrorPageDescribesTheStatus(int status, string heading, string detail)
    {
        var context = new DefaultHttpContext();
        context.Response.StatusCode = status;
        var page = new ErrorModel { PageContext = new PageContext { HttpContext = context } };

        page.OnGet();
        page.OnPost();

        Assert.That(page.Code, Is.EqualTo(status));
        Assert.That(page.Heading, Is.EqualTo(heading));
        Assert.That(page.Detail, Does.Contain(detail));
    }

    [Test]
    public async Task RunsWithProductionSettings()
    {
        using var app = new TestApp("Production");

        var response = await app.NewBrowser().GetAsync("/Login");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public void CacheReusesSuccessesOnly()
    {
        var inner = new Counting();
        using var memory = new MemoryCache(new MemoryCacheOptions { SizeLimit = 10 });
        var cache = new CachingExpressionEvaluator(inner, memory);

        Assert.That(cache.Evaluate("1 + 1").FromCache, Is.False);
        Assert.That(cache.Evaluate(" 1  +  1 ").FromCache, Is.True);
        Assert.Throws<FormatException>(() => cache.Evaluate("bad"));
        Assert.Throws<FormatException>(() => cache.Evaluate("bad"));
        Assert.Throws<ArgumentNullException>(() => cache.Evaluate(null!));
        Assert.That(inner.Calls, Is.EqualTo(3));
    }

    [Test]
    public async Task HistoryIsKeptPerUserNewestFirst()
    {
        using var scope = App.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var history = new HistoryRepository(db);

        await history.AddAsync(new Calculation("alice", "1 + 1", 2, DateTime.UtcNow), default);
        await history.AddAsync(new Calculation("bob", "2 + 2", 4, DateTime.UtcNow), default);
        await history.AddAsync(new Calculation("alice", "3 + 3", 6, DateTime.UtcNow), default);

        var listed = await history.ListAsync("alice", default);
        var stored = await db.History.AsNoTracking().OrderBy(row => row.Id).ToListAsync();
        Assert.That(listed.Select(entry => entry.Expression), Is.EqualTo(new[] { "3 + 3", "1 + 1" }));
        Assert.That(listed[0].CreatedUtc.Kind, Is.EqualTo(DateTimeKind.Utc));
        Assert.That(stored.Select(row => row.Id), Is.Ordered.And.Unique);
    }

    private sealed class Counting : IExpressionEvaluator
    {
        public int Calls { get; private set; }

        public Evaluation Evaluate(string text, AngleUnit unit = AngleUnit.Degrees)
        {
            Calls++;
            return text == "bad" ? throw new FormatException() : new Evaluation(text, 2);
        }
    }
}
