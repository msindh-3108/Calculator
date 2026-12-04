namespace Calculator.Core;

/// <summary>
/// Precedence-climbing parser: brackets, then functions and suffixes, then binary operators
/// by their precedence. Operations come from the factory, so new ones need no changes here.
/// </summary>
public sealed class ExpressionEvaluator(IOperationFactory factory) : IExpressionEvaluator
{
    public const int MaxLength = 400;
    private const int SignificantDigits = 24;

    public Evaluation Evaluate(string text, AngleUnit unit = AngleUnit.Degrees)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length > MaxLength) throw new FormatException("That calculation is too long.");

        var parser = new Parser(factory, Tokenizer.Split(text, factory), unit);
        var value = parser.ParseExpression(0);
        parser.ExpectEnd();
        return new Evaluation(parser.Normalized, Round(value));
    }

    // Hides the last digits of repeating fractions, so that 1 / 3 * 3 shows 1.
    private static decimal Round(decimal value)
    {
        var whole = Math.Abs(decimal.Truncate(value));
        if (value == decimal.Truncate(value)) return value;

        var digits = whole == 0 ? 0 : whole.ToString(System.Globalization.CultureInfo.InvariantCulture).Length;
        return Math.Round(value, Math.Max(0, SignificantDigits - digits));
    }

    private sealed class Parser(IOperationFactory factory, List<string> tokens, AngleUnit unit)
    {
        private readonly System.Text.StringBuilder normalized = new();
        private int position;

        public string Normalized => normalized.ToString();

        private string? Next => position < tokens.Count ? tokens[position] : null;

        public decimal ParseExpression(int minimumPrecedence)
        {
            var left = ParseSigned();
            while (Next is { } token)
            {
                // "2(3)" and "2pi" mean multiplication, unless the word is itself an operation.
                var named = factory.Find(token);
                var implied = named is null && (token == "(" || char.IsAsciiLetter(token[0]));
                var operation = implied ? factory.Find("*") : named;
                if (operation is null || operation.Precedence < minimumPrecedence) break;

                if (!implied)
                {
                    Take();
                    normalized.Insert(normalized.Length - token.Length, ' ').Append(' ');
                }

                var next = operation.IsRightAssociative ? operation.Precedence : operation.Precedence + 1;
                left = operation.Execute(left, ParseExpression(next));
            }

            return left;
        }

        public void ExpectEnd()
        {
            if (Next is not null) throw Invalid();
        }

        private decimal ParseSigned()
        {
            if (Next is "-" or "+")
            {
                var negative = Take() == "-";
                // A sign binds looser than a power: -2^2 is -4.
                var operand = ParseExpression(factory.Find("^")?.Precedence ?? int.MaxValue);
                return negative ? -operand : operand;
            }

            var value = ParseValue();
            while (Next is { } token && factory.FindUnary(token) is { IsPostfix: true } suffix)
            {
                Take();
                value = suffix.Execute(value, unit);
            }

            return value;
        }

        private decimal ParseValue()
        {
            var token = Next ?? throw Invalid();

            if (token == "(") return ParseBracketed();

            if (char.IsAsciiDigit(token[0]) || token[0] == '.')
            {
                if (!DecimalText.TryParse(token, out var number)) throw Invalid();
                position++;
                normalized.Append(DecimalText.Format(number));
                return number;
            }

            if (token is "pi" or "e")
            {
                Take();
                // pi, or Euler's number.
                return token == "pi" ? 3.1415926535897932384626433833m : 2.7182818284590452353602874714m;
            }

            if (factory.FindUnary(token) is { IsPostfix: false } function)
            {
                Take();
                if (Next != "(") throw new FormatException($"Put a bracket after {function.DisplaySymbol}.");
                return function.Execute(ParseBracketed(), unit);
            }

            throw Invalid();
        }

        private decimal ParseBracketed()
        {
            Take();
            var value = ParseExpression(0);
            if (Next != ")") throw new FormatException("A closing bracket is missing.");
            Take();
            return value;
        }

        private string Take()
        {
            var token = tokens[position++];
            normalized.Append(token);
            return token;
        }

        private static FormatException Invalid() => new("That calculation is not complete or not valid.");
    }
}
