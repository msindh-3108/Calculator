using System.Globalization;

namespace Calculator.Core;

/// <summary>Culture-independent conversion between user text and decimal.</summary>
public static class DecimalText
{
    /// <summary>
    /// Accepts "." as the decimal separator and rejects thousands separators,
    /// so "1,5" is an error instead of silently becoming 15.
    /// </summary>
    public static bool TryParse(string? text, out decimal value) =>
        decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);

    /// <summary>Plain notation without trailing zeros: 2.50 becomes "2.5".</summary>
    public static string Format(decimal value) =>
        value.ToString("0.############################", CultureInfo.InvariantCulture);
}
