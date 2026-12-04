using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Calculator.Core;

namespace Calculator.Client;

/// <summary>A request failed; the message can be shown to the user.</summary>
public sealed class ApiException(string message) : Exception(message);

/// <summary>The sign-in has expired.</summary>
public sealed class SignedOutException : Exception;

/// <summary>Calls the calculator's Web API. The browser adds the sign-in cookie.</summary>
public sealed class CalculatorApi(HttpClient http)
{
    public const string Failure = "The request failed. Reload the page and try again.";
    private const string Route = "api/calculations";

    private string? token;

    public async Task<IReadOnlyList<CalculationResponse>> HistoryAsync() =>
        await ReadAsync<List<CalculationResponse>>(await SendAsync(HttpMethod.Get, Route));

    public async Task<CalculationResponse> CalculateAsync(string expression, AngleUnit unit) =>
        await ReadAsync<CalculationResponse>(await SendAsync(
            HttpMethod.Post, Route, JsonContent.Create(new CalculationRequest(expression, unit))));

    public async Task ClearAsync() => await SendAsync(HttpMethod.Delete, Route);

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, HttpContent? content = null)
    {
        var request = new HttpRequestMessage(method, url) { Content = content };

        // Requests that change data must prove they came from this application.
        if (method != HttpMethod.Get)
        {
            token ??= (await ReadAsync<AntiforgeryTokenResponse>(
                await SendAsync(HttpMethod.Get, $"{Route}/token"))).Token;
            request.Headers.Add("RequestVerificationToken", token);
        }

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request);
        }
        catch (HttpRequestException)
        {
            throw new ApiException(Failure);
        }

        if (response.StatusCode == HttpStatusCode.Unauthorized) throw new SignedOutException();
        if (response.IsSuccessStatusCode) return response;

        token = null; // It may be out of date.
        throw new ApiException(await DetailAsync(response) ?? Failure);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<T>() ?? throw new ApiException(Failure);

    private static async Task<string?> DetailAsync(HttpResponseMessage response)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
            return problem.TryGetProperty("detail", out var detail) ? detail.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
