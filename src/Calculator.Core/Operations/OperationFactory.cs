namespace Calculator.Core;

public sealed class OperationFactory : IOperationFactory
{
    private readonly Dictionary<string, IOperation> binary;
    private readonly Dictionary<string, IUnaryOperation> unary;

    public OperationFactory(IEnumerable<IOperation> operations, IEnumerable<IUnaryOperation> unaryOperations)
    {
        All = operations.ToArray();
        binary = All.ToDictionary(operation => operation.Symbol, StringComparer.Ordinal);
        unary = unaryOperations.ToDictionary(operation => operation.Symbol, StringComparer.Ordinal);
    }

    public IReadOnlyList<IOperation> All { get; }

    public IOperation? Find(string symbol) => binary.GetValueOrDefault(symbol);

    public IUnaryOperation? FindUnary(string symbol) => unary.GetValueOrDefault(symbol);

    public IOperation Resolve(string symbol) =>
        Find(symbol) ?? throw new ArgumentException("Unsupported operation.", nameof(symbol));
}
