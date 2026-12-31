using System;
using System.Collections.Generic;
using System.Numerics;

namespace Lombiq.Arithmetics.Tests;

internal static class PositLog2Reference
{
    private const int Error = 80;
    private static readonly BigInteger HalfLn2 = HalfLog(2, 1);

    // Inputs within 256 Q63 units of a U1 in the closest-to-zero binade (see PositLog2Tests).
    internal static IReadOnlyList<uint> HardCases { get; } =
    [
        0x3CB3C3F1, 0x3DC26CC5, 0x3DCF66FA, 0x3DE1F402, 0x3E28D1DB, 0x3EFC7175,
        0x3F001258, 0x3F04ED72, 0x3F8B84C8, 0x3FE7FCB9, 0x3FF0E60F, 0x3FF1DF3C,
        0x3FF55455, 0x400035F0, 0x40076ED8, 0x40537FF3, 0x40D13910, 0x41F2C554,
    ];

    public static IEnumerable<uint> Inputs(int size)
    {
        foreach (var bits in PositUnaryReference.Inputs(size)) yield return bits;
        if (size != 32) yield break;

        foreach (var center in HardCases)
        {
            yield return center - 1;
            yield return center;
            yield return center + 1;
        }
    }

    public static uint Log2(uint bits, int size)
    {
        var input = PositEncodingReference.Decode(bits, size);
        if (input.IsNaR || input.Coefficient.Sign <= 0) return 1U << (size - 1);
        var places = (int)input.Coefficient.GetBitLength() - 1;
        var scale = input.Exponent + places;
        if (places == 0) return PositRoundingReference.Round(new(scale, 0), size);

        // Divide outward enclosures of ln(m)/2 and ln(2)/2, then restore the exact integer scale.
        var numerator = HalfLog(input.Coefficient, BigInteger.One << places);
        var denominator = HalfLn2 + Error;
        var lower = PositRoundingReference.Round((scale * denominator) + numerator, denominator, size);
        var upper = PositRoundingReference.Round((scale * HalfLn2) + numerator + Error, HalfLn2, size);
        if (lower != upper) throw new InvalidOperationException("Ambiguous binary logarithm enclosure.");
        return lower;
    }

    // Evaluate the atanh series at (m - 1)/(m + 1), at most one third. In Q112 the tail costs
    // less than one unit, each power less than 9/8 units and each odd division less than one.
    private static BigInteger HalfLog(BigInteger value, BigInteger unit)
    {
        var numerator = value - unit;
        var denominator = value + unit;
        var power = (numerator << 112) / denominator;
        numerator *= numerator;
        denominator *= denominator;
        var sum = BigInteger.Zero;
        for (var odd = 1; odd <= 71; odd += 2)
        {
            sum += power / odd;
            power = power * numerator / denominator;
        }

        return sum;
    }
}
