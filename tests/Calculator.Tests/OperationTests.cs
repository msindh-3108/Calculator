using Calculator.Core;
using NUnit.Framework;

namespace Calculator.Tests;

[TestFixture]
public class OperationTests
{
    [TestCase("+", "5", "3", "8")]
    [TestCase("+", "0.1", "0.2", "0.3")]
    [TestCase("-", "5", "8", "-3")]
    [TestCase("*", "-4", "3", "-12")]
    [TestCase("/", "10", "4", "2.5")]
    [TestCase("^", "2", "10", "1024")]
    [TestCase("^", "1.1", "2", "1.21")]
    [TestCase("^", "2", "-2", "0.25")]
    [TestCase("^", "5", "0", "1")]
    [TestCase("^", "4", "0.5", "2")]
    [TestCase("^", "1", "1001", "1")]
    public void BinaryOperations(string symbol, string left, string right, string expected) =>
        Assert.That(
            TestData.Factory().Resolve(symbol).Execute(TestData.Number(left), TestData.Number(right)),
            Is.EqualTo(TestData.Number(expected)));

    [Test]
    public void ReportsArithmeticFailures()
    {
        var factory = TestData.Factory();

        Assert.Throws<DivideByZeroException>(() => factory.Resolve("/").Execute(1, 0));
        Assert.Throws<OverflowException>(() => factory.Resolve("+").Execute(decimal.MaxValue, 1));
        Assert.Throws<OverflowException>(() => factory.Resolve("^").Execute(10, 40));
    }

    [Test]
    public void DescribesBinaryOperations()
    {
        var operations = TestData.Factory().All;

        Assert.That(operations.Select(o => o.Symbol), Is.EqualTo(new[] { "+", "-", "*", "/", "^" }));
        Assert.That(operations.Select(o => o.DisplaySymbol), Is.EqualTo(new[] { "+", "−", "×", "÷", "^" }));
        Assert.That(operations.Select(o => o.Name),
            Is.EqualTo(new[] { "Add", "Subtract", "Multiply", "Divide", "Power" }));
        Assert.That(operations.Select(o => o.Precedence), Is.EqualTo(new[] { 1, 1, 2, 2, 3 }));
        Assert.That(operations.Select(o => o.IsRightAssociative),
            Is.EqualTo(new[] { false, false, false, false, true }));
    }

    [Test]
    public void FactoryFindsOnlyRegisteredSymbols()
    {
        var factory = TestData.Factory();

        Assert.That(factory.Find("?"), Is.Null);
        Assert.That(factory.FindUnary("?"), Is.Null);
        Assert.Throws<ArgumentException>(() => factory.Resolve("?"));
    }

    [TestCase("sin", "sin", false)]
    [TestCase("cos", "cos", false)]
    [TestCase("tan", "tan", false)]
    [TestCase("asin", "sin⁻¹", false)]
    [TestCase("acos", "cos⁻¹", false)]
    [TestCase("atan", "tan⁻¹", false)]
    [TestCase("ln", "ln", false)]
    [TestCase("log", "log", false)]
    [TestCase("sqrt", "√", false)]
    [TestCase("!", "!", true)]
    [TestCase("%", "%", true)]
    public void DescribesFunctions(string symbol, string display, bool postfix)
    {
        var function = TestData.Factory().FindUnary(symbol)!;

        Assert.That(function.Symbol, Is.EqualTo(symbol));
        Assert.That(function.DisplaySymbol, Is.EqualTo(display));
        Assert.That(function.IsPostfix, Is.EqualTo(postfix));
    }

    [TestCase("sin", 30, AngleUnit.Degrees, 0.5)]
    [TestCase("sin", 180, AngleUnit.Degrees, 0)]
    [TestCase("sin", 1.5707963267948966, AngleUnit.Radians, 1)]
    [TestCase("cos", 60, AngleUnit.Degrees, 0.5)]
    [TestCase("cos", 0, AngleUnit.Radians, 1)]
    [TestCase("tan", 45, AngleUnit.Degrees, 1)]
    [TestCase("tan", 0, AngleUnit.Radians, 0)]
    [TestCase("asin", 1, AngleUnit.Degrees, 90)]
    [TestCase("acos", 1, AngleUnit.Radians, 0)]
    [TestCase("atan", 1, AngleUnit.Degrees, 45)]
    [TestCase("ln", 1, AngleUnit.Degrees, 0)]
    [TestCase("log", 1000, AngleUnit.Degrees, 3)]
    [TestCase("sqrt", 16, AngleUnit.Degrees, 4)]
    [TestCase("sqrt", 0, AngleUnit.Degrees, 0)]
    [TestCase("!", 5, AngleUnit.Degrees, 120)]
    [TestCase("!", 0, AngleUnit.Degrees, 1)]
    [TestCase("%", 50, AngleUnit.Degrees, 0.5)]
    public void Functions(string symbol, double input, AngleUnit unit, double expected) =>
        Assert.That(
            (double)TestData.Factory().FindUnary(symbol)!.Execute((decimal)input, unit),
            Is.EqualTo(expected).Within(1e-12));

    [TestCase("tan", 90)]
    [TestCase("tan", -270)]
    [TestCase("asin", 2)]
    [TestCase("acos", 2)]
    [TestCase("ln", 0)]
    [TestCase("log", -1)]
    [TestCase("sqrt", -1)]
    [TestCase("!", -1)]
    [TestCase("!", 2.5)]
    public void FunctionsRejectUndefinedInput(string symbol, double input) =>
        Assert.Throws<ArithmeticException>(
            () => TestData.Factory().FindUnary(symbol)!.Execute((decimal)input, AngleUnit.Degrees));

    [Test]
    public void FactorialStopsAtTheDecimalRange()
    {
        var factorial = TestData.Factory().FindUnary("!")!;

        Assert.That(factorial.Execute(27, AngleUnit.Degrees), Is.GreaterThan(0));
        Assert.Throws<OverflowException>(() => factorial.Execute(28, AngleUnit.Degrees));
    }

    [Test]
    public void SquareRootKeepsDecimalPrecision()
    {
        var root = TestData.Factory().FindUnary("sqrt")!.Execute(2, AngleUnit.Degrees);

        Assert.That(Math.Abs(root * root - 2), Is.LessThan(1e-20m));
    }
}
