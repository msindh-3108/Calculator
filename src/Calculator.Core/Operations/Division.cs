namespace Calculator.Core;

public sealed class Division : IOperation
{
    public string Symbol => "/";
    public string DisplaySymbol => "÷";
    public string Name => "Divide";
    public int Precedence => 2;
    public decimal Execute(decimal left, decimal right) => left / right;
}
