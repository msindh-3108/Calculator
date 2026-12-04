using System.Text.Json.Serialization;

namespace Calculator.Core;

// The messages exchanged between the Blazor client and the Web API.

public sealed record CalculationRequest(
    string Expression,
    [property: JsonConverter(typeof(JsonStringEnumConverter<AngleUnit>))] AngleUnit AngleUnit = AngleUnit.Degrees);

/// <param name="Result">Text, so that no decimal precision is lost.</param>
public sealed record CalculationResponse(string Expression, string Result, DateTime CreatedUtc, bool FromCache);

public sealed record AntiforgeryTokenResponse(string Token);

public static class CalculatorLimits
{
    public const int HistorySize = 20;
}
