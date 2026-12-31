using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;

namespace Lombiq.Arithmetics.Tests;

internal static class PositDecimalReference
{
    public static string Format(uint bits, int size)
    {
        var value = PositEncodingReference.Decode(bits, size);
        if (value.IsNaR) return "NaR";
        if (value.Exponent >= 0) return (value.Coefficient << value.Exponent).ToString(CultureInfo.InvariantCulture);

        // Independently clear the power-of-two denominator by multiplying both sides by 5^places.
        var places = -value.Exponent;
        var scaled = BigInteger.Abs(value.Coefficient) * BigInteger.Pow(5, places);
        var digits = scaled.ToString(CultureInfo.InvariantCulture).PadLeft(places + 1, '0');
        return (value.Coefficient.Sign < 0 ? "-" : string.Empty) + digits.Insert(digits.Length - places, ".");
    }

    public static IEnumerable<string> Malformed =>
    [
        string.Empty, ".", "-", "+.", "e5", "1e", "1E+", "1e-+1", "1e1.0", "1.2.3", "1e1e1", "1e9999999999999x",
        " 1", "1 ", "1,000", "1_0", "1\0", "NaN", "nar", "-NaR", "+NaR", "Infinity", "\u0661", new string('9', 127) + "e",
    ];

    public static IEnumerable<(string Text, uint Bits)> Cases(int size)
    {
        var sign = 1U << (size - 1);
        yield return ("NaR", sign);
        yield return ("+0.", 0);
        yield return ("-0.00E+" + new string('9', 120), 0);
        yield return ("1e" + new string('9', 126), sign - 1);
        yield return ("-1e+" + new string('9', 124), sign + 1);
        yield return ("1e-" + new string('9', 125), 1);
        yield return ("-1e-" + new string('9', 124), sign | (sign - 1));
        yield return (new string('0', 127) + "1", sign >> 1);
        yield return ("." + new string('0', 121) + "1e122", sign >> 1);
        yield return ("1" + new string('0', 122) + "e-122", sign >> 1);
        foreach (var text in new[] { ".125", "0.1250", "+000125E-003", "1.25e-1", ".00125e+2", "125.e-3" })
        {
            yield return (text, PositRoundingReference.Round(1, 8, size));
        }

        var nines = BigInteger.Pow(10, 36) - 1;
        yield return ("9." + new string('9', 120) + "e36", sign - 1);
        yield return (nines.ToString(CultureInfo.InvariantCulture), PositRoundingReference.Round(nines, 1, size));
        yield return ("-1e-37", PositRoundingReference.Round(-1, BigInteger.Pow(10, 37), size));

        // One unit in the last input place above the posit32 tie at 1 + 2^-28.
        var unit = BigInteger.Pow(10, 126);
        yield return (
            "1.0000000037252902984619140625".PadRight(127, '0') + "1",
            PositRoundingReference.Round(unit + (unit >> 28) + 1, unit, size));

        // Construct decimal rationals from independently decoded U1 values. Perturb well below double
        // precision, including at truncated exponents where the threshold is not an arithmetic midpoint.
        foreach (var lower in LowerNeighbors(sign))
        {
            var boundary = PositEncodingReference.Decode(((ulong)lower << 1) | 1, size + 1);
            var places = Math.Max(0, -boundary.Exponent) + 24;
            var denominator = BigInteger.Pow(10, places);
            var numerator = (boundary.Coefficient * denominator) << boundary.Exponent;
            for (var offset = -1; offset <= 1; offset++)
            {
                var value = numerator + offset;
                var text = string.Create(CultureInfo.InvariantCulture, $"{value}e-{places}");
                yield return (text, PositRoundingReference.Round(value, denominator, size));
                yield return ("-" + text, PositRoundingReference.Round(-value, denominator, size));
            }
        }
    }

    [SuppressMessage("Security", "CA5394:Do not use insecure randomness", Justification = "Reproducible test vectors.")]
    private static IEnumerable<uint> LowerNeighbors(uint sign)
    {
        if (sign == 128)
        {
            for (uint i = 1; i < sign - 1; i++) yield return i;
            yield break;
        }

        for (uint i = 1; i < sign - 1; i <<= 1)
        {
            yield return i;
            yield return sign - i - 1;
            if (i > 1) yield return i + 1;
        }

        var random = new Random(20_220_603);
        for (var i = 0; i < 256; i++) yield return (uint)random.NextInt64(1, sign - 1);
    }
}
