using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Xunit;

namespace Lombiq.Arithmetics.Tests;

public class PositExp2Minus1Tests
{
    [Theory]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(32)]
    public void DifferencesMatchCertifiedReference(int size)
    {
        foreach (var bits in PositExp2Reference.Inputs(size, minusOne: true))
        {
            var expected = PositExp2Reference.Exp2Minus1(bits, size);
            var actual = size switch
            {
                8 => Posit8E2.Exp2Minus1(new Posit8E2((byte)bits, true)).PositBits,
                16 => Posit16E2.Exp2Minus1(new Posit16E2((ushort)bits, true)).PositBits,
                _ => Posit32E2.Exp2Minus1(new Posit32E2(bits, true)).PositBits,
            };
            Assert.True(expected == actual, $"posit{size} exp2Minus1(0x{bits:X8}): expected 0x{expected:X8}, got 0x{actual:X8}.");
            if (size == 32) Assert.Equal(expected, Posit32.Exp2Minus1(new Posit32(bits, true)).PositBits);
        }
    }

    [Theory]
    [InlineData(0U, 0U)]
    [InlineData(0x80000000U, 0x80000000U)]
    [InlineData(1U, 1U)] // minPos, despite 2^x rounding to one
    [InlineData(0xFFFFFFFFU, 0xFFFFFFFFU)]
    [InlineData(0x40000000U, 0x40000000U)] // 1
    [InlineData(0xC0000000U, 0xC8000000U)] // -1 gives -1/2
    [InlineData(0x9CC00000U, 0xC0000000U)] // -29: exact U1 tie rounds to -1
    [InlineData(0x9CC00001U, 0xC0000001U)]
    [InlineData(0x6B600000U, 0x7FFFFFFEU)] // 2^118 - 1 lies just below the last U1
    [InlineData(0x6B600001U, 0x7FFFFFFFU)]
    public void ReferenceMatchesHandDerivedDifferences(uint bits, uint expected) =>
        Assert.Equal(expected, PositExp2Reference.Exp2Minus1(bits, 32));

    // Small binades use grid = -e, the unit intervals above one use grid = floor(|x|).
    // Split each grid into two tables so the independent enclosure needs just one multiply per input.
    [Fact]
    public void EveryNonintegralRoundingDecisionIsResolved()
    {
        var hard = new ConcurrentBag<uint>();
        Parallel.For(-112, 120, grid =>
        {
            if (grid == 0) return;
            var e = Math.Max(0, -grid);
            var whole = Math.Max(0, grid);
            var scale = BitOperations.Log2((uint)whole);
            var bits = e > 0 ? 27 - ((e - 1) / 4) : 27 - (scale / 4) - scale;
            var split = bits / 2;
            var start = e > 0 ? 1 << bits : 0;
            var baseline = (1UL << 63) - (whole < 64 ? (1UL << 63) >> whole : 0);
            foreach (var negative in new[] { false, true })
            {
                if (negative && whole >= 29) continue;
                var low = new ulong[1 << split];
                for (var i = 0; i < low.Length; i++) low[i] = ScaledDelta(i, bits, e, negative);
                for (var prefix = start; prefix < start + (1 << bits); prefix += low.Length)
                {
                    var high = ScaledDelta(prefix, bits, e, negative);
                    for (var i = prefix == 0 ? 1 : 0; i < low.Length; i++)
                    {
                        // 2^(u+v) - 1 combines the two differences with their product, scaled back by 2^e.
                        var product = Math.BigMul(high, low[i], out var remainder);
                        var cross = e == 0 ? (product << 1) | (remainder >> 63) : e > 64 ? 0 : product >> (e - 1);
                        var delta = negative ? high + low[i] - cross : high + low[i] + cross;
                        var result = baseline + (negative ? delta >> whole : delta);

                        // Every U1 is a multiple of 2^-29 on this scale. Allow both enclosures' errors.
                        if (((result + 96) & ((1UL << 34) - 1)) > 192) continue;

                        var numerator = ((long)whole << bits) + prefix + i;
                        var value = PositEncodingReference.FromDyadic(negative ? -numerator : numerator, -bits - e);
                        var raw = PositUnaryReference.EncodeExact(value, 32);
                        hard.Add(raw);
                        var expected = PositExp2Reference.Exp2Minus1(raw, 32);
                        Assert.Equal(expected, Posit32E2.Exp2Minus1(new Posit32E2(raw, true)).PositBits);
                        Assert.Equal(expected, Posit32.Exp2Minus1(new Posit32(raw, true)).PositBits);
                    }
                }
            }
        });

        Assert.Equal(PositExp2Reference.Minus1HardCases.ToArray(), hard.Order());
    }

    private static ulong ScaledDelta(int numerator, int bits, int e, bool negative)
    {
        var (lower, upper) = PositExp2Reference.EncloseFraction(numerator, bits + e);
        var one = BigInteger.One << PositExp2Reference.Precision;
        var shift = 63 + e;
        var floor = ((lower - one) << shift) / (negative ? lower : one);
        Assert.Equal(floor, ((upper - one) << shift) / (negative ? upper : one));
        return (ulong)floor;
    }
}
