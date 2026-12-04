namespace Calculator.Core;

/// <param name="Expression">The input in a consistent layout, for history.</param>
public sealed record Evaluation(string Expression, decimal Value, bool FromCache = false);

public interface IExpressionEvaluator
{
    /// <exception cref="FormatException">The text is not a valid expression.</exception>
    /// <exception cref="ArithmeticException">The value is undefined or too large.</exception>
    Evaluation Evaluate(string text, AngleUnit unit = AngleUnit.Degrees);
}
