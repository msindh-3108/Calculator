namespace Calculator.Core;

/// <param name="FromCache">True when the result was reused; this is not stored.</param>
public sealed record Calculation(
    string UserId, string Expression, decimal Result, DateTime CreatedUtc, bool FromCache = false);
