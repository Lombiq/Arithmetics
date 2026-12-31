using System;
using Xunit;

namespace Lombiq.Arithmetics.Tests;

public class PositIntegerTests
{
    [Fact]
    public void Posit32IntegerConversionsMatchExactValues() =>
        Verify(32, bits =>
        [
            new Posit32((sbyte)bits).PositBits, new Posit32((byte)bits).PositBits,
            new Posit32((short)bits).PositBits, new Posit32((ushort)bits).PositBits,
            new Posit32((int)bits).PositBits, new Posit32((uint)bits).PositBits,
            new Posit32((long)bits).PositBits, new Posit32((ulong)bits).PositBits,
            new Posit32((Int128)bits).PositBits, new Posit32(bits).PositBits,
            new Posit32((nint)bits).PositBits, new Posit32((nuint)bits).PositBits,
        ], bits => new Posit32(bits, fromBitMask: true),
        value => ((Int128)value, (UInt128)value, (nint)value, (nuint)value));

    internal static void Verify<T>(
        int size,
        Func<UInt128, uint[]> construct,
        Func<uint, T> fromBits,
        Func<T, (Int128, UInt128, nint, nuint)> cast)
        where T : struct, IConvertible
    {
        var native = IntPtr.Size == 4 ? 4 : 6;
        foreach (var bits in PositIntegerReference.IntegerInputs(size))
        {
            var expected = PositIntegerReference.FromIntegers(bits, size);
            Assert.Equal<uint>([.. expected, expected[native], expected[native + 1]], construct(bits));
        }

        foreach (var bits in PositIntegerReference.PositInputs(size))
        {
            var value = fromBits(bits);
            var (wideSigned, wideUnsigned, nativeSigned, nativeUnsigned) = cast(value);
            UInt128[] actual =
            [
                (byte)value.ToSByte(null), value.ToByte(null), (ushort)value.ToInt16(null), value.ToUInt16(null),
                (uint)value.ToInt32(null), value.ToUInt32(null), (ulong)value.ToInt64(null), value.ToUInt64(null),
                (UInt128)wideSigned, wideUnsigned,
            ];
            var expected = PositIntegerReference.ToIntegers(bits, size);
            Assert.Equal(expected, actual);
            Assert.Equal(expected[native], (UInt128)(nuint)nativeSigned);
            Assert.Equal(expected[native + 1], (UInt128)nativeUnsigned);
        }
    }

    [Theory]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    [InlineData(17)]
    [InlineData(-1025)]
    [InlineData(8_388_609)]
    public void MixedOperatorsRoundTheIntegerFirst(int operand)
    {
        var a = new Posit8E2(3);
        var b = new Posit16E2(3);
        var c = new Posit32E2(3);
        var d = new Posit32(3);
        Check(8, (a + operand).PositBits, (a - operand).PositBits, (a * operand).PositBits, (a / operand).PositBits);
        Check(16, (b + operand).PositBits, (b - operand).PositBits, (b * operand).PositBits, (b / operand).PositBits);
        Check(32, (c + operand).PositBits, (c - operand).PositBits, (c * operand).PositBits, (c / operand).PositBits);
        Check(32, (d + operand).PositBits, (d - operand).PositBits, (d * operand).PositBits, (d / operand).PositBits);

        void Check(int size, uint sum, uint difference, uint product, uint quotient)
        {
            var left = PositRoundingReference.Round(3, 1, size);
            var right = PositIntegerReference.FromIntegers((uint)operand, size)[4];
            Assert.Equal(PositAdditionReference.Add(left, right, size), sum);
            Assert.Equal(PositAdditionReference.Subtract(left, right, size), difference);
            Assert.Equal(PositMultiplicationReference.Multiply(left, right, size), product);
            Assert.Equal(PositDivisionReference.Divide(left, right, size), quotient);
        }
    }
}
