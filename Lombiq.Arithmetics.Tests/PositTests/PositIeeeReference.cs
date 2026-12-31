using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace Lombiq.Arithmetics.Tests;

// Exact dyadics only. Each IEEE input occupies the low bits of the test word.
internal static class PositIeeeReference
{
    public static (uint Half, uint Single, uint Double) FromIeee(ulong bits, int size) =>
        (PositRoundingReference.Round(Decode((ushort)bits, 10, 5), size),
         PositRoundingReference.Round(Decode((uint)bits, 23, 8), size),
         PositRoundingReference.Round(Decode(bits, 52, 11), size));

    private static PositEncodingReference Decode(ulong bits, int fractionSize, int exponentSize)
    {
        var unit = 1UL << fractionSize;
        var maxExponent = (1 << exponentSize) - 1;
        var exponent = (int)(bits / unit) & maxExponent;
        if (exponent == maxExponent) return PositEncodingReference.NaR;

        BigInteger coefficient = bits % unit;
        if (exponent != 0) coefficient += unit;
        if (bits >> (fractionSize + exponentSize) != 0) coefficient = -coefficient;
        return new(coefficient, Math.Max(exponent, 1) - (maxExponent / 2) - fractionSize);
    }

    public static (ushort Half, uint Single, ulong Double) ToIeee(uint bits, int size)
    {
        var value = PositEncodingReference.Decode(bits, size);
        return ((ushort)Encode(value, 10, 5), (uint)Encode(value, 23, 8), Encode(value, 52, 11));
    }

    private static ulong Encode(PositEncodingReference value, int fractionSize, int exponentSize)
    {
        var signBit = 1UL << (fractionSize + exponentSize);
        var unit = 1UL << fractionSize;
        var bias = (1 << (exponentSize - 1)) - 1;
        var infinity = signBit - unit;
        if (value.IsNaR) return signBit + infinity + (unit / 2);
        if (value.Coefficient.IsZero) return 0;

        // Count nearest-even integer multiples of the exact spacing, fixed below the first normal.
        var magnitude = BigInteger.Abs(value.Coefficient);
        var binade = (int)magnitude.GetBitLength() - 1 + value.Exponent;
        var spacing = Math.Max(binade, 1 - bias) - fractionSize;
        var units = PositUnaryReference.RoundToIntegers(new(magnitude, value.Exponent - spacing)).Nearest;
        var sign = value.Coefficient.Sign < 0 ? signBit : 0;
        if (units < unit) return sign + (ulong)units;
        if (units == 2 * unit)
        {
            units /= 2;
            spacing++;
        }

        var exponent = spacing + fractionSize + bias;
        return sign + (exponent > 2 * bias ? infinity : ((ulong)exponent * unit) + ((ulong)units - unit));
    }

    [SuppressMessage("Security", "CA5394:Do not use insecure randomness", Justification = "Reproducible numerical vectors.")]
    public static IEnumerable<ulong> IeeeInputs(int size)
    {
        for (ulong bits = 0; bits <= ushort.MaxValue; bits++) yield return bits;

        foreach (var (fraction, exponent) in new[] { (23, 8), (52, 11) })
        {
            var sign = 1UL << (fraction + exponent);
            foreach (var center in Boundaries(size, fraction, exponent))
            {
                for (var offset = -1; offset <= 1; offset++)
                {
                    var bits = unchecked(center + (ulong)offset) & (sign - 1);
                    yield return bits;
                    yield return bits | sign;
                }
            }
        }

        var random = new Random(20_220_605);
        for (var i = 0; i < 4096; i++) yield return (ulong)random.NextInt64() | ((ulong)(i & 1) << 63);
    }

    private static IEnumerable<ulong> Boundaries(int size, int fraction, int exponent)
    {
        // Signed zero, every normal exponent, infinity and the signaling/quiet NaN transition.
        for (ulong field = 0; field < 1UL << exponent; field++) yield return field << fraction;
        yield return (1UL << (fraction + exponent)) - (1UL << (fraction - 1));

        // U1 thresholds on either side of regime transitions, including both parities and truncated exponents.
        for (var regime = 2 - size; regime <= size - 2; regime++)
        {
            var power = PositAdditionReference.PowerOfTwo(4 * regime, size);
            for (var lower = (long)power - 2; lower <= power + 1 && lower < (1L << (size - 1)) - 1; lower++)
            {
                if (lower < 1) continue;
                var boundary = PositEncodingReference.Decode((2 * (ulong)lower) + 1, size + 1);
                yield return Encode(boundary, fraction, exponent);
            }
        }
    }

    public static IEnumerable<uint> PositInputs(int size)
    {
        foreach (var bits in PositUnaryReference.Inputs(size)) yield return bits;
        if (size != 32) yield break;

        // Half: zero/subnormal, subnormal/normal, around 1, and overflow. Single: around 1 and carry to 2.
        foreach (var (coefficient, exponent) in new[]
        {
            (1, -25), (3, -25), (2047, -25), (2049, -11), (2051, -11), (65520, 0),
            (16_777_217, -24), (16_777_219, -24), (33_554_431, -24),
        })
        {
            var center = PositUnaryReference.EncodeExact(new(coefficient, exponent), size);
            for (var bits = center - 1; bits <= center + 1; bits++)
            {
                yield return bits;
                yield return unchecked(0U - bits);
            }
        }
    }
}
