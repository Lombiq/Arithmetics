using System;
using System.Globalization;
using Xunit;

namespace Lombiq.Arithmetics.Tests;

public class PositDecimalParsingTests
{
    [Fact]
    public void StringAdaptersMatchExactRationals()
    {
        foreach (var (text, expected) in PositDecimalReference.Cases(8))
        {
            Assert.Equal(expected, default(Posit8E2).Parse(text).PositBits);
            Assert.True(default(Posit8E2).TryParse(text, out var value), text);
            Assert.Equal(expected, value.PositBits);
        }

        foreach (var (text, expected) in PositDecimalReference.Cases(16))
        {
            Assert.Equal(expected, default(Posit16E2).Parse(text).PositBits);
            Assert.True(default(Posit16E2).TryParse(text, out var value), text);
            Assert.Equal(expected, value.PositBits);
        }

        foreach (var (text, expected) in PositDecimalReference.Cases(32))
        {
            Assert.Equal(expected, default(Posit32E2).Parse(text).PositBits);
            Assert.True(default(Posit32E2).TryParse(text, out var value), text);
            Assert.Equal(expected, value.PositBits);
            Assert.Equal(expected, Posit32.Parse(text).PositBits);
            Assert.True(Posit32.TryParse(text, out var compatibility), text);
            Assert.Equal(expected, compatibility.PositBits);
        }
    }

    [Fact]
    public void ExplicitProviderOnlyTranslatesPunctuation()
    {
        var format = new NumberFormatInfo { NegativeSign = "minus", NumberDecimalSeparator = ",", PositiveSign = "plus" };
        Assert.Equal(0xC000_0000U, default(Posit32E2).Parse("minus0,1eplus1", format).PositBits);
        Assert.Throws<FormatException>(() => default(Posit32E2).Parse("-0.1e+1", format));
        Assert.False(default(Posit32E2).TryParse("0,1", out _));
    }

    [Fact]
    public void InvalidTextIsNotZeroOrNaR()
    {
        foreach (var text in PositDecimalReference.Malformed)
        {
            Assert.Throws<FormatException>(() => Posit32.Parse(text));
            Assert.Throws<FormatException>(() => default(Posit16E2).Parse(text));
            Assert.False(Posit32.TryParse(text, out var value));
            Assert.Equal(0U, value.PositBits);
            Assert.False(default(Posit8E2).TryParse(text, out var small));
            Assert.Equal(0, small.PositBits);
        }

        Assert.Throws<ArgumentNullException>(() => Posit32.Parse(null));
        Assert.False(Posit32.TryParse(null, out _));
        var tooLong = new string('0', 129);
        Assert.Throws<OverflowException>(() => default(Posit32E2).Parse(tooLong));
        Assert.False(default(Posit32E2).TryParse(tooLong, out _));
        Assert.Equal(0U, Posit32.ParseDecimal(['1'], 2, out var status).PositBits);
        Assert.Equal(PositDecimal.CapacityExceeded, status);
    }
}
