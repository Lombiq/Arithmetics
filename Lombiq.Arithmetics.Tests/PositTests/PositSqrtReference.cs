using System;
using System.Collections.Generic;
using System.Numerics;

namespace Lombiq.Arithmetics.Tests;

internal static class PositSqrtReference
{
    // Search the output encodings directly: on the nonnegative branch, sqrt(x) compares with a section 4.1
    // boundary v as x compares with v^2. For 1/sqrt(x), compare 1 with x*v^2 instead.
    public static uint Sqrt(uint bits, int size, bool reciprocal = false)
    {
        var input = PositEncodingReference.Decode(bits, size);
        var nar = 1U << (size - 1);
        if (input.IsNaR || input.Coefficient.Sign < 0) return nar;
        if (input.Coefficient.IsZero) return reciprocal ? nar : 0;

        var lower = 1U;
        var upper = nar - 1;
        while (lower < upper)
        {
            var middle = lower + ((upper - lower) / 2);
            var boundary = PositEncodingReference.Decode(((ulong)middle << 1) | 1, size + 1);
            var square = Square(boundary);
            var comparison = reciprocal
                ? new PositEncodingReference(1, 0).CompareTo(
                    new(input.Coefficient * square.Coefficient, input.Exponent + square.Exponent))
                : input.CompareTo(square);
            if (comparison < 0 || (comparison == 0 && (middle & 1) == 0)) upper = middle;
            else lower = middle + 1;
        }

        return lower;
    }

    public static IEnumerable<uint> Inputs(int size, bool reciprocal = false)
    {
        foreach (var bits in PositUnaryReference.Inputs(size)) yield return bits;
        if (size != 32) yield break;

        // Bracket each (reciprocal) square, including when it isn't representable at input precision.
        foreach (var target in RootTargets(reciprocal))
        {
            var square = Square(PositEncodingReference.Decode(target, size + 1));
            var center = reciprocal
                ? PositRoundingReference.Round(
                    BigInteger.One << Math.Max(0, -square.Exponent),
                    square.Coefficient << Math.Max(0, square.Exponent),
                    size)
                : PositRoundingReference.Round(square, size);
            yield return center - 1;
            yield return center;
            yield return center + 1;
        }
    }

    // Even 33-bit codes are 32-bit posits, odd codes are their U1 boundaries.
    private static IEnumerable<ulong> RootTargets(bool reciprocal)
    {
        for (var scale = -60; scale <= 60; scale++)
        {
            var root = PositUnaryReference.EncodeExact(new(3, scale - 1), 32);
            for (var offset = -1; offset <= 1; offset++)
            {
                yield return (ulong)((2L * root) + offset);
            }
        }

        if (!reciprocal) yield break;

        // Seeded U1 boundaries in [1, 2), where the output retains all 27 fraction bits.
        foreach (var bits in PositUnaryReference.SeededInputs(32)) yield return 0x80000001U | (bits & 0x0FFFFFFFU);
    }

    private static PositEncodingReference Square(PositEncodingReference value) =>
        new(value.Coefficient * value.Coefficient, 2 * value.Exponent);
}
