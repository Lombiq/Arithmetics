using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;

namespace Lombiq.Arithmetics.Tests;

/// <summary>Certifies section 5.5 exp2 by enclosing the exact result between two dyadics.</summary>
internal static class PositExp2Reference
{
    internal const int Precision = 128;
    private static readonly (BigInteger Lower, BigInteger Upper)[] Roots = EncloseRoots();

    public static IEnumerable<uint> Inputs(int size)
    {
        foreach (var bits in PositUnaryReference.Inputs(size)) yield return bits;
        if (size != 32) yield break;

        // The first transitions away from one, and all 13 inputs from the wide-format certificate's
        // refinement set (including repeated fractions at different scales).
        uint[] centers =
        [
            0x008E2A8E, 0xFF88EAB9,
            0xFE297033, 0xE46A9BF5, 0x0A099742, 0x38671EF3, 0xC8CE3DE6, 0x0BFE63D5, 0xF72745B9,
            0x196251E4, 0xCD52C967, 0x3E765E49, 0xDBB2F248, 0xECC51277, 0x25F5DF42,
        ];
        foreach (var center in centers)
        {
            yield return center - 1;
            yield return center;
            yield return center + 1;
        }
    }

    public static uint Exp2(uint bits, int size = 8)
    {
        var input = PositEncodingReference.Decode(bits, size);
        if (input.IsNaR) return 1U << (size - 1);
        var limit = 4 * (size - 2);
        var integral = PositUnaryReference.RoundToIntegers(input).Floor;
        if (integral >= limit) return (1U << (size - 1)) - 1;
        if (integral < -limit) return 1;
        if (input.Exponent >= 0) return PositRoundingReference.Round(new(1, (int)integral), size);

        if (size == 8) return FractionalPower8(input, bits);

        var places = -input.Exponent;
        var (lower, upper) = EncloseFraction(input.Coefficient - (integral << places), places);
        var denominator = BigInteger.One << (Precision - (int)integral);
        return RoundInterval(lower, upper, denominator, bits, size);
    }

    internal static (BigInteger Lower, BigInteger Upper) EncloseFraction(BigInteger numerator, int places)
    {
        var lower = BigInteger.One << Precision;
        var upper = lower;
        var mask = lower - 1;
        for (var bit = places; bit > 0; bit--)
        {
            if (!numerator.IsEven)
            {
                lower = (lower * Roots[bit].Lower) >> Precision;
                upper = ((upper * Roots[bit].Upper) + mask) >> Precision;
            }

            numerator >>= 1;
        }

        return (lower, upper);
    }

    private static (BigInteger Lower, BigInteger Upper)[] EncloseRoots()
    {
        var roots = new (BigInteger Lower, BigInteger Upper)[121];
        var lower = BigInteger.One << (Precision + 1);
        var upper = lower;
        for (var bit = 1; bit < roots.Length; bit++)
        {
            lower = FloorSqrt(lower << Precision);
            upper = FloorSqrt(upper << Precision) + 1;
            roots[bit] = (lower, upper);
        }

        return roots;
    }

    private static uint FractionalPower8(PositEncodingReference input, uint bits)
    {
        // For x = m / 2^k, start at 2^m (|m| <= 15) and take k square roots, rounding outwards each time.
        const int fractionBits = 24;
        var lower = BigInteger.One << (fractionBits + (int)input.Coefficient);
        var upper = lower;
        for (var i = 0; i < -input.Exponent; i++)
        {
            lower = FloorSqrt(lower << fractionBits);
            upper = FloorSqrt(upper << fractionBits) + 1;
        }

        return RoundInterval(lower, upper, BigInteger.One << fractionBits, bits, 8);
    }

    private static uint RoundInterval(BigInteger lower, BigInteger upper, BigInteger denominator, uint bits, int size)
    {
        var result = PositRoundingReference.Round(lower, denominator, size);
        if (result != PositRoundingReference.Round(upper, denominator, size))
        {
            throw new InvalidOperationException(string.Create(
                CultureInfo.InvariantCulture,
                $"Ambiguous exp2 enclosure for posit{size} input 0x{bits:X8}."));
        }

        return result;
    }

    private static BigInteger FloorSqrt(BigInteger value)
    {
        // Integer Newton iteration from above; the first non-decreasing step identifies the floor.
        var root = BigInteger.One << (int)((value.GetBitLength() + 1) / 2);
        var next = (root + (value / root)) >> 1;
        while (next < root)
        {
            root = next;
            next = (root + (value / root)) >> 1;
        }

        return root;
    }
}
