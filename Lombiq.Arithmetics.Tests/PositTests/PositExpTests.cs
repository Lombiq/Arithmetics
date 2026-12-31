using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Xunit;

namespace Lombiq.Arithmetics.Tests;

public class PositExpTests
{
    [Theory]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(32)]
    public void NaturalExponentialsMatchCertifiedReference(int size)
    {
        foreach (var bits in PositExpReference.Inputs(size))
        {
            var expected = PositExpReference.Exp(bits, size);
            var actual = size switch
            {
                8 => Posit8E2.Exp(new Posit8E2((byte)bits, true)).PositBits,
                16 => Posit16E2.Exp(new Posit16E2((ushort)bits, true)).PositBits,
                _ => Posit32E2.Exp(new Posit32E2(bits, true)).PositBits,
            };
            Assert.True(expected == actual, $"posit{size} exp(0x{bits:X8}): expected 0x{expected:X8}, got 0x{actual:X8}.");
            if (size == 32) Assert.Equal(expected, Posit32.Exp(new Posit32(bits, true)).PositBits);
        }
    }

    [Theory]
    [InlineData(0U, 0x40000000U)]
    [InlineData(0x80000000U, 0x80000000U)]
    [InlineData(0x40000000U, 0x4ADF8546U)] // e
    [InlineData(0xC0000000U, 0x33C5AB1BU)] // 1/e
    [InlineData(0x00800000U, 0x40000001U)] // exp(2^-28) > 1 + 2^-28
    [InlineData(0xFF900000U, 0x40000000U)] // exp(-2^-29) > 1 - 2^-29
    [InlineData(0x691CA970U, 0x7FFFFFFEU)] // Last U1 is 2^118.
    [InlineData(0x691CA971U, 0x7FFFFFFFU)]
    [InlineData(0x96E35690U, 2U)] // First positive U1 above minPos is 2^-118.
    [InlineData(0x96E3568FU, 1U)]
    public void ReferenceMatchesKnownEncodings(uint bits, uint expected) =>
        Assert.Equal(expected, PositExpReference.Exp(bits, 32));

    [Fact]
    public void CompiledConstantsMatchCertifiedFloors()
    {
        var helper = typeof(Posit32).Assembly.GetType("Lombiq.Arithmetics.PositHelper", throwOnError: true);
        // Bound ln(2) by twice the atanh series at 1/3, with a geometric tail (ticket 20).
        var unit = BigInteger.One << 128;
        var log = BigInteger.Zero;
        for (var k = 1; k < 80; k += 2) log += (2 * unit) / (k * BigInteger.Pow(3, k));
        var conversion = (unit << 63) / log;
        Assert.Equal(conversion, (unit << 63) / (log + 41));
        Assert.Equal((ulong)conversion, helper.GetField("Log2E").GetRawConstantValue());

        var fraction = helper.GetMethod("Exp2Fraction").CreateDelegate<Func<ulong, ulong>>();
        for (var bit = 1; bit <= 64; bit++)
        {
            var (lower, upper) = PositExp2Reference.EncloseFraction(1, bit);
            const int shift = PositExp2Reference.Precision - 63;
            Assert.Equal(lower >> shift, upper >> shift);
            Assert.Equal((ulong)(lower >> shift), fraction(1UL << (64 - bit)));
        }

        // Even the largest product leaves room for the relative truncation correction.
        var maximum = fraction(ulong.MaxValue);
        Assert.True(maximum <= ulong.MaxValue - (maximum >> 58));
    }

    // Split each signed binade into blocks x = u + v, v >= 0. The Q62 high product screens every
    // possible U1; only candidates close to that grid need full independent rounding (ticket 20).
    [Fact]
    public void EveryRoundingDecisionIsResolved()
    {
        var hard = new ConcurrentBag<uint>();
        Parallel.For(-30, 7, scale =>
        {
            var bits = 27 - (scale >= 0 ? scale / 4 : (-1 - scale) / 4);
            var count = 1 << bits;
            var low = new ulong[1 << (bits / 2)];
            for (var i = 0; i < low.Length; i++) low[i] = NormalizedFloor(i, scale - bits, out _);

            foreach (var start in new[] { count, 1 - (2 * count) })
            {
                for (var prefix = start; prefix < start + count; prefix += low.Length)
                {
                    var high = NormalizedFloor(prefix, scale - bits, out var power);
                    for (var i = 0; i < low.Length; i++)
                    {
                        var result = Math.BigMul(high, low[i], out _);
                        if (((result + 256) & ((1UL << 34) - 1)) > 512) continue;

                        // Discard grid points that aren't U1 boundaries at this precision.
                        if (PositRoundingReference.Round(new(result - 256, power - 62), 32) ==
                            PositRoundingReference.Round(new(result + 256, power - 62), 32)) continue;

                        var value = PositEncodingReference.FromDyadic(prefix + i, scale - bits);
                        var raw = PositUnaryReference.EncodeExact(value, 32);
                        hard.Add(raw);
                        var expected = PositExpReference.Exp(raw, 32);
                        Assert.Equal(expected, Posit32E2.Exp(new Posit32E2(raw, true)).PositBits);
                        Assert.Equal(expected, Posit32.Exp(new Posit32(raw, true)).PositBits);
                    }
                }
            }
        });

        Assert.Equal(PositExpReference.HardCases.ToArray(), hard.Order());
    }

    private static ulong NormalizedFloor(int numerator, int exponent, out int power)
    {
        var (lower, upper) = PositExpReference.Enclose(new(numerator, exponent));
        var shift = (int)lower.GetBitLength() - 64;
        power = shift + 63 - PositExpReference.Precision;
        Assert.Equal(lower >> shift, upper >> shift);
        return (ulong)(lower >> shift);
    }
}
