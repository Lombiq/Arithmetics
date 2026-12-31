using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;

namespace Lombiq.Arithmetics.Tests;

/// <summary>Encloses the natural exponential directly, without a change of base.</summary>
internal static class PositExpReference
{
    internal const int Precision = 384;
    private static readonly BigInteger One = BigInteger.One << Precision;

    // Reproduced by the full posit32 screen in PositExpTests.
    internal static ReadOnlySpan<uint> HardCases =>
    [
        0x00800000, 0x01DA7FFE, 0x05C834D3, 0x06765FB9, 0x077FFD00, 0x0B812CB7, 0x0DB5664F, 0x0DDEC6B1,
        0x1091DB03, 0x10960C34, 0x10CB9AC1, 0x12C9DACF, 0x139AE1E7, 0x19F093A2, 0x1A1F6CD9, 0x1E11269A,
        0x24252DD0, 0x2644A1BD, 0x264724FC, 0x29410D66, 0x2B2EEBCC, 0x2CE0D808, 0x3EDC42D9, 0x428D39E1,
        0x54DE7F96, 0xAF7D6D44, 0xB3B53262, 0xB7E0C866, 0xB97035FE, 0xBA73BBA1, 0xBC9E7CFF, 0xC647D0A4,
        0xCE826718, 0xD7FCD127, 0xDE08DD2C, 0xE4745670, 0xE85D8ED8, 0xEA6CB0ED, 0xEAC0A6C7, 0xEE6D1077,
        0xEFD50600, 0xF08C45F8, 0xF1C2C009, 0xF3FF92AA, 0xF685B4A1, 0xFE657FFF, 0xFF700000, 0xFF900000,
    ];

    public static IEnumerable<uint> Inputs(int size)
    {
        foreach (var bits in PositUnaryReference.Inputs(size)) yield return bits;
        if (size != 32) yield break;

        // Neighbors of +/- k ln(2), including the outer U1s and the exact range limits.
        uint[] centers = [0x3B17217F, 0x4317217F, 0x4851591F, 0x5B17217F, 0x658B90BF, 0x691CA970, 0x6932D7B3];
        foreach (var center in centers)
        {
            yield return center;
            yield return center + 1;
            yield return 0U - center;
            yield return 0U - center - 1;
        }

        for (var i = 0; i < HardCases.Length; i++)
        {
            var bits = HardCases[i];
            yield return bits - 1;
            yield return bits;
            yield return bits + 1;
        }
    }

    public static uint Exp(uint bits, int size)
    {
        var input = PositEncodingReference.Decode(bits, size);
        if (input.IsNaR) return 1U << (size - 1);
        if (input.CompareTo(new(128, 0)) >= 0) return (1U << (size - 1)) - 1;
        if (input.CompareTo(new(-128, 0)) <= 0) return 1;

        var (lower, upper) = Enclose(input);
        var result = PositRoundingReference.Round(lower, One, size);
        if (result != PositRoundingReference.Round(upper, One, size))
        {
            throw new InvalidOperationException(string.Create(
                CultureInfo.InvariantCulture,
                $"Ambiguous natural exponential enclosure for posit{size} input 0x{bits:X8}."));
        }

        return result;
    }

    internal static (BigInteger Lower, BigInteger Upper) Enclose(PositEncodingReference input)
    {
        // Positive Taylor series at |x|/256 <= 1/2. The geometric tail and all term floors together
        // cost less than 2^-150. Square outwards eight times and take a reciprocal for negative x.
        var coefficient = BigInteger.Abs(input.Coefficient);
        var term = One;
        var lower = One;
        for (var degree = 1; degree <= 32; degree++)
        {
            term = ((term * coefficient) >> (8 - input.Exponent)) / degree;
            lower += term;
        }

        var upper = lower + (One >> 150);
        for (var i = 0; i < 8; i++)
        {
            lower = (lower * lower) >> Precision;
            upper = ((upper * upper) + One - 1) >> Precision;
        }

        if (input.Coefficient.Sign >= 0) return (lower, upper);
        var square = One << Precision;
        return (square / upper, (square + lower - 1) / lower);
    }
}
