using System;
using System.Globalization;

namespace Lombiq.Arithmetics;

/// <summary>Bounded decimal interchange for standard posits. Only the string adapters require a .NET runtime.</summary>
public static class PositDecimal
{
    public const int Capacity = 128;
    public const int Success = 0;
    public const int Malformed = 1;
    public const int CapacityExceeded = 2;

    // A nonzero magnitude outside [10^-37, 10^37) already clamps even at posit32.
    private const int Padding = 36;

    internal static string GetText(uint[] characters, int length, string format, IFormatProvider provider)
    {
        var text = string.Create(length, characters, static (span, codes) =>
        {
            for (var i = 0; i < span.Length; i++) span[i] = (char)codes[i];
        });
        if (text == "NaR") return text;

        if (format is not (null or "" or "G" or "g" or "R" or "r"))
        {
            // Presentation only: retain .NET custom formats after the kernel has emitted the exact value.
            // Every finite posit32 fits binary64 exactly (at most 28 bits, scales -120 to 120).
            return double.Parse(text, CultureInfo.InvariantCulture).ToString(format, provider);
        }

        if (provider == CultureInfo.InvariantCulture) return text;
        var punctuation = NumberFormatInfo.GetInstance(provider);
        var magnitude = text.TrimStart('-').Replace(".", punctuation.NumberDecimalSeparator, StringComparison.Ordinal);
        return text[0] == '-' ? punctuation.NegativeSign + magnitude : magnitude;
    }

    internal static int Write(
        uint[] characters,
        int capacity,
        out int length,
        bool negative,
        uint significand,
        int scale)
    {
        length = 0;
        if (capacity < 1 || capacity > Capacity || capacity > characters.Length) return CapacityExceeded;
        if (significand == 0)
        {
            // Only the sign bit distinguishes NaR from zero.
            if (negative)
            {
                if (capacity < 3) return CapacityExceeded;
                characters[0] = 'N';
                characters[1] = 'a';
                characters[2] = 'R';
                length = 3;
            }
            else
            {
                characters[0] = '0';
                length = 1;
            }

            return Success;
        }

        // Build the integer coefficient from the leading bit down, including implicit integer zeros.
        // At most 121 bits (37 digits), or just the significant bits if the value has a fraction.
        const int point = 37;
        var digits = new byte[point + 120];
        var first = point - 1;
        var power = scale + 1;
        while (significand != 0 || power > 0)
        {
            var carry = (int)(significand >> 31);
            significand <<= 1;
            for (var i = point - 1; i >= first; i--)
            {
                var value = (digits[i] << 1) + carry;
                carry = value >= 10 ? 1 : 0;
                digits[i] = (byte)(value - (carry * 10));
            }

            if (carry != 0)
            {
                first--;
                digits[first] = 1;
            }

            power--;
        }

        // A fractional coefficient ends in a one bit. Each exact halving therefore appends a 5,
        // with no trailing zeros to trim. Every posit32 is a multiple of 2^-120 (section 3.2).
        var end = point;
        while (power < 0)
        {
            var carry = 0;
            for (var i = first; i < end; i++)
            {
                var value = carry + digits[i];
                digits[i] = (byte)(value >> 1);
                carry = (value & 1) * 10;
            }

            digits[end] = 5;
            end++;
            if (first < point - 1 && digits[first] == 0) first++;
            power++;
        }

        var required = end - first;
        if (negative) required++;
        if (end > point) required++;
        if (required > capacity) return CapacityExceeded;

        if (negative)
        {
            characters[0] = '-';
            length = 1;
        }

        for (var i = first; i < end; i++)
        {
            if (i == point)
            {
                characters[length] = '.';
                length++;
            }

            characters[length] = (uint)digits[i] + '0';
            length++;
        }

        return Success;
    }

    internal static uint[] GetCharacters(string number, IFormatProvider provider)
    {
        ArgumentNullException.ThrowIfNull(number);
        if (number.Length > Capacity) throw new OverflowException("Posit decimal input exceeds 128 characters.");

        var characters = new uint[number.Length];
        if (provider == CultureInfo.InvariantCulture || number == "NaR")
        {
            for (var i = 0; i < number.Length; i++) characters[i] = number[i];
            return characters;
        }

        var format = NumberFormatInfo.GetInstance(provider);
        var count = 0;
        for (var index = 0; index < number.Length;)
        {
            var remaining = number.AsSpan(index);
            if (number[index] is >= '0' and <= '9' or 'e' or 'E')
            {
                characters[count++] = number[index++];
            }
            else if (remaining.StartsWith(format.NumberDecimalSeparator, StringComparison.Ordinal))
            {
                characters[count++] = '.';
                index += format.NumberDecimalSeparator.Length;
            }
            else if (format.NegativeSign.Length > 0 && remaining.StartsWith(format.NegativeSign, StringComparison.Ordinal))
            {
                characters[count++] = '-';
                index += format.NegativeSign.Length;
            }
            else if (format.PositiveSign.Length > 0 && remaining.StartsWith(format.PositiveSign, StringComparison.Ordinal))
            {
                characters[count++] = '+';
                index += format.PositiveSign.Length;
            }
            else
            {
                throw new FormatException("Invalid posit decimal character.");
            }
        }

        return count == characters.Length ? characters : characters[..count];
    }

