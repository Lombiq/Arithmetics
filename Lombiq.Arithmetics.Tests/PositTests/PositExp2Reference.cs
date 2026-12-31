using System;
using System.Numerics;

namespace Lombiq.Arithmetics.Tests;

/// <summary>Certifies section 5.5 exp2 for posit8 by enclosing the exact result between two dyadics.</summary>
internal static class PositExp2Reference
{
    public static uint Exp2(uint bits)
    {
        var input = PositEncodingReference.Decode(bits, 8);
        if (input.IsNaR) return 0x80;

        if (input.Exponent >= 0)
        {
            var power = Math.Clamp((int)(input.Coefficient << input.Exponent), -24, 24);
            return PositRoundingReference.Round(PositEncodingReference.FromDyadic(1, power), 8);
        }

        // For x = m / 2^k, start at 2^m (|m| <= 15) and take k square roots, rounding outwards each time.
        const int fractionBits = 24;
        var lower = BigInteger.One << (fractionBits + (int)input.Coefficient);
        var upper = lower;
        for (var i = 0; i < -input.Exponent; i++)
        {
            lower = FloorSqrt(lower << fractionBits);
            upper = FloorSqrt(upper << fractionBits) + 1;
        }

        var denominator = BigInteger.One << fractionBits;
        var result = PositRoundingReference.Round(lower, denominator, 8);
        if (result != PositRoundingReference.Round(upper, denominator, 8))
        {
            throw new InvalidOperationException($"Ambiguous exp2 enclosure for posit8 input 0x{bits:X2}.");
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
