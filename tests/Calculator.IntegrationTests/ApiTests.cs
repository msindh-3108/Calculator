using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Calculator.Core;
using Calculator.Web.Controllers;
using Calculator.Web.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NUnit.Framework;

namespace Calculator.IntegrationTests;

[TestFixture]
public sealed class ApiTests : AppTestBase
{
    private async Task<Browser> SignedInAsync()
    {
        var browser = App.NewBrowser();
        await browser.SignInAsync();
        return browser;
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<List<string>> HistoryAsync(Browser browser) =>
        (await JsonAsync(await browser.SendAsync(HttpMethod.Get)))
            .EnumerateArray().Select(item => item.GetProperty("expression").GetString()!).ToList();

    [TestCase("GET")]
    [TestCase("POST")]
    [TestCase("DELETE")]
    public async Task AnonymousCallersGet401(string method)
    {
        var response = await App.NewBrowser().SendAsync(new HttpMethod(method));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [TestCase("POST")]
    [TestCase("DELETE")]
    public async Task ChangesNeedAnAntiforgeryToken(string method)
    {
        var browser = await SignedInAsync();

        var response = await browser.SendAsync(
            new HttpMethod(method), JsonContent.Create(new { expression = "1 + 1" }), withToken: false);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await HistoryAsync(browser), Is.Empty);
    }

    [Test]
    public async Task CalculatesAndRemembersTheResult()
    {
        var browser = await SignedInAsync();

        var first = await JsonAsync(await browser.CalculateAsync("2.50 * 4 + 1"));
        var again = await JsonAsync(await browser.CalculateAsync("2.50  *  4 + 1"));

        Assert.That(first.GetProperty("expression").GetString(), Is.EqualTo("2.5 × 4 + 1"));
        Assert.That(first.GetProperty("result").GetString(), Is.EqualTo("11"));
        Assert.That(first.GetProperty("fromCache").GetBoolean(), Is.False);
        Assert.That(again.GetProperty("fromCache").GetBoolean(), Is.True);
        Assert.That(await HistoryAsync(browser), Has.Count.EqualTo(2));
    }

    [Test]
    public async Task CacheSeparatesDegreesFromRadians()
    {
        var browser = await SignedInAsync();

        var degrees = await JsonAsync(await browser.CalculateAsync("cos(180)"));
        var radians = await JsonAsync(await browser.CalculateAsync("cos(180)", "Radians"));

        Assert.That(degrees.GetProperty("result").GetString(), Is.EqualTo("-1"));
        Assert.That(radians.GetProperty("fromCache").GetBoolean(), Is.False);
        Assert.That(radians.GetProperty("result").GetString(), Does.StartWith("-0.598"));
    }

    [TestCase("sqrt(4) - 1 * 2 / 1 ^ 1", "√(4) − 1 × 2 ÷ 1 ^ 1")]
    [TestCase("asin(1) + pi + e", "sin⁻¹(1) + π + e")]
    public async Task ShowsSymbolsPeopleRecognise(string expression, string shown)
    {
        var browser = await SignedInAsync();

        var calculation = await JsonAsync(await browser.CalculateAsync(expression));

        Assert.That(calculation.GetProperty("expression").GetString(), Is.EqualTo(shown));
    }

    [TestCase("10 / 0", "Cannot divide by zero.")]
    [TestCase("30!", "Result is outside the supported range.")]
    [TestCase("sqrt(-1)", "Cannot take the square root of a negative number.")]
    [TestCase("1 +", "That calculation is not complete or not valid.")]
    public async Task ExplainsFailuresAndSavesNothing(string expression, string message)
    {
        var browser = await SignedInAsync();

        var response = await browser.CalculateAsync(expression);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await JsonAsync(response)).GetProperty("detail").GetString(), Is.EqualTo(message));
        Assert.That(await HistoryAsync(browser), Is.Empty);
    }

    [Test]
    public async Task HistoryIsNewestFirstLimitedAndCanBeCleared()
    {
        var browser = await SignedInAsync();
        for (var i = 0; i <= HistoryRepository.PageSize; i++) await browser.CalculateAsync($"{i} + 0");

        var history = await HistoryAsync(browser);
        Assert.That(history, Has.Count.EqualTo(HistoryRepository.PageSize));
        Assert.That(history[0], Is.EqualTo($"{HistoryRepository.PageSize} + 0"));

        var cleared = await browser.SendAsync(HttpMethod.Delete);
        Assert.That(cleared.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(await HistoryAsync(browser), Is.Empty);
    }

    // The two cases below cannot be produced through HTTP, so the controller is called directly.
    [Test]
    public void ControllerNeedsAUserId()
    {
        var controller = Controller(new Failing(), new ClaimsPrincipal(new ClaimsIdentity()));

        Assert.ThrowsAsync<InvalidOperationException>(() => controller.List(default));
    }

    [Test]
    public void ControllerDoesNotHideUnexpectedErrors()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "alice")]));
        var controller = Controller(new Failing(), user);

        Assert.ThrowsAsync<NotSupportedException>(() => controller.Calculate(new CalculationRequest("1"), default));
    }

    private static CalculationsController Controller(IExpressionEvaluator evaluator, ClaimsPrincipal user)
    {
        // Neither test reaches the database.
        var history = new HistoryRepository(null!);
        return new CalculationsController(
            new CalculatorService(evaluator, history, TimeProvider.System), history, new OperationFactory([], []))
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } }
        };
    }

    private sealed class Failing : IExpressionEvaluator
    {
        public Evaluation Evaluate(string text, AngleUnit unit = AngleUnit.Degrees) =>
            throw new NotSupportedException();
    }
}