    internal static uint Read(
        uint[] characters,
        int length,
        out int status,
        out bool isNaR,
        out bool negative,
        out int scale)
    {
        scale = 0;
        negative = false;
        isNaR = false;
        status = CapacityExceeded;
        if (length < 0 || length > Capacity || length > characters.Length) return 0;
        status = Malformed;
        if (length == 0) return 0;
        if (length == 3 && characters[0] == 'N' && characters[1] == 'a' && characters[2] == 'R')
        {
            isNaR = true;
            status = Success;
            return 0;
        }

        negative = characters[0] == '-';
        var index = negative || characters[0] == '+' ? 1 : 0;
        var digits = new byte[Padding + Capacity + 123];
        var end = Padding;
        var fractional = 0;
        var hasPoint = false;
        var hasDigit = false;
        // Hastlayer can evaluate both operands of &&. Keep the array access inside the length guard.
        var hasExponent = false;
        while (index < length && !hasExponent)
        {
            var character = characters[index];
            if (character == 'e' || character == 'E')
            {
                hasExponent = true;
            }
            else if (character == '.' && !hasPoint)
            {
                hasPoint = true;
            }
            else
            {
                if (character < '0' || character > '9') return 0;
                hasDigit = true;
                if (hasPoint) fractional++;
                if (end > Padding || character != '0')
                {
                    digits[end] = (byte)(character - '0');
                    end++;
                }
            }

            index++;
        }

        if (!hasDigit) return 0;
        var exponent = 0;
        if (hasExponent)
        {
            if (index == length) return 0;
            var minus = characters[index] == '-';
            if (minus || characters[index] == '+') index++;
            if (index == length) return 0;
            while (index < length)
            {
                var character = characters[index];
                if (character < '0' || character > '9') return 0;
                // The point can move by at most Capacity places. Beyond that plus 37 only syntax matters.
                if (exponent < Capacity + 37) exponent = (exponent * 10) + (int)character - '0';
                index++;
            }

            if (minus) exponent = -exponent;
        }

        status = Success;
        if (end == Padding) return 0;
        var point = end + exponent - fractional;
        if (point < 0 || point > Padding + 37)
        {
            scale = point < 0 ? -121 : 120;
            return 1U << 31;
        }

        return Normalize(digits, point, end, out scale);
    }

    private static uint Normalize(byte[] digits, int point, int end, out int scale)
    {
        // A positive exponent can put the point beyond the stored digits; the buffer is zero-filled.
        if (end < point) end = point;

        // Halve exactly until only fractional digits remain. Each step drops at most one leading digit
        // and appends at most one trailing digit. 10^37 < 2^123, so 123 spare places suffice.
        var first = Padding;
        scale = 0;
        while (first < point)
        {
            var carry = 0;
            for (var i = first; i < end; i++)
            {
                var value = carry + digits[i];
                digits[i] = (byte)(value >> 1);
                carry = (value & 1) * 10;
            }

            digits[end] = (byte)(carry >> 1);
            end++;
            if (digits[first] == 0) first++;
            scale++;
        }

        // Each doubling emits one binary digit, leaving the exact decimal remainder. The first one occurs
        // within 123 steps (10^-37 > 2^-123). Even posit32 U1 needs only 29 significant bits.
        uint significand = 0;
        while (significand < (1U << 31))
        {
            if (significand == 0) scale--;
            var carry = 0;
            for (var i = end - 1; i >= point; i--)
            {
                var value = (digits[i] << 1) + carry;
                carry = value >= 10 ? 1 : 0;
                digits[i] = (byte)(value - (carry * 10));
            }

            significand = (significand << 1) | (uint)carry;
        }

        for (var i = point; i < end; i++)
        {
            if (digits[i] != 0) significand |= 1;
        }

        return significand;
    }
}
