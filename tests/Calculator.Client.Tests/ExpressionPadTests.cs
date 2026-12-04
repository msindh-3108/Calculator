using NUnit.Framework;

namespace Calculator.Client.Tests;

[TestFixture]
public sealed class ExpressionPadTests
{
    /// <summary>
    /// Presses keys written as words: digits and "." are digit keys, "back", "neg" and "clear"
    /// are those keys, "_" separates the tokens of one scientific key, and the rest is inserted.
    /// </summary>
    private static ExpressionPad Press(string keys, ExpressionPad? pad = null)
    {
        pad ??= new ExpressionPad();
        foreach (var key in keys.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (key == "back") pad.Backspace();
            else if (key == "neg") pad.Negate();
            else if (key == "clear") pad.Clear();
            else if (key is [var c] && (char.IsAsciiDigit(c) || c == '.')) pad.Digit(c);
            else pad.Insert(key.Replace('_', ' '));
        }

        return pad;
    }

    [TestCase("", "0")]
    [TestCase("1 2 . 5", "12.5")]
    [TestCase(".", "0.")]
    [TestCase("1 . . 2", "1.2")]
    [TestCase("0 7", "7")]
    [TestCase("2 + 3 * 4", "2 + 3 × 4")]
    [TestCase("8 / 2 - 1", "8 ÷ 2 − 1")]
    [TestCase("2 + *", "2 × ")]
    [TestCase("+ 2", "0 + 2")]
    [TestCase("- 2", "−2")]
    [TestCase("!", "0!")]
    [TestCase("sin_( 3 0 )", "sin(30)")]
    [TestCase("( - 2", "(−2")]
    [TestCase("5 10_^ 2", "5 × 10 ^ 2")]
    [TestCase("pi", "π")]
    [TestCase("1 2 back", "1")]
    [TestCase("1 back", "0")]
    [TestCase("back", "0")]
    [TestCase("sin_( back", "0")]
    [TestCase("( back", "0")]
    [TestCase("2 + ( back", "2 + ")]
    [TestCase("5 neg", "−5")]
    [TestCase("5 neg neg", "5")]
    [TestCase("neg", "−")]
    [TestCase("neg neg", "0")]
    [TestCase("2 + 5 neg", "2 + −5")]
    [TestCase("2 + 5 neg neg", "2 + 5")]
    [TestCase("( 5 neg neg", "(5")]
    [TestCase("2 - 5 neg", "2 − −5")]
    [TestCase("9 clear", "0")]
    public void ShowsWhatWasTyped(string keys, string shown) =>
        Assert.That(Press(keys).Display, Is.EqualTo(shown));

    [TestCase("( ( 2 + 1", "( ( 2 + 1 ) )")]
    [TestCase("2 )", "2 )")]
    [TestCase("sin_( 3 0", "sin ( 30 )")]
    public void ClosesOpenBracketsWhenSending(string keys, string sent) =>
        Assert.That(Press(keys).Expression, Is.EqualTo(sent));

    [Test]
    public void ShowsAResultAndStartsOverOnADigit()
    {
        var pad = Press("2");
        pad.ShowResult("1 + 1", "2", fromCache: false);

        Assert.That(pad.Done, Is.True);
        Assert.That(pad.Previous, Is.EqualTo("1 + 1 ="));
        Assert.That(Press("7", pad).Display, Is.EqualTo("7"));
        Assert.That(pad.Done, Is.False);
    }

    [TestCase("+ 1", "(-4) + 1")]
    [TestCase("^_2", "(-4) ^ 2")]
    [TestCase("sin_(", "sin(")]
    [TestCase("back", "0")]
    [TestCase("neg", "4")]
    public void ContinuesFromANegativeCachedResult(string keys, string shown)
    {
        var pad = new ExpressionPad();
        pad.ShowResult("0 - 4", "-4", fromCache: true);

        Assert.That(pad.Previous, Is.EqualTo("cached · 0 - 4 ="));
        Assert.That(Press(keys, pad).Display.Replace("−", "-"), Is.EqualTo(shown));
    }

    [TestCase("", "7")]
    [TestCase("9", "7")]
    [TestCase("9 +", "9 + 7")]
    [TestCase("(", "(7")]
    public void ReusesAnEarlierResult(string keys, string shown)
    {
        var pad = Press(keys);

        pad.UseResult("7");

        Assert.That(pad.Display, Is.EqualTo(shown));
    }

    [Test]
    public void ReusingAResultReplacesAShownOne()
    {
        var pad = new ExpressionPad();
        pad.ShowResult("1 + 1", "2", fromCache: false);

        pad.UseResult("-3");

        Assert.That(pad.Display, Is.EqualTo("(-3)"));
        Assert.That(pad.Done, Is.False);
    }

    [Test]
    public void LimitsTheLengthOfANumberAndOfTheCalculation()
    {
        var number = Press(string.Join(' ', Enumerable.Repeat("1", 40)));
        Assert.That(number.Display, Has.Length.EqualTo(ExpressionPad.MaxNumberLength));

        var pad = Press(string.Join(' ', Enumerable.Repeat("1 +", 200)));
        var full = pad.Expression;

        Assert.That(full.Length, Is.LessThanOrEqualTo(ExpressionPad.MaxLength));
        Assert.That(Press("5", pad).Expression, Is.EqualTo(full));
        Assert.That(Press("pi", pad).Expression, Is.EqualTo(full));
    }
}
