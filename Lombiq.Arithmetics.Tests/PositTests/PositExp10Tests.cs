using System;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Lombiq.Arithmetics.Tests;

public class PositExp10Tests
{
    [Theory]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(32)]
    public void PowersMatchCertifiedReference(int size)
    {
        foreach (var bits in PositExp2Reference.Exp10Inputs(size))
        {
            var expected = PositExp2Reference.Exp10(bits, size);
            var actual = size switch
            {
                8 => Posit8E2.Exp10(new Posit8E2((byte)bits, true)).PositBits,
                16 => Posit16E2.Exp10(new Posit16E2((ushort)bits, true)).PositBits,
                _ => Posit32E2.Exp10(new Posit32E2(bits, true)).PositBits,
            };
            Assert.True(expected == actual, $"posit{size} exp10(0x{bits:X8}): expected 0x{expected:X8}, got 0x{actual:X8}.");
            if (size == 32) Assert.Equal(expected, Posit32.Exp10(new Posit32(bits, true)).PositBits);
        }
    }

    [Theory]
    [InlineData(8, 0x40U, 0x5AU)] // 10^1
    [InlineData(16, 0x5000U, 0x7938U)] // 10^4 ties, lower is even
    [InlineData(32, 0U, 0x40000000U)]
    [InlineData(32, 0x80000000U, 0x80000000U)]
    [InlineData(32, 0x6470B073U, 0x7FFFFFFEU)] // last U1 is 2^118
    [InlineData(32, 0x6470B074U, 0x7FFFFFFFU)]
    [InlineData(32, 0x9B8F4F8DU, 2U)] // first U1 is 2^-118
    [InlineData(32, 0x9B8F4F8CU, 1U)]
    public void ReferenceMatchesKnownPowers(int size, uint bits, uint expected) =>
        Assert.Equal(expected, PositExp2Reference.Exp10(bits, size));

    [Fact]
    public void CompiledConstantsMatchCertifiedFloors()
    {
        // Bracket 10/8 between powers of two at consecutive Q62 exponents.
        var fraction = PositHelper.Log2Ten - (3UL << 62);
        var target = (BigInteger)5 << (PositExp2Reference.Precision - 2);
        Assert.True(PositExp2Reference.EncloseFraction(fraction, 62).Upper < target);
        Assert.True(PositExp2Reference.EncloseFraction(fraction + 1, 62).Lower > target);

        for (var bit = 1; bit <= 64; bit++)
        {
            var (lower, upper) = PositExp2Reference.EncloseFraction(1, bit);
            const int shift = PositExp2Reference.Precision - 63;
            Assert.Equal(lower >> shift, upper >> shift);
            Assert.Equal((ulong)(lower >> shift), PositHelper.Exp2Fraction(1UL << (64 - bit)));
        }
    }

    [Fact]
    public void EveryRoundingDecisionIsResolved()
    {
        var candidates = 0;
        Parallel.For(-31, 6, scale =>
        {
            var bits = 27 - ((scale < 0 ? -scale - 1 : scale) / 4);
            var places = bits - scale;
            var split = bits / 2;
            foreach (var sign in new[] { -1, 1 })
            {
                var low = new ulong[1 << split];
                for (var i = 0; i < low.Length; i++) low[i] = NormalizedPower(sign * i, places);
                for (var prefix = 1 << bits; prefix < 2 << bits; prefix += low.Length)
                {
                    var high = NormalizedPower(sign * prefix, places);
                    for (var i = 0; i < low.Length; i++)
                    {
                        // The two normalized factors give a product in [1,4) in Q62. Screen every multiple
                        // of 2^-28 (a superset of U1), allowing for both errors; see ticket 22.
                        var product = Math.BigMul(high, low[i], out _);
                        if (((product + 1024) & ((1UL << 34) - 1)) > 2048) continue;

                        var value = PositEncodingReference.FromDyadic(sign * (prefix + i), -places);
                        var raw = PositUnaryReference.EncodeExact(value, 32);
                        var expected = PositExp2Reference.Exp10(raw, 32);
                        Assert.Equal(expected, Posit32E2.Exp10(new Posit32E2(raw, true)).PositBits);
                        Assert.Equal(expected, Posit32.Exp10(new Posit32(raw, true)).PositBits);
                        Interlocked.Increment(ref candidates);
                    }
                }
            }
        });

        Assert.Equal(426, candidates);
    }

    private static ulong NormalizedPower(int numerator, int places)
    {
        var (lower, upper, denominator) = PositExp2Reference.EnclosePowerOfTen(numerator, places);
        var shift = 64 + (int)(denominator.GetBitLength() - lower.GetBitLength());
        if ((lower << shift) >= denominator << 64) shift--;
        var floor = (lower << shift) / denominator;
        Assert.Equal(floor, (upper << shift) / denominator);
        return (ulong)floor;
    }
}
