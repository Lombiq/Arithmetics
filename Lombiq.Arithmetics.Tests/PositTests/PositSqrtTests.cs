using Xunit;

namespace Lombiq.Arithmetics.Tests;

public class PositSqrtTests
{
    [Theory]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(32)]
    public void SquareRootsMatchExactBoundaryComparisons(int size)
    {
        foreach (var bits in PositSqrtReference.Inputs(size))
        {
            var expected = PositSqrtReference.Sqrt(bits, size);
            var actual = size switch
            {
                8 => Posit8E2.Sqrt(new Posit8E2((byte)bits, true)).PositBits,
                16 => Posit16E2.Sqrt(new Posit16E2((ushort)bits, true)).PositBits,
                _ => Posit32E2.Sqrt(new Posit32E2(bits, true)).PositBits,
            };
            Assert.True(expected == actual, $"posit{size} sqrt(0x{bits:X8}): expected 0x{expected:X8}, got 0x{actual:X8}.");
            if (size == 32) Assert.Equal(expected, Posit32.Sqrt(new Posit32(bits, true)).PositBits);
        }
    }

    [Theory]
    [InlineData(0U, 0U)]
    [InlineData(0x80000000U, 0x80000000U)]
    [InlineData(0xC0000000U, 0x80000000U)]
    [InlineData(1U, 0x00008000U)] // 2^-120 -> 2^-60
    [InlineData(0x7FFFFFFFU, 0x7FFF8000U)] // 2^120 -> 2^60
    [InlineData(0x49000000U, 0x44000000U)] // 2.25 -> 1.5
    // 1 + 2^-27 lies just below (1 + 2^-28)^2; 2.25 + 2^-26 lies just above (1.5 + 2^-28)^2.
    // In the second case only the nonzero remainder distinguishes the root from an even U1 tie.
    [InlineData(0x40000001U, 0x40000000U)]
    [InlineData(0x49000001U, 0x44000001U)]
    public void ReferenceAndBothSurfacesMatchHandDerivedRoots(uint bits, uint expected)
    {
        Assert.Equal(expected, PositSqrtReference.Sqrt(bits, 32));
        Assert.Equal(expected, Posit32E2.Sqrt(new Posit32E2(bits, true)).PositBits);
        Assert.Equal(expected, Posit32.Sqrt(new Posit32(bits, true)).PositBits);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(32)]
    public void ReciprocalSquareRootsMatchExactBoundaryComparisons(int size)
    {
        foreach (var bits in PositSqrtReference.Inputs(size, reciprocal: true))
        {
            var expected = PositSqrtReference.Sqrt(bits, size, reciprocal: true);
            var actual = size switch
            {
                8 => Posit8E2.RSqrt(new Posit8E2((byte)bits, true)).PositBits,
                16 => Posit16E2.RSqrt(new Posit16E2((ushort)bits, true)).PositBits,
                _ => Posit32E2.RSqrt(new Posit32E2(bits, true)).PositBits,
            };
            Assert.True(expected == actual, $"posit{size} rSqrt(0x{bits:X8}): expected 0x{expected:X8}, got 0x{actual:X8}.");
            if (size == 32) Assert.Equal(expected, Posit32.RSqrt(new Posit32(bits, true)).PositBits);
        }
    }

    [Theory]
    [InlineData(0U, 0x80000000U)]
    [InlineData(0x80000000U, 0x80000000U)]
    [InlineData(0xC0000000U, 0x80000000U)]
    [InlineData(1U, 0x7FFF8000U)] // 2^-120 -> 2^60
    [InlineData(0x7FFFFFFFU, 0x00008000U)] // 2^120 -> 2^-60
    [InlineData(0x30000000U, 0x48000000U)] // 1/4 -> 2
    [InlineData(0x50000000U, 0x38000000U)] // 4 -> 1/2
    // sqrt(1 + 2^-27) rounds to 1, but its exact reciprocal rounds to the predecessor of 1.
    [InlineData(0x40000001U, 0x3FFFFFFFU)]
    // (1 - 2^-27) * (1 + 2^-28)^2 < 1: the result lies just above the first U1 boundary above 1.
    [InlineData(0x3FFFFFFEU, 0x40000001U)]
    public void ReferenceAndBothSurfacesMatchHandDerivedReciprocalRoots(uint bits, uint expected)
    {
        Assert.Equal(expected, PositSqrtReference.Sqrt(bits, 32, reciprocal: true));
        Assert.Equal(expected, Posit32E2.RSqrt(new Posit32E2(bits, true)).PositBits);
        Assert.Equal(expected, Posit32.RSqrt(new Posit32(bits, true)).PositBits);
    }
}
