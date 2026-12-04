namespace Calculator.Core;

public sealed class Addition : IOperation
{
    public string Symbol => "+";
    public string DisplaySymbol => "+";
    public string Name => "Add";
    public int Precedence => 1;
    public decimal Execute(decimal left, decimal right) => left + right;
}
