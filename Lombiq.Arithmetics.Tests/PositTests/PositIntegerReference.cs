using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace Lombiq.Arithmetics.Tests;

// Raw encodings in order: signed then unsigned at each width, from 8 through 64 bits.
internal static class PositIntegerReference
{
    public static uint[] FromIntegers(ulong bits, int size)
    {
        var results = new uint[8];
        for (var index = 0; index < results.Length; index += 2)
        {
            var modulus = BigInteger.One << (8 << (index / 2));
            var unsigned = bits % modulus;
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

    public static ulong[] ToIntegers(uint bits, int size)
    {
        var value = PositEncodingReference.Decode(bits, size);
        BigInteger? nearest = value.IsNaR ? null : PositUnaryReference.RoundToIntegers(value).Nearest;
        var results = new ulong[8];
        for (var index = 0; index < results.Length; index += 2)
        {
            var modulus = BigInteger.One << (8 << (index / 2));
            var high = modulus / 2;
            results[index] = nearest >= -high && nearest < high ? (ulong)((nearest.Value + modulus) % modulus) : (ulong)high;
            results[index + 1] = nearest >= 0 && nearest < modulus ? (ulong)nearest.Value : (ulong)high;
        }

        return results;
    }

    [SuppressMessage("Security", "CA5394:Do not use insecure randomness", Justification = "Reproducible numerical vectors.")]
    public static IEnumerable<ulong> IntegerInputs(int size)
    {
        for (ulong bits = 0; bits <= byte.MaxValue; bits++) yield return bits;

        foreach (var center in Boundaries(size))
        {
            for (var offset = -1; offset <= 1; offset++)
            {
                var bits = unchecked(center + (ulong)offset);
                yield return bits;
                yield return unchecked(0UL - bits);
            }
        }

        var random = new Random(20_220_604);
        for (var i = 0; i < 2048; i++) yield return (ulong)random.NextInt64() | ((ulong)(i & 1) << 63);
    }

    // Probe powers (including all MSB-only patterns) and the next even and odd encoding boundaries.
    private static IEnumerable<ulong> Boundaries(int size)
    {
        for (var scale = 0; scale < 64; scale++)
        {
            yield return 1UL << scale;
            var power = PositAdditionReference.PowerOfTwo(scale, size);
            for (var lower = power; lower <= power + 1 && lower < (1U << (size - 1)) - 1; lower++)
            {
                var boundary = PositEncodingReference.Decode(((ulong)lower << 1) | 1, size + 1);
                if (boundary.Exponent < 0) continue;
                var exact = boundary.Coefficient << boundary.Exponent;
                if (exact <= ulong.MaxValue) yield return (ulong)exact;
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
