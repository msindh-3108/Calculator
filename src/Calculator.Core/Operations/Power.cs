namespace Calculator.Core;

public sealed class Power : IOperation
{
    private const int MaxExactExponent = 1000;

    public string Symbol => "^";
    public string DisplaySymbol => "^";
    public string Name => "Power";
    public int Precedence => 3;
    public bool IsRightAssociative => true;

    public decimal Execute(decimal left, decimal right)
    {
        // Whole exponents are multiplied out in decimal, so 1.1 ^ 2 is exactly 1.21.
        if (right != decimal.Truncate(right) || Math.Abs(right) > MaxExactExponent)
        {
            return DoubleMath.ToDecimal(Math.Pow((double)left, (double)right));
        }

        var result = 1m;
        var factor = left;
        for (var remaining = (int)Math.Abs(right); remaining > 0; remaining >>= 1)
        {
            if ((remaining & 1) == 1) result *= factor;
            if (remaining > 1) factor *= factor;
        }

        return right < 0 ? 1 / result : result;
    }
}
