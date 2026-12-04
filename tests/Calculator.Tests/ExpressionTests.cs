using Calculator.Core;
using NUnit.Framework;

namespace Calculator.Tests;

[TestFixture]
public class ExpressionTests
{
    [TestCase("5", "5")]
    [TestCase("2+3*4", "14")]
    [TestCase("2 * 3 + 4", "10")]
    [TestCase("10 - 2 - 3", "5")]
    [TestCase("100 / 10 / 5", "2")]
    [TestCase("(2 + 3) * 4", "20")]
    [TestCase("((1 + 2) * (3 + 4))", "21")]
    [TestCase("2 ^ 3 ^ 2", "512")]
    [TestCase("-2 ^ 2", "-4")]
    [TestCase("(-2) ^ 2", "4")]
    [TestCase("+5 - -2", "7")]
    [TestCase("2(3 + 1)", "8")]
    [TestCase("3! + 50%", "6.5")]
    [TestCase("sqrt(16) + log(100)", "6")]
    [TestCase("2sqrt(9)", "6")]
    [TestCase("1 / 3 * 3", "1")]
    [TestCase("1000000 / 3 * 3", "1000000")]
    [TestCase(".5 + .25", "0.75")]
    public void FollowsBodmas(string text, string expected) =>
        Assert.That(TestData.Evaluator().Evaluate(text).Value, Is.EqualTo(TestData.Number(expected)));

    [TestCase("pi", 3.14159265358979)]
    [TestCase("e", 2.71828182845905)]
    [TestCase("2pi", 6.28318530717959)]
    public void KnowsConstants(string text, double expected) =>
        Assert.That((double)TestData.Evaluator().Evaluate(text).Value, Is.EqualTo(expected).Within(1e-12));

    [Test]
    public void UsesTheRequestedAngleUnit()
    {
        var evaluator = TestData.Evaluator();

        Assert.That((double)evaluator.Evaluate("sin(90)").Value, Is.EqualTo(1).Within(1e-12));
        Assert.That((double)evaluator.Evaluate("sin(90)", AngleUnit.Radians).Value,
            Is.EqualTo(Math.Sin(90)).Within(1e-12));
    }

    [TestCase("  2.50*04 ", "2.5 * 4")]
    [TestCase("-( 1+2 )", "-(1 + 2)")]
    [TestCase("sin( 30 )", "sin(30)")]
    public void ReturnsAConsistentLayout(string text, string expected) =>
        Assert.That(TestData.Evaluator().Evaluate(text).Expression, Is.EqualTo(expected));

    [TestCase("")]
    [TestCase("1 +")]
    [TestCase("1 2")]
    [TestCase("1)")]
    [TestCase("(1")]
    [TestCase("1.2.3")]
    [TestCase(".")]
    [TestCase("* 2")]
    [TestCase("hello")]
    [TestCase("sin 30")]
    [TestCase("sin")]
    [TestCase("1,5 + 1")]
    [TestCase("2 & 3")]
    public void RejectsInvalidText(string text) =>
        Assert.Throws<FormatException>(() => TestData.Evaluator().Evaluate(text));

    [Test]
    public void RejectsOverlongText() =>
        Assert.Throws<FormatException>(() =>
            TestData.Evaluator().Evaluate(new string('1', ExpressionEvaluator.MaxLength + 1)));

    [Test]
    public void RejectsNull() =>
        Assert.Throws<ArgumentNullException>(() => TestData.Evaluator().Evaluate(null!));

    [TestCase("7 mod 4", "3")]
    [TestCase("1 + 7 mod 4", "4")]
    [TestCase("7 & 4", "11")]
    [TestCase("2(7 mod 4)", "6")]
    public void AcceptsNewlyRegisteredOperatorsWithoutParserChanges(string text, string expected)
    {
        var evaluator = new ExpressionEvaluator(new OperationFactory(
            [new Addition(), new Multiplication(), new Custom("mod", (a, b) => a % b), new Custom("&", (a, b) => a + b)],
            []));

        Assert.That(evaluator.Evaluate(text).Value, Is.EqualTo(TestData.Number(expected)));
    }

    // New operations come from the factory, so the parser also works without any registered.
    [Test]
    public void DependsOnlyOnRegisteredOperations()
    {
        var evaluator = new ExpressionEvaluator(new OperationFactory([], []));

        Assert.That(evaluator.Evaluate("-5").Value, Is.EqualTo(-5));
        Assert.Throws<FormatException>(() => evaluator.Evaluate("2(3)"));
        Assert.Throws<FormatException>(() => evaluator.Evaluate("1 + 1"));
    }

    private sealed class Custom(string symbol, Func<decimal, decimal, decimal> apply) : IOperation
    {
        public string Symbol => symbol;
        public string DisplaySymbol => symbol;
        public string Name => symbol;
        public int Precedence => 2;
        public decimal Execute(decimal left, decimal right) => apply(left, right);
    }
}
