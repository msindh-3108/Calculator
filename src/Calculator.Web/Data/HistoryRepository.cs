using Calculator.Core;
using Microsoft.EntityFrameworkCore;

namespace Calculator.Web.Data;

public sealed class HistoryRepository(AppDbContext db) : IHistoryRepository
{
    public const int PageSize = CalculatorLimits.HistorySize;

    public async Task AddAsync(Calculation calculation, CancellationToken ct)
    {
        db.History.Add(new HistoryRow
        {
            UserId = calculation.UserId,
            Expression = calculation.Expression,
            Result = calculation.Result,
            CreatedUtc = calculation.CreatedUtc
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<Calculation>> ListAsync(string userId, CancellationToken ct)
    {
        var rows = await db.History
            .AsNoTracking()
            .Where(row => row.UserId == userId)
            .OrderByDescending(row => row.Id)
            .Take(PageSize)
            .ToListAsync(ct);

        // SQLite does not keep DateTimeKind, so restore UTC for correct display.
        return rows
            .Select(row => new Calculation(
                row.UserId, row.Expression, row.Result,
                DateTime.SpecifyKind(row.CreatedUtc, DateTimeKind.Utc)))
            .ToList();
    }

    public async Task ClearAsync(string userId, CancellationToken ct) =>
        await db.History.Where(row => row.UserId == userId).ExecuteDeleteAsync(ct);
}
