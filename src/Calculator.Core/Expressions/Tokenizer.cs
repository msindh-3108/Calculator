namespace Calculator.Core;

internal static class Tokenizer
{
    /// <summary>Splits text into numbers, names and single-character symbols. Spaces are optional.</summary>
    public static List<string> Split(string text, IOperationFactory factory)
    {
        var tokens = new List<string>();
        var i = 0;
        while (i < text.Length)
        {
            var start = i;
            if (char.IsWhiteSpace(text[i]))
            {
                i++;
                continue;
            }

            if (char.IsAsciiDigit(text[i]) || text[i] == '.')
            {
                while (i < text.Length && (char.IsAsciiDigit(text[i]) || text[i] == '.')) i++;
            }
            else if (char.IsAsciiLetter(text[i]))
            {
                while (i < text.Length && char.IsAsciiLetter(text[i])) i++;
            }
            else if (IsSymbol(text[i], factory))
            {
                i++;
            }
            else
            {
                throw new FormatException($"\"{text[i]}\" cannot be used in a calculation.");
            }

            tokens.Add(text[start..i]);
        }

        return tokens;
    }

    // Brackets and signs are part of the grammar; other symbols belong to registered operations.
    private static bool IsSymbol(char character, IOperationFactory factory)
    {
        var symbol = character.ToString();
        return character is '(' or ')' or '+' or '-'
            || factory.Find(symbol) is not null
            || factory.FindUnary(symbol) is not null;
    }
}
