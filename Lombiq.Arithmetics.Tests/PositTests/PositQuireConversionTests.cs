using System;
using Xunit;

namespace Lombiq.Arithmetics.Tests;

public class PositQuireConversionTests
{
    [Fact]
    public void Posit8ConversionsMatchTheStandard() =>
        Verify(8, bits => (Quire)new Posit8E2((byte)bits, fromBitMask: true), q => new Posit8E2(q).PositBits);

    [Fact]
    public void Posit16ConversionsMatchTheStandard() =>
        Verify(16, bits => (Quire)new Posit16E2((ushort)bits, fromBitMask: true), q => new Posit16E2(q).PositBits);

    [Fact]
    public void Posit32E2ConversionsMatchTheStandard() =>
        Verify(32, bits => (Quire)new Posit32E2(bits, fromBitMask: true), q => new Posit32E2(q).PositBits);

    [Fact]
    public void Posit32ConversionsMatchTheStandard() =>
        Verify(32, bits => (Quire)new Posit32(bits, fromBitMask: true), q => new Posit32(q).PositBits);

    [Fact]
    public void ExtremeRegimeTieIsNotAnArithmeticMidpoint()
    {
        // Posit8 encodings 1 and 2 represent 2^-24 and 2^-20. Their U1 boundary is 2^-22, or 2^26 quire units.
        const ulong tie = 1UL << 26;
        Assert.Equal(1, new Posit8E2(new Quire([tie - 1], 128)).PositBits);
        Assert.Equal(2, new Posit8E2(new Quire([tie], 128)).PositBits);
        Assert.Equal(2, new Posit8E2(new Quire([tie + 1], 128)).PositBits);
    }

    private static void Verify(int size, Func<uint, Quire> toQuire, Func<Quire, uint> toPosit)
    {
        var width = (ushort)(16 * size);
        Assert.Throws<ArgumentException>(() => toPosit(new Quire((ushort)(size == 8 ? 256 : 128))));
        Assert.Throws<ArgumentException>(() => toPosit(new Quire((ushort)(width - 1))));
        Assert.Throws<ArgumentException>(() => toPosit(new Quire(new ulong[(width / 64) + 1], width)));

        foreach (var bits in PositUnaryReference.Inputs(size))
        {
            var expected = PositQuireReference.Segments(PositQuireReference.ToQuire(bits, size), size);
            var quire = toQuire(bits);
            Assert.Equal(width, quire.Size);
            Assert.True(expected.AsSpan().SequenceEqual(quire.Segments), $"pToQ({size}, 0x{bits:X8})");
            Assert.Equal(bits, toPosit(quire));
            Assert.True(expected.AsSpan().SequenceEqual(quire.Segments));
        }

        foreach (var raw in PositQuireReference.QuireInputs(size))
        {
            var segments = PositQuireReference.Segments(raw, size);
            var quire = new Quire(segments);
            Assert.Equal(width, quire.Size);
            var expected = PositQuireReference.ToPosit(raw, size);
            var actual = toPosit(quire);
            Assert.True(expected == actual, $"qToP({size}, {raw}): expected 0x{expected:X8}, got 0x{actual:X8}");
            Assert.True(segments.AsSpan().SequenceEqual(quire.Segments));
        }
    }
}
