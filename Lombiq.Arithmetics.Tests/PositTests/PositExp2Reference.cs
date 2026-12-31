using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;

namespace Lombiq.Arithmetics.Tests;

/// <summary>Certifies section 5.5 powers of two and ten by enclosing the exact result between two rationals.</summary>
internal static class PositExp2Reference
{
    // Keep at least 128 fractional bits even after cancellation at posit32 minPos.
    internal const int Precision = 256;
    private static readonly (BigInteger Lower, BigInteger Upper)[] Roots = EncloseRoots(2);
    private static readonly (BigInteger Lower, BigInteger Upper)[] DecimalRoots = EncloseRoots(10);

    // All 32-bit inputs selected by the independent 96-unit screen in PositExp2Minus1Tests.
    internal static ReadOnlySpan<uint> Minus1HardCases =>
    [
        0x022868A6, 0x0E4FB23C, 0x146FC570, 0x1763AABD, 0x2463128D, 0x29D6D0B1, 0x2E4ACE35,
        0x318F9F34, 0x3864D15A, 0x38671EF3, 0x3AD1281D, 0x3E765E49, 0x443268AD, 0x4434DF05,
        0xA041B3E1, 0xA141B3E1, 0xA241B3E1, 0xACA7097A, 0xB9D1CB03, 0xBC34DF05, 0xC8C9A2B4,
        0xC8CE3DE6, 0xC91A5F72, 0xCDA2503A, 0xCE8B3029, 0xDCABA5F9, 0xDCF6016F, 0xDD927EA3,
        0xE865A384, 0xE90700CB, 0xEA10692F, 0xEF2A8FA9, 0xFB81FEC2, 0xFEE12200, 0xFF3ACE0B,
    ];

    public static IEnumerable<uint> Inputs(int size, bool minusOne = false)
    {
        foreach (var bits in PositUnaryReference.Inputs(size)) yield return bits;
        if (size != 32) yield break;

        uint[] centers = minusOne ? Minus1HardCases.ToArray() :
        [
            // Exp2's first transitions away from one and 13 refinement inputs (ticket 18).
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

    public static uint Exp2Minus1(uint bits, int size)
    {
        var input = PositEncodingReference.Decode(bits, size);
        if (input.IsNaR) return 1U << (size - 1);
        var integral = PositUnaryReference.RoundToIntegers(input).Floor;
        if (integral > 4 * (size - 2)) return (1U << (size - 1)) - 1;
        if (integral < -size) return 3U << (size - 2);

        var places = Math.Max(0, -input.Exponent);
        var numerator = (input.Coefficient << (input.Exponent + places)) - (integral << places);
        var (lower, upper) = EncloseFraction(numerator, places);
        var denominator = BigInteger.One << (Precision - (int)integral);
        return RoundInterval(lower - denominator, upper - denominator, denominator, bits, size);
    }

    public static IEnumerable<uint> Exp10Inputs(int size)
    {
        foreach (var bits in PositUnaryReference.Inputs(size)) yield return bits;
        if (size != 32) yield break;

        // Adjacent inputs at the transitions away from one, at 10^x = 2^(+/-118) and at 2^(+/-120).
        uint[] centers =
        [
            0x006BCB7B, 0xFFA43485, 0x6470B073, 0x9B8F4F8D, 0x6483F486, 0x9B7C0B7A,
            // Both hard-case corrections and a power whose sticky bits would be lost after the regime shift.
            0x2406E752, 0xFA026F66, 0x5B646605,
        ];
        foreach (var center in centers)
        {
            yield return center - 1;
            yield return center;
            yield return center + 1;
        }
    }

    public static uint Exp10(uint bits, int size)
    {
        var input = PositEncodingReference.Decode(bits, size);
        if (input.IsNaR) return 1U << (size - 1);
        var integral = PositUnaryReference.RoundToIntegers(input).Floor;
        if (integral >= 64) return (1U << (size - 1)) - 1;
        if (integral < -64) return 1;

        var places = Math.Max(0, -input.Exponent);
        var numerator = input.Coefficient << (input.Exponent + places);
        var (lower, upper, denominator) = EnclosePowerOfTen(numerator, places);
        return RoundInterval(lower, upper, denominator, bits, size);
    }

    internal static (BigInteger Lower, BigInteger Upper, BigInteger Denominator) EnclosePowerOfTen(
        BigInteger numerator,
        int places)
    {
        var whole = (int)(numerator >> places);
        var (lower, upper) = EncloseFraction(numerator - ((BigInteger)whole << places), places, DecimalRoots);
        var power = BigInteger.Pow(10, Math.Abs(whole));
        var one = BigInteger.One << Precision;
        return whole < 0 ? (lower, upper, one * power) : (lower * power, upper * power, one);
    }

    internal static (BigInteger Lower, BigInteger Upper) EncloseFraction(BigInteger numerator, int places) =>
        EncloseFraction(numerator, places, Roots);

    private static (BigInteger Lower, BigInteger Upper) EncloseFraction(
        BigInteger numerator,
        int places,
        (BigInteger Lower, BigInteger Upper)[] roots)
    {
        var lower = BigInteger.One << Precision;
        var upper = lower;
        var mask = lower - 1;
        for (var bit = places; bit > 0; bit--)
        {
            if (!numerator.IsEven)
            {
                lower = (lower * roots[bit].Lower) >> Precision;
                upper = ((upper * roots[bit].Upper) + mask) >> Precision;
            }

            numerator >>= 1;
        }

        return (lower, upper);
    }

    private static (BigInteger Lower, BigInteger Upper)[] EncloseRoots(int radix)
    {
        var roots = new (BigInteger Lower, BigInteger Upper)[121];
        var lower = (BigInteger)radix << Precision;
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
                $"Ambiguous exponential enclosure for posit{size} input 0x{bits:X8}."));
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
