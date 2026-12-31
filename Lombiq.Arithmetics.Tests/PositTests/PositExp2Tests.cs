using System;
using System.Threading.Tasks;
using Xunit;

namespace Lombiq.Arithmetics.Tests;

public class PositExp2Tests
{
    [Theory]
    [InlineData(16)]
    [InlineData(32)]
    public void WidePowersMatchCertifiedReference(int size)
    {
        foreach (var bits in PositExp2Reference.Inputs(size))
        {
            var expected = PositExp2Reference.Exp2(bits, size);
            var actual = size == 16
                ? Posit16E2.Exp2(new Posit16E2((ushort)bits, true)).PositBits
                : Posit32E2.Exp2(new Posit32E2(bits, true)).PositBits;
            Assert.True(expected == actual, $"posit{size} exp2(0x{bits:X8}): expected 0x{expected:X8}, got 0x{actual:X8}.");
            if (size == 32) Assert.Equal(expected, Posit32.Exp2(new Posit32(bits, true)).PositBits);
        }
    }

    [Theory]
    [InlineData(16, 0x66C0U, 0x7FFEU)] // +54: U1 between maxPos / 16 and maxPos
    [InlineData(16, 0x9940U, 2U)] // -54: U1 between minPos and 16 * minPos
    [InlineData(32, 0x6B600000U, 0x7FFFFFFEU)] // +118
    [InlineData(32, 0x94A00000U, 2U)] // -118
    public void TruncatedExponentTiesChooseEven(int size, uint bits, uint expected) =>
        Assert.Equal(expected, PositExp2Reference.Exp2(bits, size));

    // Enumerate the two fractional grids per binade, sharing prefix products. The union also covers
    // all fractions from |x| >= 1 and posit16. See ticket 18 for the domain reduction and error proof.
    [Fact]
    public void EveryWideFractionPreservesAllRoundingBits()
    {
        var roots = new ulong[50];
        for (var bit = 1; bit <= 49; bit++)
        {
            var (lower, upper) = PositExp2Reference.EncloseFraction(1, bit);
            const int shift = PositExp2Reference.Precision - 63;
            Assert.Equal(lower >> shift, upper >> shift);
            roots[bit] = (ulong)(lower >> shift);
        }

        Parallel.For(1, 30, exponent =>
        {
            var places = exponent + 27 - ((exponent - 1) / 4);
            var negativePrefix = 1UL << 63;
            for (var bit = 1; bit < exponent; bit++) negativePrefix = Multiply(negativePrefix, roots[bit]);

            Visit(roots, roots[exponent], 1, exponent, places);
            Visit(roots, negativePrefix, (1UL << exponent) - 2, exponent, places);
        });

        // The negative grids include their left endpoint instead of their right. Only this endpoint is missing.
        var last = 1UL << 63;
        for (var bit = 1; bit <= 29; bit++) last = Multiply(last, roots[bit]);
        Visit(roots, last, (1UL << 29) - 1, 29, 29);
    }

    private static ulong Multiply(ulong left, ulong right) => (ulong)(((UInt128)left * right) >> 63);

    private static void Visit(ulong[] roots, ulong product, ulong prefix, int bit, int places)
    {
        if (bit < places)
        {
            Visit(roots, product, prefix << 1, bit + 1, places);
            Visit(roots, Multiply(product, roots[bit + 1]), (prefix << 1) + 1, bit + 1, places);
        }
        else if ((product & ((1UL << 35) - 1)) >= (1UL << 35) - 196)
        {
            // The one-sided error could reach the next multiple of 2^-28. Resolve with independent bounds.
            var (lower, upper) = PositExp2Reference.EncloseFraction(prefix, places);
            const int shift = PositExp2Reference.Precision - 28;
            Assert.Equal(lower >> shift, upper >> shift);
            Assert.Equal((ulong)(lower >> shift), product >> 35);
        }
    }
}
