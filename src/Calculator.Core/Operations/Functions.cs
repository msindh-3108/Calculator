namespace Calculator.Core;

/// <summary>Base for functions computed in double precision (about 15 significant digits).</summary>
public abstract class DoubleFunction(string symbol, string displaySymbol) : IUnaryOperation
{
    public string Symbol => symbol;
    public string DisplaySymbol => displaySymbol;

    public decimal Execute(decimal value, AngleUnit unit) => DoubleMath.ToDecimal(Compute((double)value, unit));

    protected abstract double Compute(double value, AngleUnit unit);

    protected static double ToRadians(double angle, AngleUnit unit) =>
        unit == AngleUnit.Degrees ? angle * Math.PI / 180 : angle;

    protected static double FromRadians(double radians, AngleUnit unit) =>
        unit == AngleUnit.Degrees ? radians * 180 / Math.PI : radians;
}

public sealed class Sine() : DoubleFunction("sin", "sin")
{
    protected override double Compute(double value, AngleUnit unit) => Math.Sin(ToRadians(value, unit));
}

public sealed class Cosine() : DoubleFunction("cos", "cos")
{
    protected override double Compute(double value, AngleUnit unit) => Math.Cos(ToRadians(value, unit));
}

public sealed class Tangent() : DoubleFunction("tan", "tan")
{
    protected override double Compute(double value, AngleUnit unit)
    {
        // tan(90°) has no value, although floating point would return a huge number.
        if (unit == AngleUnit.Degrees && Math.Abs(value % 180) == 90) return double.NaN;
        return Math.Tan(ToRadians(value, unit));
    }
}

public sealed class ArcSine() : DoubleFunction("asin", "sin⁻¹")
{
    protected override double Compute(double value, AngleUnit unit) => FromRadians(Math.Asin(value), unit);
}

public sealed class ArcCosine() : DoubleFunction("acos", "cos⁻¹")
{
    protected override double Compute(double value, AngleUnit unit) => FromRadians(Math.Acos(value), unit);
}

public sealed class ArcTangent() : DoubleFunction("atan", "tan⁻¹")
{
    protected override double Compute(double value, AngleUnit unit) => FromRadians(Math.Atan(value), unit);
}

public sealed class NaturalLog() : DoubleFunction("ln", "ln")
{
    protected override double Compute(double value, AngleUnit unit) => value > 0 ? Math.Log(value) : double.NaN;
}

public sealed class CommonLog() : DoubleFunction("log", "log")
{
    protected override double Compute(double value, AngleUnit unit) => value > 0 ? Math.Log10(value) : double.NaN;
}

public sealed class SquareRoot : IUnaryOperation
{
    public string Symbol => "sqrt";
    public string DisplaySymbol => "√";

    public decimal Execute(decimal value, AngleUnit unit)
    {
        if (value < 0) throw new ArithmeticException("Cannot take the square root of a negative number.");
        if (value == 0) return 0;

        // One Newton step refines the double estimate to decimal precision.
        var estimate = (decimal)Math.Sqrt((double)value);
        return (estimate + value / estimate) / 2;
    }
}

public sealed class Factorial : IUnaryOperation
{
    public string Symbol => "!";
    public string DisplaySymbol => "!";
    public bool IsPostfix => true;

    public decimal Execute(decimal value, AngleUnit unit)
    {
        if (value < 0 || value != decimal.Truncate(value))
        {
            throw new ArithmeticException("Factorial needs a whole number of 0 or more.");
        }

        var result = 1m;
        for (var i = 2m; i <= value; i++) result *= i;
        return result;
    }
}

public sealed class Percent : IUnaryOperation
{
    public string Symbol => "%";
    public string DisplaySymbol => "%";
    public bool IsPostfix => true;

    public decimal Execute(decimal value, AngleUnit unit) => value / 100;
}
