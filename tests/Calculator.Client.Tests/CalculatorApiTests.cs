using System.Net;
using Calculator.Core;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Calculator.Client.Tests;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class CalculatorApiTests
{
    private readonly FakeServer server = new();

    [Test]
    public async Task SendsTheTokenOnlyWithChangesAndFetchesItOnce()
    {
        var api = server.Api();

        await api.HistoryAsync();
        var calculation = await api.CalculateAsync("2 + 3 * 4", AngleUnit.Radians);
        await api.ClearAsync();

        Assert.That(calculation.Result, Is.EqualTo("14"));
        Assert.That(server.Requests, Is.EqualTo(new[]
        {
            "GET /api/calculations", "GET /api/calculations/token",
            "POST /api/calculations", "DELETE /api/calculations"
        }));
        Assert.That(server.Tokens, Is.EqualTo(new[] { "token-1", "token-1" }));
        Assert.That(server.Bodies.Single(), Does.Contain("\"angleUnit\":\"Radians\""));
    }

    [Test]
    public void ReportsAnExpiredSignIn()
    {
        server.Override = _ => Answer(new HttpResponseMessage(HttpStatusCode.Unauthorized));

        Assert.ThrowsAsync<SignedOutException>(() => server.Api().HistoryAsync());
    }

    [TestCase("{\"detail\":\"Cannot divide by zero.\"}", "Cannot divide by zero.")]
    [TestCase("{\"title\":\"Bad Request\"}", CalculatorApi.Failure)]
    [TestCase("{\"detail\":null}", CalculatorApi.Failure)]
    [TestCase("not json", CalculatorApi.Failure)]
    public void ShowsTheReasonWhenThereIsOne(string body, string message)
    {
        server.Override = _ => Answer(new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent(body)
        });

        var error = Assert.ThrowsAsync<ApiException>(() => server.Api().HistoryAsync());

        Assert.That(error!.Message, Is.EqualTo(message));
    }

    [Test]
    public void ReportsANetworkFailure()
    {
        server.Override = _ => throw new HttpRequestException();

        var error = Assert.ThrowsAsync<ApiException>(() => server.Api().HistoryAsync());

        Assert.That(error!.Message, Is.EqualTo(CalculatorApi.Failure));
    }

    [Test]
    public void RejectsAnEmptyAnswer()
    {
        server.Override = _ => Answer(new HttpResponseMessage { Content = new StringContent("null") });

        Assert.ThrowsAsync<ApiException>(() => server.Api().HistoryAsync());
    }

    [Test]
    public async Task AsksForANewTokenAfterAFailure()
    {
        var api = server.Api();
        await api.ClearAsync();
        server.Override = _ => Answer(new HttpResponseMessage(HttpStatusCode.BadRequest));
        Assert.ThrowsAsync<ApiException>(() => api.ClearAsync());
        server.Override = null;

        await api.ClearAsync();

        Assert.That(server.Requests.Count(r => r.EndsWith("/token")), Is.EqualTo(2));
    }

    [Test]
    public void RegistersTheClientServices()
    {
        var address = new Uri("https://localhost/");
        using var services = new ServiceCollection().AddCalculatorClient(address).BuildServiceProvider();
        using var scope = services.CreateScope();

        Assert.That(scope.ServiceProvider.GetRequiredService<CalculatorApi>(), Is.Not.Null);
        Assert.That(scope.ServiceProvider.GetRequiredService<HttpClient>().BaseAddress, Is.EqualTo(address));
    }

    private static Task<HttpResponseMessage?> Answer(HttpResponseMessage response) =>
        Task.FromResult<HttpResponseMessage?>(response);
}
