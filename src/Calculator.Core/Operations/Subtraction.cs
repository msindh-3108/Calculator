namespace Calculator.Core;

public sealed class Subtraction : IOperation
{
    public string Symbol => "-";
    public string DisplaySymbol => "−";
    public string Name => "Subtract";
    public int Precedence => 1;
    public decimal Execute(decimal left, decimal right) => left - right;
}
