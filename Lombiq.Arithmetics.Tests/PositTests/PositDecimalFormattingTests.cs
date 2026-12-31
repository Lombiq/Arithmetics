using System;
using System.Globalization;
using Xunit;

namespace Lombiq.Arithmetics.Tests;

public class PositDecimalFormattingTests
{
    [Fact]
    public void CanonicalTextIsExactAndRoundTrips()
    {
        foreach (var bits in PositUnaryReference.Inputs(8))
        {
            var value = new Posit8E2((byte)bits, fromBitMask: true);
            var text = value.ToString();
            Assert.Equal(PositDecimalReference.Format(bits, 8), text);
            Assert.Equal(bits, value.Parse(text).PositBits);
        }

        foreach (var bits in PositUnaryReference.Inputs(16))
        {
            var value = new Posit16E2((ushort)bits, fromBitMask: true);
            var text = value.ToString();
            Assert.Equal(PositDecimalReference.Format(bits, 16), text);
            Assert.Equal(bits, value.Parse(text).PositBits);
        }

        foreach (var bits in PositUnaryReference.Inputs(32))
        {
            var value = new Posit32E2(bits, fromBitMask: true);
            var text = value.ToString();
            Assert.Equal(PositDecimalReference.Format(bits, 32), text);
            Assert.Equal(text, new Posit32(bits, fromBitMask: true).ToString());
            Assert.Equal(bits, value.Parse(text).PositBits);
            Assert.Equal(bits, Posit32.Parse(text).PositBits);
        }
    }

    [Fact]
    public void ProvidersAndPresentationFormatsAdaptExactText()
    {
        var provider = new NumberFormatInfo { NegativeSign = "minus", NumberDecimalSeparator = "::" };
        var value = new Posit32E2(0xBC00_0000U, fromBitMask: true);
        Assert.Equal("-1.5", value.ToString());
        Assert.Equal("minus1::5", value.ToString(provider));
        Assert.Equal(value, value.Parse(value.ToString("R", provider), provider));
        Assert.Equal("minus1::5", ((Posit32)value).ToString("G", provider));
        Assert.Equal("minus1::50", value.ToString("F2", provider));
        Assert.Equal("NaR", new Posit8E2(0x80, fromBitMask: true).ToString("F2", provider));
        Assert.Throws<FormatException>(() => value.ToString("Q", provider));
        Assert.Equal("NaN", new Posit16E1(0x8000, fromBitMask: true).ToString());
    }

    [Fact]
    public void InvalidCapacityLeavesBufferUntouched()
    {
        var value = new Posit32(uint.MaxValue, fromBitMask: true);
        uint[] buffer = [42];
        Assert.Equal(PositDecimal.CapacityExceeded, value.FormatDecimal(buffer, 123, out var length));
        Assert.Equal(0, length);
        Assert.Equal(PositDecimal.CapacityExceeded, value.FormatDecimal(buffer, 1, out length));
        Assert.Equal(0, length);
        Assert.Equal(42U, buffer[0]);
    }
}
