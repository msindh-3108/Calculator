using System.Globalization;
using Calculator.Core;
using NUnit.Framework;

namespace Calculator.Tests;

[TestFixture]
public class DecimalTextTests
{
    [TestCase("12.5", "12.5")]
    [TestCase("  -3 ", "-3")]
    [TestCase("2.500", "2.5")]
    [TestCase("1e3", "1000")]
    [TestCase("0.0000001", "0.0000001")]
    [TestCase("-0.0", "0")]
    public void ParsesAndFormats(string input, string expected)
    {
        Assert.That(DecimalText.TryParse(input, out var value), Is.True);
        Assert.That(DecimalText.Format(value), Is.EqualTo(expected));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("abc")]
    [TestCase("1,5")]
    [TestCase("1e40")]
    public void RejectsInvalidText(string? input) =>
        Assert.That(DecimalText.TryParse(input, out _), Is.False);

    [Test]
    [SetCulture("de-DE")]
    public void IgnoresTheServerCulture()
    {
        Assert.That(CultureInfo.CurrentCulture.Name, Is.EqualTo("de-DE"));
        Assert.That(DecimalText.TryParse("1.5", out var value), Is.True);
        Assert.That(DecimalText.Format(value), Is.EqualTo("1.5"));
    }
}
