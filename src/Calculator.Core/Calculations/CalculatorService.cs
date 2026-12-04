namespace Calculator.Core;

public sealed class CalculatorService(IExpressionEvaluator evaluator, IHistoryRepository history, TimeProvider clock)
{
    /// <summary>Calculates and records the result. Failed calculations are not recorded.</summary>
    public async Task<Calculation> CalculateAsync(
        string userId, string expression, AngleUnit unit = AngleUnit.Degrees, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        var evaluation = evaluator.Evaluate(expression, unit);
        var calculation = new Calculation(userId, evaluation.Expression, evaluation.Value, clock.GetUtcNow().UtcDateTime, evaluation.FromCache);
        await history.AddAsync(calculation, ct);
        return calculation;
    }
}
