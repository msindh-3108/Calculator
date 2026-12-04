using System.Globalization;
using Calculator.Core;

namespace Calculator.Tests;

internal static class TestData
{
    public static OperationFactory Factory() => new(
        [new Addition(), new Subtraction(), new Multiplication(), new Division(), new Power()],
        [
            new Sine(), new Cosine(), new Tangent(), new ArcSine(), new ArcCosine(), new ArcTangent(),
            new NaturalLog(), new CommonLog(), new SquareRoot(), new Factorial(), new Percent()
        ]);

    public static ExpressionEvaluator Evaluator() => new(Factory());

    public static decimal Number(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);
}
