using System;
using Xunit;

namespace Lombiq.Arithmetics.Tests;

public class PositIeeeTests
{
    [Fact]
    public void Posit32IeeeConversionsMatchExactValues() =>
        Verify(
            32,
            (h, s, d) => (new Posit32(h).PositBits, new Posit32(s).PositBits, new Posit32(d).PositBits),
            bits => new Posit32(bits, fromBitMask: true),
            value => ((Half)value, (float)value, (double)value));

    internal static void Verify<T>(
        int size,
        Func<Half, float, double, (uint, uint, uint)> construct,
        Func<uint, T> fromBits,
        Func<T, (Half, float, double)> cast)
        where T : struct, IConvertible
    {
        foreach (var bits in PositIeeeReference.IeeeInputs(size))
        {
            var actual = construct(
                BitConverter.UInt16BitsToHalf((ushort)bits),
                BitConverter.UInt32BitsToSingle((uint)bits),
                BitConverter.UInt64BitsToDouble(bits));
            Assert.Equal(PositIeeeReference.FromIeee(bits, size), actual);
        }

        foreach (var bits in PositIeeeReference.PositInputs(size))
        {
            var value = fromBits(bits);
            var (half, single, wide) = cast(value);
            var expected = PositIeeeReference.ToIeee(bits, size);
            Assert.Equal(expected.Half, BitConverter.HalfToUInt16Bits(half));
            Assert.Equal(expected.Single, BitConverter.SingleToUInt32Bits(single));
            Assert.Equal(expected.Double, BitConverter.DoubleToUInt64Bits(wide));
            Assert.Equal(expected.Single, BitConverter.SingleToUInt32Bits(value.ToSingle(null)));
            Assert.Equal(expected.Double, BitConverter.DoubleToUInt64Bits(value.ToDouble(null)));
        }
    }

    [Fact]
    public void ReferenceMatchesHandDerivedBoundaries()
    {
        // U1 between posit8 2^20 and 2^24 is 2^22, not their arithmetic midpoint. The lower encoding is even.
        Assert.Equal(0x7EU, PositIeeeReference.FromIeee(0x4A800000, 8).Single);
        Assert.Equal(0x7FU, PositIeeeReference.FromIeee(0x4A800001, 8).Single);
        Assert.Equal(0x7EU, PositIeeeReference.FromIeee(0x4150000000000000, 8).Double);
        Assert.Equal(0x7FU, PositIeeeReference.FromIeee(0x4150000000000001, 8).Double);

        // -2^-120 underflows to negative binary16 zero but is exact in binary32 and binary64.
        Assert.Equal(((ushort)0x8000, 0x83800000U, 0xB870000000000000UL), PositIeeeReference.ToIeee(uint.MaxValue, 32));
        Assert.Equal((ushort)0x0001, PositIeeeReference.ToIeee(1, 8).Half);
        Assert.Equal((ushort)0x7C00, PositIeeeReference.ToIeee(PositUnaryReference.EncodeExact(new(65_520, 0), 32), 32).Half);
    }
}
