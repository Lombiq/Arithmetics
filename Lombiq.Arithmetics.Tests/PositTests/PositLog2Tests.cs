using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Xunit;

namespace Lombiq.Arithmetics.Tests;

public class PositLog2Tests
{
    [Theory]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(32)]
    public void LogarithmsMatchCertifiedReference(int size)
    {
        foreach (var bits in PositLog2Reference.Inputs(size))
        {
            var expected = PositLog2Reference.Log2(bits, size);
            var actual = size switch
            {
                8 => Posit8E2.Log2(new Posit8E2((byte)bits, true)).PositBits,
                16 => Posit16E2.Log2(new Posit16E2((ushort)bits, true)).PositBits,
                _ => Posit32E2.Log2(new Posit32E2(bits, true)).PositBits,
            };
            Assert.True(expected == actual, $"posit{size} log2(0x{bits:X8}): expected 0x{expected:X8}, got 0x{actual:X8}.");
            if (size == 32) Assert.Equal(expected, Posit32.Log2(new Posit32(bits, true)).PositBits);
        }
    }

    [Theory]
    [InlineData(0x00, 0x80)]
    [InlineData(0x80, 0x80)]
    [InlineData(0xC0, 0x80)]
    [InlineData(0x40, 0x00)]
    [InlineData(0x01, 0x9E)] // -24
    [InlineData(0x03, 0xA0)] // -18 ties to -16
    [InlineData(0x7D, 0x60)] // 18 ties to 16
    [InlineData(0x7F, 0x62)] // 24
    public void ReferenceMatchesHandDerivedValues(int bits, int expected) =>
        Assert.Equal((uint)expected, PositLog2Reference.Log2((uint)bits, 8));

    [Fact]
    public void EverySignificandPreservesTheRoundingDecision()
    {
        // Enumerate the full 27-bit fraction grid (except exact powers). Use native 128-bit
        // products in the certificate, independent of the hardware's split-word squaring.
        const ulong one = 1UL << 63;
        var hard = new ConcurrentBag<uint>();
        Parallel.For(0, 1024, block =>
        {
            for (var i = Math.Max(1, block << 17); i < (block + 1) << 17; i++)
            {
                var m = one | ((ulong)i << 36);
                ulong fraction = 0;
                for (var bit = 0; bit < 63; bit++)
                {
                    var high = Math.BigMul(m, m, out var low);
                    var digit = high >> 63;
                    fraction = (fraction << 1) | digit;
                    m = digit == 0 ? (high << 1) | (low >> 63) : high;
                }

                // Of all integer translates, the one nearest zero has the finest U1 grid.
                // No multiple can fall within the three-unit error bound (ticket 24).
                var nearest = Math.Min(fraction, one - fraction);
                var e = 63 - BitOperations.Log2(nearest);
                var grid = 1UL << (35 - e + ((e - 1) / 4));
                if (((nearest + 3) & (grid - 1)) <= 6)
                {
                    throw new InvalidOperationException($"Unresolved log2 rounding for fraction 0x{i:X8}.");
                }

                // Keep close odd multiples as public API and hardware-entry regression cases.
                if (((nearest - grid + 256) & ((2 * grid) - 1)) <= 512)
                {
                    hard.Add((fraction < one / 2 ? 0x40000000U : 0x38000000U) + (uint)i);
                }
            }
        });

        Assert.Equal(PositLog2Reference.HardCases, hard.Order());
    }
}
