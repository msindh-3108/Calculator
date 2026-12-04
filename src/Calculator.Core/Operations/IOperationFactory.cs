namespace Calculator.Core;

public interface IOperationFactory
{
    /// <summary>Registered binary operations, in registration order.</summary>
    IReadOnlyList<IOperation> All { get; }

    /// <exception cref="ArgumentException">The symbol is not registered.</exception>
    IOperation Resolve(string symbol);

    IOperation? Find(string symbol);

    IUnaryOperation? FindUnary(string symbol);
}
