using System.Collections.Generic;

namespace Lombiq.Arithmetics.Tests;

internal static class PositSqrtReference
{
    // Search the output encodings directly: on the nonnegative branch, sqrt(x) compares with a section 4.1
    // boundary exactly as x compares with its square. No root extraction or production arithmetic is involved.
    public static uint Sqrt(uint bits, int size)
    {
        var input = PositEncodingReference.Decode(bits, size);
        var nar = 1U << (size - 1);
        if (input.IsNaR || input.Coefficient.Sign < 0) return nar;
        if (input.Coefficient.IsZero) return 0;

        var lower = 1U;
        var upper = nar - 1;
        while (lower < upper)
        {
            var middle = lower + ((upper - lower) / 2);
            var boundary = PositEncodingReference.Decode(((ulong)middle << 1) | 1, size + 1);
            var comparison = input.CompareTo(Square(boundary));
            if (comparison < 0 || (comparison == 0 && (middle & 1) == 0)) upper = middle;
            else lower = middle + 1;
        }

        return lower;
    }

    public static IEnumerable<uint> Inputs(int size)
    {
        foreach (var bits in PositUnaryReference.Inputs(size)) yield return bits;
        if (size != 32) yield break;

        // Target exact squares and U1 boundaries throughout the range, including the two inputs bracketing
        // a non-representable square. Even 33-bit codes are 32-bit posits, odd codes are their U1 boundaries.
        for (var scale = -60; scale <= 60; scale++)
        {
            var root = PositUnaryReference.EncodeExact(new(3, scale - 1), size);
            for (var offset = -1; offset <= 1; offset++)
            {
                var target = PositEncodingReference.Decode((ulong)((2L * root) + offset), size + 1);
                var center = PositRoundingReference.Round(Square(target), size);
                yield return center - 1;
                yield return center;
                yield return center + 1;
            }
        }
    }

    private static PositEncodingReference Square(PositEncodingReference value) =>
        new(value.Coefficient * value.Coefficient, 2 * value.Exponent);
}
