using System.Collections.Generic;
using System.Numerics;

namespace Lombiq.Arithmetics.Tests;

/// <summary>Section 3.4: signed fixed-point integers, with the most negative integer reserved for NaR.</summary>
internal static class PositQuireReference
{
    public static BigInteger NaR(int size) => -(BigInteger.One << ((16 * size) - 1));

    public static BigInteger ToQuire(uint bits, int size)
    {
        var value = PositEncodingReference.Decode(bits, size);
        return value.IsNaR ? NaR(size) : Scale(value, size);
    }

    public static uint ToPosit(BigInteger raw, int size) =>
        raw == NaR(size)
            ? 1U << (size - 1)
            : PositRoundingReference.Round(raw, BigInteger.One << ((8 * size) - 16), size);

    public static ulong[] Segments(BigInteger raw, int size)
    {
        var segments = new ulong[size / 4];
        for (var i = 0; i < segments.Length; i++)
        {
            segments[i] = (ulong)(raw & ulong.MaxValue);
            raw >>= 64;
        }

        return segments;
    }

    public static BigInteger[] ArithmeticResults(BigInteger a, BigInteger b, uint bits, int size)
    {
        var nar = NaR(size);
        var p = ToQuire(bits, size);
        return
        [
            a == nar ? nar : -a,
            a == nar ? nar : BigInteger.Abs(a),
            Combine(b, a + b),
            Combine(b, a - b),
            Combine(p, a + p),
            Combine(p, a - p),
        ];

        BigInteger Combine(BigInteger right, BigInteger exact) =>
            a == nar || right == nar || BigInteger.Abs(exact) >= -nar ? nar : exact;
    }

    public static IEnumerable<(BigInteger A, BigInteger B, uint Bits)> ArithmeticInputs(int size)
    {
        var nar = NaR(size);
        var sign = 1U << (size - 1);
        BigInteger[] edges = [nar, nar + 1, nar + 2, -1, 0, 1, -nar - 2, -nar - 1];
        foreach (var a in edges)
        {
            foreach (var b in edges)
            {
                foreach (var bits in PositMultiplicationReference.SpecialOperands(size)) yield return (a, b, bits);
            }
        }

        for (var bit = 64; bit < 16 * size; bit += 64)
        {
            var boundary = BigInteger.One << bit;
            yield return (boundary - 1, 1, 1);
            yield return (boundary, 1, 1);
            yield return (-boundary, -1, sign + 1);
            yield return (boundary - 1, -boundary, sign - 1);
        }

        // Table 1: one term below the first possible overflow count, and its predecessor.
        var max = ToQuire(sign - 1, size);
        var limit = BigInteger.One << ((4 * size) + 23);
        for (var count = limit - 2; count < limit; count++)
        {
            yield return (count * max, max, sign - 1);
            yield return (-count * max, max, sign + 1);
        }

        // Cancellation to zero or a single quire unit, including every posit8/16 encoding.
        foreach (var bits in PositUnaryReference.Inputs(size))
        {
            var p = ToQuire(bits, size);
            yield return (p, p + 1, bits);
        }

        // Spread seeded n-bit patterns over all 16 fields of the signed integer.
        var repeat = ((BigInteger.One << (16 * size)) - 1) / ((BigInteger.One << size) - 1);
        foreach (var (left, right) in PositMultiplicationReference.SeededPairs(size, countPerKind: 512))
        {
            yield return (nar + (left * repeat), nar + (right * repeat), right);
        }
    }

    public static IEnumerable<BigInteger> QuireInputs(int size)
    {
        yield return 0;
        yield return NaR(size);
        yield return NaR(size) + 1;
        yield return -NaR(size) - 1;

        // Every leading position, from a one-unit cancellation residual up through the carry field.
        for (var bit = 0; bit < (16 * size) - 1; bit++)
        {
            yield return BigInteger.One << bit;
            yield return -(BigInteger.One << bit);
        }

        // Exercise dense tails at varying scales, including carries through whole limbs in negative values.
        foreach (var (high, low) in PositMultiplicationReference.SeededPairs(size, countPerKind: 512))
        {
            var tail = ((BigInteger)high << size) | low;
            var shift = (int)(low % ((14 * size) - 1));
            yield return tail << shift;
            yield return -(tail << shift);
        }

        // Every interior U1 boundary for n <= 16 and both parities across all 32-bit regimes. A single low
        // bit must distinguish a tie from its neighbor even when several entire intervening limbs are zero.
        var maxPos = (1U << (size - 1)) - 1;
        var targets = size == 32
            ? PositMultiplicationReference.PatternOperands(size)
            : PositUnaryReference.Inputs(size);
        foreach (var lower in targets)
        {
            if (lower == 0 || lower >= maxPos) continue;
            var tie = Scale(PositEncodingReference.Decode(((ulong)lower << 1) | 1, size + 1), size);
            for (var delta = -1; delta <= 1; delta++)
            {
                yield return tie + delta;
                yield return -(tie + delta);
            }
        }
    }

    private static BigInteger Scale(PositEncodingReference value, int size) =>
        value.Coefficient << (value.Exponent + (8 * size) - 16);
}
