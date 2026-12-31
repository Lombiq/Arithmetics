using System;
using System.Numerics;
using Xunit;

namespace Lombiq.Arithmetics.Tests;

public class PositQuireArithmeticTests
{
    [Theory]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(32)]
    public void OperationsMatchScaledIntegersWithoutAliasing(int size)
    {
        foreach (var (left, right, bits) in PositQuireReference.ArithmeticInputs(size))
        {
            var leftLimbs = PositQuireReference.Segments(left, size);
            var rightLimbs = PositQuireReference.Segments(right, size);
            var a = new Quire(leftLimbs);
            var b = new Quire(rightLimbs);
            var expected = PositQuireReference.ArithmeticResults(left, right, bits, size);
            Check(-a, expected[0]);
            Check(Quire.Abs(a), expected[1]);
            Check(a + b, expected[2]);
            Check(a - b, expected[3]);
            if (size == 8)
            {
                var p = new Posit8E2((byte)bits, fromBitMask: true);
                Check(a + p, expected[4]);
                Check(a - p, expected[5]);
            }
            else if (size == 16)
            {
                var p = new Posit16E2((ushort)bits, fromBitMask: true);
                Check(a + p, expected[4]);
                Check(a - p, expected[5]);
            }
            else
            {
                var p = new Posit32E2(bits, fromBitMask: true);
                Check(a + p, expected[4]);
                Check(a - p, expected[5]);
                var compatible = new Posit32(bits, fromBitMask: true);
                Check(a + compatible, expected[4]);
                Check(a - compatible, expected[5]);
            }

            Assert.True(leftLimbs.AsSpan().SequenceEqual(a.Segments));
            Assert.True(rightLimbs.AsSpan().SequenceEqual(b.Segments));

            void Check(Quire result, BigInteger raw)
            {
                Assert.Equal(16 * size, result.Size);
                Assert.NotSame(a.Segments, result.Segments);
                Assert.NotSame(b.Segments, result.Segments);
                Assert.True(PositQuireReference.Segments(raw, size).AsSpan().SequenceEqual(result.Segments));
            }
        }
    }

    [Fact]
    public void ArithmeticRejectsMismatchedOrIncompleteStorage()
    {
        var q = new Quire(128);
        Assert.Throws<ArgumentException>(() => q + new Quire(256));
        Assert.Throws<ArgumentException>(() => q - new Quire(127));
        Assert.Throws<ArgumentException>(() => q + new Quire([0, 0, 0], 128));
        Assert.Throws<ArgumentException>(() => -new Quire(127));
        Assert.Throws<ArgumentException>(() => Quire.Abs(new Quire(0)));
        Assert.Throws<ArgumentException>(() => new Quire(256) + default(Posit8E2));
        Assert.Throws<ArgumentException>(() => q - default(Posit16E2));
        Assert.Throws<ArgumentException>(() => q + default(Posit32E2));
        Assert.Throws<ArgumentException>(() => q - default(Posit32));
    }

    [Fact]
    public void OverflowStaysExceptionalAndComplementDoesNotMutate()
    {
        var maximum = new Quire([ulong.MaxValue, long.MaxValue]);
        var unit = new Quire([1, 0]);
        var nar = new ulong[] { 0, 1UL << 63 };
        Assert.Equal(nar, (maximum + unit + unit).Segments);
        Assert.Equal(nar, (-maximum - unit + maximum).Segments);
        Assert.Equal(nar, (~maximum).Segments);
        Assert.Equal(ulong.MaxValue, maximum.Segments[0]);
    }
}
