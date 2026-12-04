using System.Net;
using AngleSharp.Dom;
using Bunit;
using Calculator.Core;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Calculator.Client.Tests;

/// <summary>Renders the Blazor component and uses it as a person would.</summary>
[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class CalculatorScreenTests : IDisposable
{
    private readonly BunitContext context = new();
    private readonly FakeServer server = new();

    public CalculatorScreenTests()
    {
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddSingleton(server.Api());
    }

    [TearDown]
    public void Dispose() => context.Dispose();

    private IRenderedComponent<CalculatorScreen> Screen()
    {
        var screen = context.Render<CalculatorScreen>();
        WaitUntilIdle(screen);
        return screen;
    }

    // The server may answer later, so tests wait for the screen instead of assuming.
    private static void WaitUntilIdle(IRenderedComponent<CalculatorScreen> screen) =>
        screen.WaitForState(() => screen.Find(".calculator-page").GetAttribute("aria-busy") == "false");

    private static void Calculate(IRenderedComponent<CalculatorScreen> screen)
    {
        Click(screen, "Equals");
        WaitUntilIdle(screen);
    }

    // Each interaction runs on the renderer's thread, so it is handled before the next line.
    private static void On(IRenderedComponent<CalculatorScreen> screen, Action interaction) =>
        screen.InvokeAsync(interaction).GetAwaiter().GetResult();

    private static void Press(IRenderedComponent<CalculatorScreen> screen, string selector) =>
        On(screen, () => screen.Find(selector).Click());

    private static void Click(IRenderedComponent<CalculatorScreen> screen, params string[] names)
    {
        foreach (var name in names) Press(screen, $"button[aria-label=\"{name}\"]");
    }

    private static void KeyDown(IRenderedComponent<CalculatorScreen> screen, KeyboardEventArgs press) =>
        On(screen, () => screen.Find(".readout").KeyDown(press));

    private static void Type(IRenderedComponent<CalculatorScreen> screen, params string[] keys)
    {
        foreach (var key in keys) KeyDown(screen, new KeyboardEventArgs { Key = key });
    }

    private static string Value(IRenderedComponent<CalculatorScreen> screen) =>
        screen.Find(".readout-value").TextContent;

    private static IElement Button(IRenderedComponent<CalculatorScreen> screen, string text) =>
        screen.FindAll("button").Single(b => b.TextContent == text);

    [Test]
    public void StartsInBasicModeWithAnEmptyHistory()
    {
        var screen = Screen();

        Assert.That(screen.Find(".calculator-page").ClassList, Does.Contain("is-basic"));
        Assert.That(Value(screen), Is.EqualTo("0"));
        Assert.That(screen.Find(".empty").TextContent, Is.EqualTo("No calculations yet."));
        Assert.That(screen.FindAll("#clear-history"), Is.Empty);
    }

    [Test]
    public void SendsNothingUntilEquals()
    {
        var screen = Screen();

        Click(screen, "2", "Add", "3", "Multiply", "4");
        Assert.That(server.Requests, Has.Count.EqualTo(1)); // Only the first history load.
        Calculate(screen);

        Assert.That(Value(screen), Is.EqualTo("14"));
        Assert.That(server.Bodies.Single(), Does.Contain("2 \\u002B 3 * 4"));
        Assert.That(screen.Find(".readout-expression").TextContent, Is.EqualTo("2 + 3 × 4 ="));
        Assert.That(screen.FindAll(".history-list li"), Has.Count.EqualTo(1));

        // Pressing "=" again on a result does nothing.
        var sent = server.Requests.Count;
        Click(screen, "Equals");
        Assert.That(server.Requests, Has.Count.EqualTo(sent));
    }

    [Test]
    public void EqualsWithNothingTypedDoesNothing()
    {
        var screen = Screen();

        Click(screen, "Equals");

        Assert.That(server.Requests, Has.Count.EqualTo(1));
    }

    [Test]
    public void EveryKeypadKeyWorks()
    {
        var screen = Screen();

        Click(screen, "1", "Decimal point", "5", "Subtract", "6", "Divide", "7", "Change sign", "Delete");
        Click(screen, "8", "9", "0");

        Assert.That(Value(screen), Is.EqualTo("1.5 − 6 ÷ −890"));
        Click(screen, "Clear");
        Assert.That(Value(screen), Is.EqualTo("0"));
        Click(screen, "Sine", "3", "0", "Close bracket", "Power", "2");
        Assert.That(Value(screen), Is.EqualTo("sin(30) ^ 2"));
    }

    [Test]
    public void SupportsTheKeyboard()
    {
        var screen = Screen();

        Type(screen, "(", "2", ".", "5", ")", "+", "1", "9", "Backspace", "a", "Shift");
        Assert.That(Value(screen), Is.EqualTo("(2.5) + 1"));
        Type(screen, "Escape", "7", "!", "=");
        WaitUntilIdle(screen);
        Assert.That(Value(screen), Is.EqualTo("14"));
        Type(screen, "-", "1", "Enter");

        WaitUntilIdle(screen);
        Assert.That(screen.FindAll(".history-list li"), Has.Count.EqualTo(2));
    }

    [Test]
    public void IgnoresBrowserShortcuts()
    {
        var screen = Screen();

        KeyDown(screen, new KeyboardEventArgs { Key = "1", CtrlKey = true });
        KeyDown(screen, new KeyboardEventArgs { Key = "2", MetaKey = true });
        KeyDown(screen, new KeyboardEventArgs { Key = "3", AltKey = true });

        Assert.That(Value(screen), Is.EqualTo("0"));
    }

    [Test]
    public void ShrinksLongCalculations()
    {
        var screen = Screen();

        Type(screen, Enumerable.Repeat("1", 17).ToArray());
        Assert.That(screen.Find(".readout-value").ClassList, Does.Contain("is-long"));
        Type(screen, Enumerable.Repeat("1", 12).ToArray());
        Assert.That(screen.Find(".readout-value").ClassList, Does.Contain("is-longest"));
    }

    [Test]
    public void RemembersTheModeAndAngleUnit()
    {
        context.JSInterop.Setup<string?>("localStorage.getItem", "calculator.mode").SetResult("scientific");
        context.JSInterop.Setup<string?>("sessionStorage.getItem", "calculator.angleUnit").SetResult("Radians");

        var screen = Screen();

        Assert.That(screen.Find(".calculator-page").ClassList, Does.Not.Contain("is-basic"));
        Assert.That(screen.Find("[data-action=angle]").TextContent, Is.EqualTo("RAD"));
    }

    [Test]
    public void SwitchesModeAndAngleUnitAndStoresThem()
    {
        var screen = Screen();

        Press(screen, "[data-mode=scientific]");
        Assert.That(screen.Find("[data-mode=scientific]").GetAttribute("aria-pressed"), Is.EqualTo("true"));
        Press(screen, "[data-mode=basic]");
        Assert.That(screen.Find(".calculator-page").ClassList, Does.Contain("is-basic"));

        Press(screen, "[data-action=angle]");
        Click(screen, "Pi");
        Calculate(screen);
        Assert.That(server.Bodies.Single(), Does.Contain("Radians"));
        Press(screen, "[data-action=angle]");
        Assert.That(screen.Find("[data-action=angle]").TextContent, Is.EqualTo("DEG"));

        var stored = context.JSInterop.Invocations
            .Where(call => call.Identifier.EndsWith("setItem"))
            .Select(call => call.Arguments[1]);
        Assert.That(stored, Is.EqualTo(new[] { "scientific", "basic", "Radians", "Degrees" }));
    }

    [Test]
    public void UsesAnEarlierResultAndClearsOnTheSecondClick()
    {
        server.History.Add(new CalculationResponse("6 × 7", "42", DateTime.UnixEpoch, false));
        var screen = Screen();

        On(screen, () => Button(screen, "Use result").Click());
        Assert.That(Value(screen), Is.EqualTo("42"));

        Press(screen, "#clear-history");
        Assert.That(screen.Find("#clear-history").TextContent, Is.EqualTo("Confirm clear"));
        Assert.That(server.Requests, Does.Not.Contain("DELETE /api/calculations"));
        Press(screen, "#clear-history");

        screen.WaitForState(() => screen.FindAll(".history-list li").Count == 0);
        Assert.That(screen.FindAll(".history-list li"), Is.Empty);
        Assert.That(server.Requests, Does.Contain("DELETE /api/calculations"));
    }

    [Test]
    public void AnotherKeyCancelsClearing()
    {
        server.History.Add(new CalculationResponse("6 × 7", "42", DateTime.UnixEpoch, false));
        var screen = Screen();
        Press(screen, "#clear-history");

        Click(screen, "1");

        Assert.That(screen.Find("#clear-history").TextContent, Is.EqualTo("Clear history"));
    }

    [Test]
    public void ShowsAnErrorUntilTheNextKey()
    {
        var screen = Screen();
        server.Override = request => Task.FromResult(request.Method == HttpMethod.Post
            ? FakeServer.Json(new { detail = "Cannot divide by zero." }, HttpStatusCode.BadRequest)
            : null);

        Click(screen, "1", "Divide", "0");
        Calculate(screen);
        Assert.That(screen.Find("[role=alert]").TextContent, Is.EqualTo("Cannot divide by zero."));
        Assert.That(Value(screen), Is.EqualTo("1 ÷ 0"));

        Click(screen, "Delete");
        Assert.That(screen.FindAll("[role=alert]"), Is.Empty);
    }

    [Test]
    public void IgnoresKeysWhileWaitingForTheServer()
    {
        var screen = Screen();
        var answer = new TaskCompletionSource<HttpResponseMessage?>();
        server.Override = request => request.Method == HttpMethod.Post ? answer.Task : NoOverride();
        Click(screen, "2", "Equals");

        Click(screen, "9", "Equals");

        Assert.That(Value(screen), Is.EqualTo("2"));
        answer.SetResult(null);
        WaitUntilIdle(screen);
        Assert.That(Value(screen), Is.EqualTo("14"));
        Assert.That(server.Requests.Count(r => r == "POST /api/calculations"), Is.EqualTo(1));
    }

    [Test]
    public void ReturnsToTheUnlockPageWhenTheSignInExpires()
    {
        server.Override = _ => Task.FromResult<HttpResponseMessage?>(new(HttpStatusCode.Unauthorized));

        Screen();

        var navigation = context.Services.GetRequiredService<NavigationManager>();
        Assert.That(navigation.Uri, Does.EndWith("/Login"));
    }

    private static Task<HttpResponseMessage?> NoOverride() => Task.FromResult<HttpResponseMessage?>(null);
}
