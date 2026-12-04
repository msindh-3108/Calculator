namespace Calculator.Core;

/// <summary>Bridges the functions that only exist for double back to decimal.</summary>
internal static class DoubleMath
{
    public static decimal ToDecimal(double value)
    {
        if (double.IsNaN(value))
        {
            throw new ArithmeticException("That function is not defined for this value.");
        }

        // The cast throws OverflowException for infinities and values decimal cannot hold.
        var result = (decimal)value;

        // Removes binary noise, so that sin(180°) is 0.
        return Math.Abs(value) < 1e-14 ? 0 : result;
    }
}
