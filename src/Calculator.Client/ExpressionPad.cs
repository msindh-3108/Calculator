using System.Text;

namespace Calculator.Client;

/// <summary>
/// The calculation being typed, as a list of tokens, and the rules for each key.
/// It does no arithmetic: the server does that when "=" is pressed.
/// </summary>
public sealed class ExpressionPad
{
    public const int MaxLength = 400;
    public const int MaxNumberLength = 29;

    private static readonly Dictionary<string, string> Labels = new()
    {
        ["*"] = "×", ["/"] = "÷", ["-"] = "−", ["pi"] = "π", ["sqrt"] = "√",
        ["asin"] = "sin⁻¹", ["acos"] = "cos⁻¹", ["atan"] = "tan⁻¹"
    };

    private static readonly HashSet<string> Binary = ["+", "-", "*", "/", "^"];
    private static readonly HashSet<string> Suffixes = ["!", "%", ")"];
    private static readonly HashSet<string> Functions =
        ["sin", "cos", "tan", "asin", "acos", "atan", "ln", "log", "sqrt"];

    private readonly List<string> tokens = [];

    /// <summary>True while a result is on screen.</summary>
    public bool Done { get; private set; }

    /// <summary>The calculation that produced the result.</summary>
    public string Previous { get; private set; } = "";

    public bool IsEmpty => tokens.Count == 0;

    private string Last => tokens.Count == 0 ? "" : tokens[^1];

    private bool Room => string.Join(' ', tokens).Length < MaxLength - 8;

    /// <summary>The text for the screen.</summary>
    public string Display
    {
        get
        {
            var text = new StringBuilder();
            foreach (var token in tokens)
            {
                var label = Labels.GetValueOrDefault(token, token);
                var spaced = Binary.Contains(token) && text.Length > 0 && text[^1] is not ('(' or ' ');
                text.Append(spaced ? $" {label} " : label);
            }

            return text.Length == 0 ? "0" : text.ToString();
        }
    }

    /// <summary>The text to send, with any brackets still open closed.</summary>
    public string Expression
    {
        get
        {
            var open = tokens.Count(t => t == "(") - tokens.Count(t => t == ")");
            return string.Join(' ', tokens.Concat(Enumerable.Repeat(")", Math.Max(0, open))));
        }
    }

    public void Clear()
    {
        tokens.Clear();
        Done = false;
    }

    /// <summary>A digit or the decimal point.</summary>
    public void Digit(char character)
    {
        if (Done) Clear();
        if (!IsNumber(Last))
        {
            if (Room) tokens.Add(character == '.' ? "0." : character.ToString());
            return;
        }

        var value = Last;
        if (character == '.')
        {
            if (value.Contains('.')) return;
            value += ".";
        }
        else if (value == "0")
        {
            value = character.ToString();
        }
        else if (value.Length < MaxNumberLength && Room)
        {
            value += character;
        }

        tokens[^1] = value;
    }

    /// <summary>An operator, bracket, function or constant; may hold several tokens, such as "^ 2".</summary>
    public void Insert(string text)
    {
        var parts = text.Split(' ');
        var first = parts[0];
        var continues = Binary.Contains(first) || Suffixes.Contains(first);

        if (Done && !continues) Clear();
        Done = false;

        if (continues && IsEmpty && first != "-") tokens.Add("0");
        // A second operator in a row replaces the first.
        if (Binary.Contains(first) && Binary.Contains(Last)) tokens.RemoveAt(tokens.Count - 1);
        // Keeps "5" followed by "10 ^" from merging into one number.
        if (IsNumber(first) && IsNumber(Last)) tokens.Add("*");

        if (Room) tokens.AddRange(parts);
    }

    public void Backspace()
    {
        if (Done)
        {
            Clear();
            return;
        }

        if (IsEmpty) return;
        if (IsNumber(Last) && Last.Length > 1)
        {
            tokens[^1] = Last[..^1];
            return;
        }

        // A function and its bracket are removed together.
        var removed = Last;
        tokens.RemoveAt(tokens.Count - 1);
        if (removed == "(" && Functions.Contains(Last)) tokens.RemoveAt(tokens.Count - 1);
    }

    /// <summary>The ± key.</summary>
    public void Negate()
    {
        Done = false;
        if (Last.StartsWith("(-", StringComparison.Ordinal))
        {
            tokens[^1] = Last[2..^1];
            return;
        }

        var at = IsNumber(Last) ? tokens.Count - 1 : tokens.Count;
        var signed = at > 0 && tokens[at - 1] == "-"
            && (at == 1 || Binary.Contains(tokens[at - 2]) || tokens[at - 2] == "(");
        if (signed) tokens.RemoveAt(at - 1);
        else tokens.Insert(at, "-");
    }

    public void ShowResult(string calculation, string result, bool fromCache)
    {
        Previous = $"{(fromCache ? "cached · " : "")}{calculation} =";
        tokens.Clear();
        tokens.Add(Operand(result));
        Done = true;
    }

    /// <summary>Puts an earlier result into the calculation.</summary>
    public void UseResult(string result)
    {
        if (Done) Clear();
        if (!Binary.Contains(Last) && Last != "(") tokens.Clear();
        tokens.Add(Operand(result));
    }

    // Negative results are bracketed, so that squaring them works.
    private static string Operand(string result) => result.StartsWith('-') ? $"({result})" : result;

    private static bool IsNumber(string token) =>
        token.Length > 0 && token.All(c => char.IsAsciiDigit(c) || c == '.');
}
