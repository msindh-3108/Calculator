using System.Net;
using System.Net.Http.Json;
using Calculator.Core;

namespace Calculator.Client.Tests;

/// <summary>Stands in for the Web API: it records requests and returns chosen answers.</summary>
internal sealed class FakeServer : HttpMessageHandler
{
    public List<string> Requests { get; } = [];
    public List<string> Bodies { get; } = [];
    public List<string> Tokens { get; } = [];
    public List<CalculationResponse> History { get; } = [];
    public string Result { get; set; } = "14";
    public bool FromCache { get; set; }

    /// <summary>Replaces the normal answer; return null to keep it.</summary>
    public Func<HttpRequestMessage, Task<HttpResponseMessage?>>? Override { get; set; }

    public CalculatorApi Api() => new(new HttpClient(this) { BaseAddress = new Uri("https://localhost/") });

    public static HttpResponseMessage Json<T>(T value, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = JsonContent.Create(value) };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var path = request.RequestUri!.AbsolutePath;
        Requests.Add($"{request.Method} {path}");
        if (request.Content is not null) Bodies.Add(await request.Content.ReadAsStringAsync(ct));
        if (request.Headers.TryGetValues("RequestVerificationToken", out var values)) Tokens.Add(values.Single());

        if (Override is not null && await Override(request) is { } chosen) return chosen;

        if (path.EndsWith("/token")) return Json(new AntiforgeryTokenResponse("token-1"));
        if (request.Method == HttpMethod.Get) return Json(History);
        if (request.Method == HttpMethod.Delete)
        {
            History.Clear();
            return new HttpResponseMessage(HttpStatusCode.NoContent);
        }

        var calculation = new CalculationResponse("2 + 3 × 4", Result, DateTime.UnixEpoch, FromCache);
        History.Insert(0, calculation);
        return Json(calculation);
    }
}
