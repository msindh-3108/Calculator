namespace Calculator.Core;

public sealed class Multiplication : IOperation
{
    public string Symbol => "*";
    public string DisplaySymbol => "×";
    public string Name => "Multiply";
    public int Precedence => 2;
    public decimal Execute(decimal left, decimal right) => left * right;
}
