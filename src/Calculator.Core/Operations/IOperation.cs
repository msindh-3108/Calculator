namespace Calculator.Core;

/// <summary>A binary arithmetic operation (Strategy pattern).</summary>
public interface IOperation
{
    /// <summary>Stable key used for lookup and storage, such as "*".</summary>
    string Symbol { get; }

    /// <summary>Symbol shown to people, such as "×".</summary>
    string DisplaySymbol { get; }

    string Name { get; }

    /// <summary>Higher values bind first: multiplication before addition.</summary>
    int Precedence { get; }

    /// <summary>True when 2 ^ 3 ^ 2 means 2 ^ (3 ^ 2).</summary>
    bool IsRightAssociative => false;

    decimal Execute(decimal left, decimal right);
}
