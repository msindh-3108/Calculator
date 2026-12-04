namespace Calculator.Core;

public enum AngleUnit
{
    Degrees,
    Radians
}

/// <summary>An operation on one value: a function such as sin( ) or a suffix such as !.</summary>
public interface IUnaryOperation
{
    string Symbol { get; }
    string DisplaySymbol { get; }

    /// <summary>True when written after the value (5!), false for functions written before it.</summary>
    bool IsPostfix => false;

    decimal Execute(decimal value, AngleUnit unit);
}
