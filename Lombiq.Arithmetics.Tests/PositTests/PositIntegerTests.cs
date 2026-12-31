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
            new Posit32((long)bits).PositBits, new Posit32(bits).PositBits,
        ], bits => new Posit32(bits, fromBitMask: true));

    internal static void Verify(int size, Func<ulong, uint[]> construct, Func<uint, IConvertible> fromBits)
    {
        foreach (var bits in PositIntegerReference.IntegerInputs(size))
        {
            Assert.Equal(PositIntegerReference.FromIntegers(bits, size), construct(bits));
        }

        foreach (var bits in PositIntegerReference.PositInputs(size))
        {
            var value = fromBits(bits);
            ulong[] actual =
            [
                (byte)value.ToSByte(null), value.ToByte(null), (ushort)value.ToInt16(null), value.ToUInt16(null),
                (uint)value.ToInt32(null), value.ToUInt32(null), (ulong)value.ToInt64(null), value.ToUInt64(null),
            ];
            Assert.Equal(PositIntegerReference.ToIntegers(bits, size), actual);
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
