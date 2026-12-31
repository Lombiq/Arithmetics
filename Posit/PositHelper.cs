using System.Runtime.CompilerServices;

namespace Lombiq.Arithmetics
{
    /* This is needed because Hastlayer doesn't support generics yet. */
    internal static class PositHelper
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte SetOne(byte bits, ushort index) => (byte)(bits | (1 << index));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ushort SetOne(ushort bits, ushort index) => (ushort)(bits | (1 << index));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint SetOne(uint bits, ushort index) => (bits | ((uint)1 << index));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ulong SetOne(ulong bits, ushort index) => (bits | ((ulong)1 << index));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte SetZero(byte bits, ushort index) => (byte)(bits & ~(1 << index));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ushort SetZero(ushort bits, ushort index) => (ushort)(bits & ~(1 << index));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint SetZero(uint bits, ushort index) => (uint)(bits & ~(1 << index));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ulong SetZero(ulong bits, ushort index) => bits & ~((ulong)1 << index);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte LengthOfRunOfBits(byte bits, byte startingPosition)
        {
            byte length = 1;
            bits <<= 8 - startingPosition;
            var startingBit = bits >> (8 - 1) & 1;
            bits <<= 1;

            for (var i = 0; i < startingPosition; i++)
            {
                if (bits >> (8 - 1) != startingBit)
                {
                    break;
                }

                bits <<= 1;
                length++;
            }

            return length;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte LengthOfRunOfBits(ushort bits, byte startingPosition)
        {
            byte length = 1;
            bits <<= 16 - startingPosition;
            var startingBit = bits >> (16 - 1) & 1;
            bits <<= 1;

            for (var i = 0; i < startingPosition; i++)
            {
                if (bits >> (16 - 1) != startingBit)
                {
                    break;
                }

                bits <<= 1;
                length++;
            }

            return length;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte LengthOfRunOfBits(uint bits, byte startingPosition)
        {
            byte length = 1;
            bits <<= 32 - startingPosition;
            var startingBit = bits >> (32 - 1) & 1;
            bits <<= 1;

            for (var i = 0; i < startingPosition; i++)
            {
                if (bits >> (32 - 1) != startingBit)
                {
                    break;
                }

                bits <<= 1;
                length++;
            }

            return length;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte LengthOfRunOfBits(ulong bits, byte startingPosition)
        {
            byte length = 1;
            bits <<= 64 - startingPosition;
            var startingBit = bits >> (64 - 1) & 1;
            bits <<= 1;

            for (var i = 0; i < startingPosition; i++)
            {
                if (bits >> (64 - 1) != startingBit)
                {
                    break;
                }

                bits <<= 1;
                length++;
            }

            return length;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte GetMostSignificantOnePosition(byte bits)
        {
            byte position = 0;

            while (bits != 0)
            {
                bits >>= 1;
                position++;
            }

            return position;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte GetMostSignificantOnePosition(ushort bits)
        {
            byte position = 0;

            while (bits != 0)
            {
                bits >>= 1;
                position++;
            }

            return position;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte GetMostSignificantOnePosition(uint bits)
        {
            byte position = 0;

            while (bits != 0)
            {
                bits >>= 1;
                position++;
            }

            return position;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte GetMostSignificantOnePosition(ulong bits)
        {
            byte position = 0;

            while (bits != 0)
            {
                bits >>= 1;
                position++;
            }

            return position;
        }

        // Top-aligned fractional exponent. Ticket 18 certifies Exp2's 49-bit grid; tickets 20 and 22
        // separately bound all 64 steps after the base changes for Exp and Exp10.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ulong Exp2Fraction(ulong fraction)
        {
            const ulong one = 1UL << 63;
            var product = one;
            var bit = 1;
            while (fraction != 0)
            {
                if (fraction >= one)
                {
                    // floor(2^63 * 2^(2^-bit)). Use ranges rather than a switch for Hastlayer.
                    ulong root;
                    if (bit < 9)
                    {
                        if (bit < 2) root = 0xB504F333F9DE6484UL;
                        else if (bit < 3) root = 0x9837F0518DB8A96FUL;
                        else if (bit < 4) root = 0x8B95C1E3EA8BD6E6UL;
                        else if (bit < 5) root = 0x85AAC367CC487B14UL;
                        else if (bit < 6) root = 0x82CD8698AC2BA1D7UL;
                        else if (bit < 7) root = 0x8164D1F3BC030773UL;
                        else if (bit < 8) root = 0x80B1ED4FD999AB6CUL;
                        else root = 0x8058D7D2D5E5F6B0UL;
                    }
                    else if (bit < 17)
                    {
                        if (bit < 10) root = 0x802C6436D0E04F50UL;
                        else if (bit < 11) root = 0x8016302F17467628UL;
                        else if (bit < 12) root = 0x800B179C82028FD0UL;
                        else if (bit < 13) root = 0x80058BAF7FEE3B5DUL;
                        else if (bit < 14) root = 0x8002C5D00FDCFCB6UL;
                        else if (bit < 15) root = 0x800162E61BED4A48UL;
                        else if (bit < 16) root = 0x8000B17292F702A3UL;
                        else root = 0x800058B92ABBAE02UL;
                    }
                    else if (bit < 25)
                    {
                        if (bit < 18) root = 0x80002C5C8DADE4D7UL;
                        else if (bit < 19) root = 0x8000162E44EAF636UL;
                        else if (bit < 20) root = 0x80000B1721FA7C18UL;
                        else if (bit < 21) root = 0x8000058B90DE7E4CUL;
                        else if (bit < 22) root = 0x800002C5C8678F36UL;
                        else if (bit < 23) root = 0x80000162E431DB9FUL;
                        else if (bit < 24) root = 0x800000B1721872D0UL;
                        else root = 0x80000058B90C1AA8UL;
                    }
                    else if (bit < 33)
                    {
                        if (bit < 26) root = 0x8000002C5C8605A4UL;
                        else if (bit < 27) root = 0x800000162E4300E6UL;
                        else if (bit < 28) root = 0x8000000B17217FF8UL;
                        else if (bit < 29) root = 0x800000058B90BFDDUL;
                        else if (bit < 30) root = 0x80000002C5C85FE6UL;
                        else if (bit < 31) root = 0x8000000162E42FF1UL;
                        else if (bit < 32) root = 0x80000000B17217F8UL;
                        else root = 0x8000000058B90BFCUL;
                    }
                    else root = one | (0x2C5C85FDUL >> (bit - 33));

                    // floor(product * root / 2^63) using four 32-by-32 products. Carry all middle bits
                    // before shifting; truncating the cross terms separately would lose the certificate.
                    var high = product >> 32;
                    var low = product & uint.MaxValue;
                    var rootHigh = root >> 32;
                    var rootLow = root & uint.MaxValue;
                    var cross1 = high * rootLow;
                    var cross2 = low * rootHigh;
                    var middle = ((low * rootLow) >> 32) + (cross1 & uint.MaxValue) + (cross2 & uint.MaxValue);
                    product = (((high * rootHigh) + (cross1 >> 32) + (cross2 >> 32)) << 1) + (middle >> 31);
                }

                fraction <<= 1;
                bit++;
            }

            return product;
        }

        // For t = (m / 2^30) * 2^-shift < 1, return |2^(+/-t) - 1| * 2^shift in Q63.
        // Factor out the first t so the final multiply never loses a tiny input. See ticket 19.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ulong Exp2Minus1Fraction(ulong m, int shift, bool negative)
        {
            ulong series = 0;
            for (var degree = 18; degree >= 1; degree--)
            {
                // floor(2^63 * ln(2)^degree / degree!). Use ranges for Hastlayer.
                ulong coefficient;
                if (degree < 10)
                {
                    if (degree < 2) coefficient = 0x58B90BFBE8E7BCD5UL;
                    else if (degree < 3) coefficient = 0x1EBFBDFF82C58EA8UL;
                    else if (degree < 4) coefficient = 0x71AC235C1282FE2UL;
                    else if (degree < 5) coefficient = 0x13B2AB6FBA4E772UL;
                    else if (degree < 6) coefficient = 0x2BB0FFCF14CE62UL;
                    else if (degree < 7) coefficient = 0x50C244BE1B1E1UL;
                    else if (degree < 8) coefficient = 0x7FF2FF1622C3UL;
                    else if (degree < 9) coefficient = 0xB160111D2E4UL;
                    else coefficient = 0xDA929E9CAFUL;
                }
                else
                {
                    if (degree < 11) coefficient = 0xF267A8AC5UL;
                    else if (degree < 12) coefficient = 0xF465639AUL;
                    else if (degree < 13) coefficient = 0xE1DEB28UL;
                    else if (degree < 14) coefficient = 0xC0B0C9UL;
                    else if (degree < 15) coefficient = 0x98A4BUL;
                    else if (degree < 16) coefficient = 0x70DBUL;
                    else if (degree < 17) coefficient = 0x4E3UL;
                    else if (degree < 18) coefficient = 0x33UL;
                    else coefficient = 1;
                }

                var tail = series >> shift;
                var sum = negative ? coefficient - tail : coefficient + tail;
                // Split before multiplying: the high half contributes an exact multiple of four.
                series = (((sum >> 32) * m) << 2) + (((sum & uint.MaxValue) * m) >> 30);
            }

            return series;
        }

        // floor(2^63 / ln(2)). See PositExpTests for the enclosing logarithm series.
        public const ulong Log2E = 0xB8AA3B295C17F0BBUL;

        // floor(2^62 * log2(10)). See PositExp10Tests for the enclosing powers of two.
        public const ulong Log2Ten = 0xD49A784BCD1B8AFEUL;

        // Extract log2(m) in Q63 for a Q63 significand in [1, 2). Each normalized square
        // emits one bit. Ticket 24 bounds the total error in the original logarithm, not in m.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ulong Log2Fraction(ulong significand)
        {
            ulong fraction = 0;
            for (var bit = 0; bit < 63; bit++)
            {
                var high = significand >> 32;
                var low = significand & uint.MaxValue;
                var cross = high * low;
                var middle = ((low * low) >> 32) + ((cross & uint.MaxValue) << 1);
                var square = (high * high) + ((cross >> 32) << 1) + (middle >> 32);

                // The high word holds m^2/2. Below two, restore bit 63 of the low word too.
                fraction <<= 1;
                if (square >= (1UL << 63))
                {
                    fraction++;
                    significand = square;
                }
                else
                {
                    significand = (square << 1) | ((middle >> 31) & 1);
                }
            }

            return fraction;
        }
    }
}
