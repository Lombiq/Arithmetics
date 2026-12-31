using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace Lombiq.Arithmetics.Tests;

// Raw encodings in order: signed then unsigned at each width, from 8 through 128 bits.
internal static class PositIntegerReference
{
    public static uint[] FromIntegers(UInt128 bits, int size)
    {
        var results = new uint[10];
        for (var index = 0; index < results.Length; index += 2)
        {
            var modulus = BigInteger.One << (8 << (index / 2));
            var unsigned = (BigInteger)bits % modulus;
            var signed = unsigned >= modulus / 2 ? unsigned - modulus : unsigned;
            if (unsigned == modulus / 2)
            {
                results[index] = results[index + 1] = 1U << (size - 1);
            }
            else
            {
                results[index] = PositRoundingReference.Round(signed, 1, size);
                results[index + 1] = PositRoundingReference.Round(unsigned, 1, size);
            }
        }

        return results;
    }

    public static UInt128[] ToIntegers(uint bits, int size)
    {
        var value = PositEncodingReference.Decode(bits, size);
        BigInteger? nearest = value.IsNaR ? null : PositUnaryReference.RoundToIntegers(value).Nearest;
        var results = new UInt128[10];
        for (var index = 0; index < results.Length; index += 2)
        {
            var modulus = BigInteger.One << (8 << (index / 2));
            var high = modulus / 2;
            results[index] = nearest >= -high && nearest < high ? (UInt128)((nearest.Value + modulus) % modulus) : (UInt128)high;
            results[index + 1] = nearest >= 0 && nearest < modulus ? (UInt128)nearest.Value : (UInt128)high;
        }

        return results;
    }

    [SuppressMessage("Security", "CA5394:Do not use insecure randomness", Justification = "Reproducible numerical vectors.")]
    public static IEnumerable<UInt128> IntegerInputs(int size)
    {
        for (ulong bits = 0; bits <= byte.MaxValue; bits++) yield return bits;

        foreach (var center in Boundaries(size))
        {
            for (var offset = -1; offset <= 1; offset++)
            {
                var bits = center + (UInt128)offset;
                yield return bits;
                yield return UInt128.Zero - bits;
            }
        }

        var random = new Random(20_220_604);
        for (var i = 0; i < 2048; i++) yield return (ulong)random.NextInt64() | ((ulong)(i & 1) << 63);

        // Vary the high limb's scale: uniform 128-bit inputs would almost always exceed posit32 maxPos.
        for (var i = 0; i < 2048; i++)
        {
            var high = (ulong)random.NextInt64() >> (i % 63);
            var low = (ulong)random.NextInt64() | ((ulong)(i & 1) << 63);
            var bits = ((UInt128)high << 64) | low;
            yield return bits;
            yield return UInt128.Zero - bits;
        }
    }

    // Probe powers (including all MSB-only patterns) and the next even and odd encoding boundaries.
    private static IEnumerable<UInt128> Boundaries(int size)
    {
        for (var scale = 0; scale < 128; scale++)
        {
            yield return UInt128.One << scale;
            var power = PositAdditionReference.PowerOfTwo(scale, size);
            for (var lower = power; lower <= power + 1 && lower < (1U << (size - 1)) - 1; lower++)
            {
                var boundary = PositEncodingReference.Decode(((ulong)lower << 1) | 1, size + 1);
                if (boundary.Exponent < 0) continue;
                var exact = boundary.Coefficient << boundary.Exponent;
                yield return (UInt128)exact;
            }
        }
    }

    public static IEnumerable<uint> PositInputs(int size)
    {
        foreach (var bits in PositUnaryReference.Inputs(size)) yield return bits;
        if (size != 32) yield break;

        // Halfway points at the 16-bit range limits; all larger integer limits already have integral neighbors.
        foreach (var twiceValue in new[] { 65_535, -65_537, 131_071 })
        {
            var center = PositUnaryReference.EncodeExact(new(twiceValue, -1), size);
            yield return center - 1;
            yield return center;
            yield return center + 1;
        }
    }
}
