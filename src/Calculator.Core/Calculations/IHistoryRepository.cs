namespace Calculator.Core;

/// <summary>Per-user calculation history (Repository pattern).</summary>
public interface IHistoryRepository
{
    Task AddAsync(Calculation calculation, CancellationToken ct);

    /// <summary>The user's most recent calculations, newest first.</summary>
    Task<IReadOnlyList<Calculation>> ListAsync(string userId, CancellationToken ct);

    Task ClearAsync(string userId, CancellationToken ct);
}
