using Calculator.Core;
using Microsoft.Extensions.Caching.Memory;

namespace Calculator.Web.Infrastructure;

/// <summary>
/// Reuses earlier results (Decorator pattern). Arithmetic is deterministic, so the same
/// expression in the same angle unit always has the same answer. Errors are not cached.
/// </summary>
public sealed class CachingExpressionEvaluator(IExpressionEvaluator inner, IMemoryCache cache) : IExpressionEvaluator
{
    public const int Capacity = 1000;

    public Evaluation Evaluate(string text, AngleUnit unit = AngleUnit.Degrees)
    {
        ArgumentNullException.ThrowIfNull(text);

        // Extra spaces do not make it a different calculation.
        var key = (unit, string.Join(' ', text.Split(' ', StringSplitOptions.RemoveEmptyEntries)));
        if (cache.Get<Evaluation>(key) is { } known)
        {
            return known with { FromCache = true };
        }

        var evaluation = inner.Evaluate(text, unit);
        cache.Set(key, evaluation, new MemoryCacheEntryOptions { Size = 1 });
        return evaluation;
    }
}
