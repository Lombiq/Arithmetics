using System;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Lombiq.Arithmetics
{
    public readonly struct Posit8E2 : IComparable, IConvertible, IFormattable, IEquatable<Posit8E2>, IComparable<Posit8E2>
    {
        public byte PositBits { get; }

        #region Posit structure

        public const byte MaximumExponentSize = 2;

        public const byte Size = 8;

        public const uint Useed = 1 << (1 << MaximumExponentSize);

        public const byte FirstRegimeBitIndex = Size - 2;

        public const byte FirstRegimeBitPosition = Size - 1;

        public const byte SizeMinusFixedBits = Size - 2 - MaximumExponentSize;

        public const ushort QuireSize = 128;

        public const short QuireFractionSize = ((4 * Size) - 8) * (1 << MaximumExponentSize) / 2;

        #endregion

        #region Posit Masks

        public const byte SignBitMask = (byte)1 << (Size - 1);

        public const byte FirstRegimeBitBitMask = 1 << (Size - 2);

        public const byte EmptyBitMask = 0;

        public const byte MaxValueBitMask = byte.MaxValue - SignBitMask;

        public const byte MinPositiveValueBitMask = 1;

        public const byte NaNBitMask = SignBitMask;

        public const uint Float32ExponentMask = 0x_7f80_0000;

        public const uint Float32FractionMask = 0x_007f_ffff;

        public const uint Float32HiddenBitMask = 0x_0080_0000;

        public const uint Float32SignBitMask = 0x_8000_0000;

        public const ulong Double64FractionMask = 0x000F_FFFF_FFFF_FFFF;

        public const ulong Double64ExponentMask = 0x7FF0_0000_0000_0000;

        public const ulong Double64HiddenBitMask = 0x0010_0000_0000_0000;

        #endregion

        #region Posit constructors

        public Posit8E2(byte bits, bool fromBitMask) =>
            PositBits = fromBitMask ? bits : new Posit8E2(bits).PositBits;

        /// <summary>Rounds the matching quire once per section 4.1 without modifying it.</summary>
        /// <exception cref="ArgumentException">The quire width does not match this precision.</exception>
        public Posit8E2(Quire q)
        {
            if (q.Size != QuireSize || q.SegmentCount != QuireSize / 64)
            {
                throw new ArgumentException("Quire width must be 16 times the posit precision.", nameof(q));
            }

            const ulong topBit = 1UL << 63;
            var negative = q.Segments[(QuireSize / 64) - 1] >= topBit;
            var carry = negative;
            var scale = 0;
            ulong significand = 0, next = 0, sticky = 0;
            ulong previous = 0, lower = 0;
            for (var i = 0; i < QuireSize / 64; i++)
            {
                // Take the magnitude low limb first. Only the reserved NaR retains the sign bit.
                var limb = q.Segments[i];
                if (negative)
                {
                    limb = carry ? 0UL - limb : ~limb;
                    carry = carry && limb == 0;
                }

                if (limb != 0)
                {
                    scale = (i * 64) + 63 - QuireFractionSize;
                    significand = limb;
                    next = previous;
                    sticky = lower;
                }

                lower |= previous;
                previous = limb;
            }

            if (significand == 0)
            {
                PositBits = EmptyBitMask;
                return;
            }

            if (scale == QuireSize - 1 - QuireFractionSize && significand >= topBit)
            {
                PositBits = NaRBitMask;
                return;
            }

            // At most 63 shifts: the leading limb is nonzero.
            while (significand < topBit)
            {
                significand = (significand << 1) | (next >> 63);
                next <<= 1;
                scale--;
            }

            ulong magnitude;
            if (scale >= 24)
            {
                magnitude = SignBitMask - 1;
            }
            else if (scale < -24)
            {
                magnitude = 1;
            }
            else
            {
                // The low 32 bits are below U1 even at maximum precision. Include them in sticky
                // because shifting behind a long regime can discard them.
                var regimeK = scale >> 2;
                var regime = regimeK >= 0 ? ~(ulong.MaxValue >> (regimeK + 1)) : topBit >> -regimeK;
                var regimeLength = regimeK >= 0 ? regimeK + 2 : 1 - regimeK;
                var exponentAndFraction = ((ulong)(scale & 3) << 62) |
                    (((significand) & (topBit - 1)) >> 1);
                var encoding = regime | (exponentAndFraction >> regimeLength);
                magnitude = encoding >> 57;
                if ((encoding & (1UL << 56)) != 0 &&
                    ((sticky | next | (significand & uint.MaxValue)) != 0 || (encoding & ((1UL << 56) - 1)) != 0 ||
                    (magnitude & 1) != 0))
                {
                    magnitude++;
                }
            }

            var resultBits = (byte)magnitude;
            PositBits = negative ? GetTwosComplement(resultBits) : resultBits;
        }

        public Posit8E2(sbyte value) =>
            PositBits = FromIntegerBits((byte)value, 1UL << 7, signed: true);

        public static explicit operator sbyte(Posit8E2 x) =>
            (sbyte)ToIntegerBits(x.PositBits, 1UL << 7, signed: true);

        public Posit8E2(byte value) =>
            PositBits = FromIntegerBits(value, 1UL << 7, signed: false);

        public static explicit operator byte(Posit8E2 x) =>
            (byte)ToIntegerBits(x.PositBits, 1UL << 7, signed: false);

        public Posit8E2(short value) =>
            PositBits = FromIntegerBits((ushort)value, 1UL << 15, signed: true);

        public static explicit operator short(Posit8E2 x) =>
            (short)ToIntegerBits(x.PositBits, 1UL << 15, signed: true);

        public Posit8E2(ushort value) =>
            PositBits = FromIntegerBits(value, 1UL << 15, signed: false);

        public static explicit operator ushort(Posit8E2 x) =>
            (ushort)ToIntegerBits(x.PositBits, 1UL << 15, signed: false);

        public Posit8E2(int value) =>
            PositBits = FromIntegerBits((uint)value, 1UL << 31, signed: true);

        public static explicit operator int(Posit8E2 x) =>
            (int)ToIntegerBits(x.PositBits, 1UL << 31, signed: true);

        public Posit8E2(uint value) =>
            PositBits = FromIntegerBits(value, 1UL << 31, signed: false);

        public static explicit operator uint(Posit8E2 x) =>
            (uint)ToIntegerBits(x.PositBits, 1UL << 31, signed: false);

        public Posit8E2(long value) =>
            PositBits = FromIntegerBits((ulong)value, 1UL << 63, signed: true);

        public static explicit operator long(Posit8E2 x) =>
            (long)ToIntegerBits(x.PositBits, 1UL << 63, signed: true);

        public Posit8E2(ulong value) =>
            PositBits = FromIntegerBits(value, 1UL << 63, signed: false);

        public static explicit operator ulong(Posit8E2 x) =>
            (ulong)ToIntegerBits(x.PositBits, 1UL << 63, signed: false);

        public Posit8E2(nint value) =>
            this = nint.Size == 4 ? new Posit8E2((int)value) : new Posit8E2((long)value);

        public static explicit operator nint(Posit8E2 x) =>
            (nint)(nint.Size == 4 ? (int)x : (long)x);

        public Posit8E2(Int128 value) =>
            this = FromInt128Bits((ulong)value, (ulong)(value >> 64), signed: true);

        public static explicit operator Int128(Posit8E2 x)
        {
            var low = x.ToInt128Bits(signed: true, out var high);
            return ((Int128)high << 64) | low;
        }

        public Posit8E2(nuint value) =>
            this = nuint.Size == 4 ? new Posit8E2((uint)value) : new Posit8E2((ulong)value);

        public static explicit operator nuint(Posit8E2 x) =>
            (nuint)(nuint.Size == 4 ? (uint)x : (ulong)x);

        public Posit8E2(UInt128 value) =>
            this = FromInt128Bits((ulong)value, (ulong)(value >> 64), signed: false);

        public static explicit operator UInt128(Posit8E2 x)
        {
            var low = x.ToInt128Bits(signed: false, out var high);
            return ((UInt128)high << 64) | low;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static byte FromIntegerBits(ulong bits, ulong signBit, bool signed)
        {
            if (bits == signBit) return NaRBitMask;
            if (bits == 0) return EmptyBitMask;

            const ulong topBit = 1UL << 63;
            var negative = signed && bits > signBit;
            // Subtraction modulo 2^64 also covers a 64-bit source (signBit << 1 is then zero).
            var significand = negative ? (signBit << 1) - bits : bits;
            var scale = 63;
            while (significand < topBit)
            {
                significand <<= 1;
                scale--;
            }

            ulong magnitude;
            if (scale >= 24)
            {
                magnitude = SignBitMask - 1;
            }
            else
            {
                // At most 18 bits fall off (scale <= 63). The entire low half is below the U1 bit,
                // so its OR preserves all such bits without turning a tie into a round-up.
                var regimeK = scale >> 2;
                var regime = regimeK >= 0 ? ~(ulong.MaxValue >> (regimeK + 1)) : topBit >> -regimeK;
                var regimeLength = regimeK >= 0 ? regimeK + 2 : 1 - regimeK;
                var exponentAndFraction = ((ulong)(scale & 3) << 62) |
                    (((significand) & (topBit - 1)) >> 1);
                var encoding = regime | (exponentAndFraction >> regimeLength);
                magnitude = encoding >> 57;
                if ((encoding & (1UL << 56)) != 0 &&
                    ((significand & uint.MaxValue) != 0 || (encoding & ((1UL << 56) - 1)) != 0 ||
                    (magnitude & 1) != 0))
                {
                    magnitude++;
                }
            }

            var resultBits = (byte)magnitude;
            return negative ? GetTwosComplement(resultBits) : resultBits;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ulong ToIntegerBits(byte bits, ulong signBit, bool signed)
        {
            if ((bits & (SignBitMask - 1)) == 0) return bits == EmptyBitMask ? 0UL : signBit;

            const ulong topBit = 1UL << 63;
            var negative = (bits & SignBitMask) != 0;
            ulong value = negative ? GetTwosComplement(bits) : bits;
            var valueAligned = value << 57;
            var valueRegimeIsPositive = valueAligned >= topBit;
            var valueRunProbe = valueRegimeIsPositive ? ~valueAligned : valueAligned;
            var valueRunLength = 0;
            while (valueRunProbe < topBit)
            {
                valueRunProbe <<= 1;
                valueRunLength++;
            }

            var valueRest = valueAligned << (valueRunLength + 1);
            var valueScale = ((valueRegimeIsPositive ? valueRunLength - 1 : -valueRunLength) << 2) +
                (int)(valueRest >> 62);
            var valueSignificand = (1UL << 6) | ((valueRest << 2) >> 58);

            ulong magnitude;
            if (valueScale >= 64)
            {
                magnitude = signBit;
            }
            else if (valueScale < 0)
            {
                // Half ties to zero, including for negative inputs to unsigned conversions.
                magnitude = valueScale == -1 && valueSignificand > (1UL << (Size - 2)) ? 1UL : 0UL;
            }
            else
            {
                // Align the hidden bit at 63. The low 63 bits after scaling are the exact fraction.
                var significand = valueSignificand << (65 - Size);
                magnitude = significand >> (63 - valueScale);
                var remainder = (significand << valueScale) & (topBit - 1);
                if (remainder > (topBit >> 1) || (remainder == (topBit >> 1) && (magnitude & 1) != 0))
                {
                    magnitude++;
                }
            }

            // The signed minimum has the same bits as the out-of-range sentinel.
            var limit = signed ? signBit - 1 : signBit | (signBit - 1);
            var result = negative ? 0UL - magnitude : magnitude;
            return magnitude > limit || (!signed && negative && magnitude != 0) ? signBit : result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Posit8E2 FromInt128Bits(ulong low, ulong high, bool signed)
        {
            const ulong topBit = 1UL << 63;
            if (high == topBit && low == 0) return new Posit8E2(NaRBitMask, fromBitMask: true);
            if ((high | low) == 0) return new Posit8E2(EmptyBitMask, fromBitMask: true);

            var negative = signed && high >= topBit;
            if (negative)
            {
                high = low == 0 ? 0UL - high : ~high;
                low = 0UL - low;
            }

            var significand = high == 0 ? low : high;
            var tail = high == 0 ? 0UL : low;
            var scale = high == 0 ? 63 : 127;
            while (significand < topBit)
            {
                significand = (significand << 1) | (tail >> 63);
                tail <<= 1;
                scale--;
            }

            ulong magnitude;
            if (scale >= 24)
            {
                magnitude = SignBitMask - 1;
            }
            else
            {
                // At most 32 bits fall off (scale < 120). The tail and low half lie below the U1 bit,
                // so their OR preserves every discarded bit needed to distinguish a tie.
                var regimeK = scale >> 2;
                var regime = regimeK >= 0 ? ~(ulong.MaxValue >> (regimeK + 1)) : topBit >> -regimeK;
                var regimeLength = regimeK >= 0 ? regimeK + 2 : 1 - regimeK;
                var exponentAndFraction = ((ulong)(scale & 3) << 62) |
                    (((significand) & (topBit - 1)) >> 1);
                var encoding = regime | (exponentAndFraction >> regimeLength);
                magnitude = encoding >> 57;
                if ((encoding & (1UL << 56)) != 0 &&
                    (tail != 0 || (significand & uint.MaxValue) != 0 || (encoding & ((1UL << 56) - 1)) != 0 ||
                    (magnitude & 1) != 0))
                {
                    magnitude++;
                }
            }

            var resultBits = (byte)magnitude;
            return new Posit8E2(negative ? GetTwosComplement(resultBits) : resultBits, fromBitMask: true);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ulong ToInt128Bits(bool signed, out ulong high)
        {
            var bits = PositBits;
            const ulong topBit = 1UL << 63;
            high = 0;
            if ((bits & (SignBitMask - 1)) == 0)
            {
                if (bits == NaRBitMask) high = topBit;
                return 0;
            }

            var negative = (bits & SignBitMask) != 0;
            ulong value = negative ? GetTwosComplement(bits) : bits;
            var valueAligned = value << 57;
            var valueRegimeIsPositive = valueAligned >= topBit;
            var valueRunProbe = valueRegimeIsPositive ? ~valueAligned : valueAligned;
            var valueRunLength = 0;
            while (valueRunProbe < topBit)
            {
                valueRunProbe <<= 1;
                valueRunLength++;
            }

            var valueRest = valueAligned << (valueRunLength + 1);
            var valueScale = ((valueRegimeIsPositive ? valueRunLength - 1 : -valueRunLength) << 2) +
                (int)(valueRest >> 62);
            var valueSignificand = (1UL << 6) | ((valueRest << 2) >> 58);

            ulong magnitude;
            if (valueScale >= 64)
            {
                // Scales 64..120 are already integral. Split the aligned significand across both limbs.
                var aligned = valueSignificand << (65 - Size);
                high = aligned >> (127 - valueScale);
                magnitude = aligned << (valueScale - 63);
            }
            else if (valueScale < 0)
            {
                // Half ties to zero, including for negative inputs to unsigned conversions.
                magnitude = valueScale == -1 && valueSignificand > (1UL << (Size - 2)) ? 1UL : 0UL;
            }
            else
            {
                // Align the hidden bit at 63. The low 63 bits after scaling are the exact fraction.
                var significand = valueSignificand << (65 - Size);
                magnitude = significand >> (63 - valueScale);
                var remainder = (significand << valueScale) & (topBit - 1);
                if (remainder > (topBit >> 1) || (remainder == (topBit >> 1) && (magnitude & 1) != 0))
                {
                    magnitude++;
                }
            }

            // Every finite magnitude fits Int128; only a negative nonzero integer is outside UInt128.
            if (!negative || (high | magnitude) == 0) return magnitude;
            if (!signed)
            {
                high = topBit;
                return 0;
            }

            high = magnitude == 0 ? 0UL - high : ~high;
            return 0UL - magnitude;
        }

        public Posit8E2(Half halfBits) =>
            this = FromHalfBits(BitConverter.HalfToUInt16Bits(halfBits));

        public static explicit operator Half(Posit8E2 x) =>
            BitConverter.UInt16BitsToHalf(x.ToHalfBits());

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Posit8E2 FromHalfBits(ushort bits) =>
            new(FromIeeeBits(bits, 10, 15), fromBitMask: true);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ushort ToHalfBits() =>
            (ushort)ToIeeeBits(PositBits, 10, 15);

        public Posit8E2(float floatBits) =>
            this = FromSingleBits(BitConverter.SingleToUInt32Bits(floatBits));

        public static explicit operator float(Posit8E2 x) =>
            BitConverter.UInt32BitsToSingle(x.ToSingleBits());

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Posit8E2 FromSingleBits(uint bits) =>
            new(FromIeeeBits(bits, 23, 127), fromBitMask: true);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint ToSingleBits() =>
            (uint)ToIeeeBits(PositBits, 23, 127);

        public Posit8E2(double doubleBits) =>
            this = FromDoubleBits(BitConverter.DoubleToUInt64Bits(doubleBits));

        public static explicit operator double(Posit8E2 x) =>
            BitConverter.UInt64BitsToDouble(x.ToDoubleBits());

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Posit8E2 FromDoubleBits(ulong bits) =>
            new(FromIeeeBits(bits, 52, 1023), fromBitMask: true);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ulong ToDoubleBits() =>
            (ulong)ToIeeeBits(PositBits, 52, 1023);

        private static byte FromIeeeBits(ulong bits, int fractionSize, int bias)
        {
            const ulong topBit = 1UL << 63;
            var hidden = 1UL << fractionSize;
            var signAndExponent = (int)(bits >> fractionSize);
            var exponentMask = (bias << 1) + 1;
            var exponent = signAndExponent & exponentMask;
            if (exponent == exponentMask) return NaRBitMask;

            var negative = signAndExponent > exponentMask;
            var significand = bits & (hidden - 1);
            var scale = exponent - bias;
            if (exponent == 0)
            {
                if (significand == 0) return EmptyBitMask;
                scale++;
                while (significand < hidden)
                {
                    significand <<= 1;
                    scale--;
                }
            }
            else
            {
                significand |= hidden;
            }

            significand <<= 63 - fractionSize;
            ulong magnitude;
            if (scale >= 24)
            {
                magnitude = SignBitMask - 1;
            }
            else if (scale < -24)
            {
                magnitude = 1;
            }
            else
            {
                // Packing drops at most 32 bits. All are below U1, so their OR supplies the sticky bit.
                var regimeK = scale >> 2;
                var regime = regimeK >= 0 ? ~(ulong.MaxValue >> (regimeK + 1)) : topBit >> -regimeK;
                var regimeLength = regimeK >= 0 ? regimeK + 2 : 1 - regimeK;
                var exponentAndFraction = ((ulong)(scale & 3) << 62) |
                    (((significand) & (topBit - 1)) >> 1);
                var encoding = regime | (exponentAndFraction >> regimeLength);
                magnitude = encoding >> 57;
                if ((encoding & (1UL << 56)) != 0 &&
                    ((significand & uint.MaxValue) != 0 || (encoding & ((1UL << 56) - 1)) != 0 ||
                    (magnitude & 1) != 0))
                {
                    magnitude++;
                }
            }

            var resultBits = (byte)magnitude;
            return negative ? GetTwosComplement(resultBits) : resultBits;
        }

        private static ulong ToIeeeBits(byte bits, int fractionSize, int bias)
        {
            if (bits == EmptyBitMask) return 0;
            var maxExponent = bias << 1;
            var infinity = (ulong)(maxExponent + 1) << fractionSize;
            var signBit = (ulong)(maxExponent + 2) << fractionSize;
            if (bits == NaRBitMask) return signBit | infinity | (1UL << (fractionSize - 1));

            const ulong topBit = 1UL << 63;
            var negative = (bits & SignBitMask) != 0;
            ulong value = negative ? GetTwosComplement(bits) : bits;
            var valueAligned = value << 57;
            var valueRegimeIsPositive = valueAligned >= topBit;
            var valueRunProbe = valueRegimeIsPositive ? ~valueAligned : valueAligned;
            var valueRunLength = 0;
            while (valueRunProbe < topBit)
            {
                valueRunProbe <<= 1;
                valueRunLength++;
            }

            var valueRest = valueAligned << (valueRunLength + 1);
            var valueScale = ((valueRegimeIsPositive ? valueRunLength - 1 : -valueRunLength) << 2) +
                (int)(valueRest >> 62);
            var valueSignificand = (1UL << 6) | ((valueRest << 2) >> 58);

            var sign = negative ? signBit : 0UL;
            var exponent = valueScale + bias;
            if (exponent > maxExponent) return sign | infinity;
            if (exponent < -fractionSize) return sign;

            // Align at bit 62 so even half a subnormal unit needs only a 63-bit shift.
            var significand = valueSignificand << (64 - Size);
            var shift = 62 - fractionSize;
            if (exponent < 1)
            {
                shift += 1 - exponent;
                exponent = 1;
            }

            var rounded = significand >> shift;
            var half = 1UL << (shift - 1);
            var remainder = significand & ((half << 1) - 1);
            if (remainder > half || (remainder == half && (rounded & 1) != 0)) rounded++;

            // The hidden bit contributes one exponent unit. Addition carries through to infinity if needed.
            return sign | (((ulong)(exponent - 1) << fractionSize) + rounded);
        }

        #endregion

        #region Posit constructors for Posit conversions

        public Posit8E2(bool sign, short scaleFactor, byte fraction)
        {
            var resultRegimeKValue = scaleFactor / (1 << MaximumExponentSize);
            var resultExponentBits = scaleFactor % (1 << MaximumExponentSize);

            if (resultExponentBits < 0)
            {
                resultRegimeKValue -= 1;
                resultExponentBits += 1 << MaximumExponentSize;
            }

            PositBits = AssemblePositBitsWithRounding(
                sign,
                resultRegimeKValue,
                (byte)resultExponentBits,
                fraction);
        }

        public Posit8E2(bool sign, short scaleFactor, ushort fraction)
        {
            var resultRegimeKValue = scaleFactor / (1 << MaximumExponentSize);
            var resultExponentBits = scaleFactor % (1 << MaximumExponentSize);

            if (resultExponentBits < 0)
            {
                resultRegimeKValue -= 1;
                resultExponentBits += 1 << MaximumExponentSize;
            }

            PositBits = AssemblePositBitsWithRounding(
                sign,
                resultRegimeKValue,
                (ushort)resultExponentBits,
                fraction);
        }

        public Posit8E2(bool sign, short scaleFactor, uint fraction)
        {
            var resultRegimeKValue = scaleFactor / (1 << MaximumExponentSize);
            var resultExponentBits = scaleFactor % (1 << MaximumExponentSize);

            if (resultExponentBits < 0)
            {
                resultRegimeKValue -= 1;
                resultExponentBits += 1 << MaximumExponentSize;
            }

            PositBits = AssemblePositBitsWithRounding(
                sign,
                resultRegimeKValue,
                (uint)resultExponentBits,
                fraction);
        }

        #endregion

        #region Posit numeric states

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsPositive() => (PositBits & SignBitMask) == EmptyBitMask;

        public const byte NaRBitMask = NaNBitMask;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNaR() => PositBits == NaRBitMask;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNegative() => (PositBits & SignBitMask) != EmptyBitMask && !IsNaR();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsNaN() => PositBits == NaNBitMask;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsZero() => PositBits == EmptyBitMask;

        #endregion

        #region Methods to assemble Posits

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte EncodeRegimeBits(int regimeKValue)
        {
            byte regimeBits;
            if (regimeKValue > 0)
            {
                regimeBits = (byte)((1 << (regimeKValue + 1)) - 1);
                regimeBits <<= Size - PositHelper.GetMostSignificantOnePosition(regimeBits) - 1;
            }
            else
            {
                regimeBits = (byte)(FirstRegimeBitBitMask >> -regimeKValue);
            }

            return regimeBits;
        }

        public static byte AssemblePositBitsWithRounding(
            bool signBit,
            int regimeKValue,
            byte exponentBits,
            byte fractionBits)
        {
            if (regimeKValue >= Size - 2)
            {
                return signBit ? (byte)(SignBitMask + 1) : MaxValueBitMask;
            }

            if (regimeKValue < -(Size - 2))
            {
                return signBit ? byte.MaxValue : MinPositiveValueBitMask;
            }

            // Calculating the regime.
            var wholePosit = EncodeRegimeBits(regimeKValue);

            // Attaching the exponent.
            var regimeLength = PositHelper.LengthOfRunOfBits(wholePosit, FirstRegimeBitPosition);

            var fractionMostSignificantOneIndex = PositHelper.GetMostSignificantOnePosition(fractionBits) - 1;

            // Hiding the hidden bit, as it is always 1.
            fractionBits = PositHelper.SetZero(fractionBits, (ushort)fractionMostSignificantOneIndex);
            var exponentShiftedLeftBy = (sbyte)SizeMinusFixedBits - regimeLength;
            wholePosit += exponentShiftedLeftBy >= 0
                ? (byte)(exponentBits << exponentShiftedLeftBy)
                : (byte)(exponentBits >> -exponentShiftedLeftBy);

            // Calculating rounding.
            if (exponentShiftedLeftBy < 0)
            {
                exponentBits <<= Size + exponentShiftedLeftBy;

                if (exponentBits < SignBitMask)
                {
                    return signBit ? GetTwosComplement(wholePosit) : wholePosit;
                }

                if ((exponentBits == SignBitMask) && fractionBits == 0)
                {
                    wholePosit += (byte)(wholePosit & 1);
                }
                else
                {
                    wholePosit += 1;
                }

                return signBit ? GetTwosComplement(wholePosit) : wholePosit;
            }

            var fractionShiftedLeftBy = SizeMinusFixedBits - fractionMostSignificantOneIndex - regimeLength;

            // Attaching the fraction.
            wholePosit += fractionShiftedLeftBy >= 0
                ? (byte)(fractionBits << fractionShiftedLeftBy)
                : (byte)(fractionBits >> -fractionShiftedLeftBy);

            // Calculating rounding.
            if (fractionShiftedLeftBy < 0)
            {
                if (Size + fractionShiftedLeftBy >= 0)
                {
                    fractionBits <<= Size + fractionShiftedLeftBy;
                }
                else
                {
                    fractionBits >>= -(Size + fractionShiftedLeftBy);
                }

                if (fractionBits >= SignBitMask)
                {
                    if (fractionBits == SignBitMask)
                    {
                        wholePosit += (byte)(wholePosit & 1);
                    }
                    else
                    {
                        wholePosit++;
                    }
                }
            }

            return signBit ? GetTwosComplement(wholePosit) : wholePosit;
        }

        // This method is necessary for conversions from posits wiht bigger underlying structures.
        public static byte AssemblePositBitsWithRounding(
            bool signBit,
            int regimeKValue,
            ushort exponentBits,
            ushort fractionBits)
        {
            if (regimeKValue >= Size - 2)
            {
                return signBit ? (byte)(SignBitMask + 1) : MaxValueBitMask;
            }

            if (regimeKValue < -(Size - 2))
            {
                return signBit ? byte.MaxValue : MinPositiveValueBitMask;
            }

            // Calculating the regime.
            var wholePosit = EncodeRegimeBits(regimeKValue);

            // Attaching the exponent.
            var regimeLength = PositHelper.LengthOfRunOfBits(wholePosit, FirstRegimeBitPosition);

            // Will need to be careful with this if >= Size?
            var fractionMostSignificantOneIndex = PositHelper.GetMostSignificantOnePosition(fractionBits) - 1;

            // Hiding the hidden bit as it is always 1.
            fractionBits = PositHelper.SetZero(fractionBits, (ushort)fractionMostSignificantOneIndex);
            var exponentShiftedLeftBy = (sbyte)SizeMinusFixedBits - regimeLength;

            wholePosit += exponentShiftedLeftBy >= 0
                ? (byte)(exponentBits << exponentShiftedLeftBy)
                : (byte)(exponentBits >> -exponentShiftedLeftBy);

            // Calculating rounding.
            // The exponent is shifted to the right, so no fraction bits will fit in the number.
            if (exponentShiftedLeftBy < 0)
            {
                // This places the first exponent bit that won't fit to the Most Significant Position.
                exponentBits <<= Size + exponentShiftedLeftBy;

                if ((byte)exponentBits < SignBitMask)
                {
                    // The first non-fitting exponent bit is zero, so we dont round up.
                    return signBit ? GetTwosComplement(wholePosit) : wholePosit;
                }

                if (((byte)exponentBits == SignBitMask) && (fractionBits == 0))
                {
                    wholePosit += (byte)(wholePosit & 1);
                }
                else
                {
                    // The first non fitting exponent bit is one, and the others are not all 0s, so we round up.
                    wholePosit += 1;
                }

                return signBit ? GetTwosComplement(wholePosit) : wholePosit;
            }

            var fractionShiftedLeftBy = SizeMinusFixedBits - fractionMostSignificantOneIndex - regimeLength;

            // Attaching the fraction.
            // The casts should be OK because fractionBits will still be testable to decide rounding.
            wholePosit += fractionShiftedLeftBy >= 0
                ? (byte)(fractionBits << fractionShiftedLeftBy)
                : (byte)(fractionBits >> -fractionShiftedLeftBy);

            // Calculating rounding.
            // There are lost fraction bits.
            if (fractionShiftedLeftBy < 0)
            {
                if (16 + fractionShiftedLeftBy >= 0)
                {
                    fractionBits <<= 16 + fractionShiftedLeftBy;
                }
                else
                {
                    fractionBits >>= -(16 + fractionShiftedLeftBy);
                }

                if (fractionBits >= ((ushort)1 << (16 - 1)))
                {
                    if (fractionBits == ((ushort)1 << (16 - 1)))
                    {
                        wholePosit += (byte)(wholePosit & 1);
                    }
                    else
                    {
                        wholePosit++;
                    }
                }
            }

            return signBit ? GetTwosComplement(wholePosit) : wholePosit;
        }
        // This method is necessary for conversions from posits wiht bigger underlying structures.
        public static byte AssemblePositBitsWithRounding(
            bool signBit,
            int regimeKValue,
            uint exponentBits,
            uint fractionBits)
        {
            if (regimeKValue >= Size - 2)
            {
                return signBit ? (byte)(SignBitMask + 1) : MaxValueBitMask;
            }

            if (regimeKValue < -(Size - 2))
            {
                return signBit ? byte.MaxValue : MinPositiveValueBitMask;
            }

            // Calculating the regime.
            var wholePosit = EncodeRegimeBits(regimeKValue);

            // Attaching the exponent.
            var regimeLength = PositHelper.LengthOfRunOfBits(wholePosit, FirstRegimeBitPosition);

            // Will need to be careful with this if >= Size?
            var fractionMostSignificantOneIndex = PositHelper.GetMostSignificantOnePosition(fractionBits) - 1;

            // Hiding the hidden bit as it is always 1.
            fractionBits = PositHelper.SetZero(fractionBits, (ushort)fractionMostSignificantOneIndex);
            var exponentShiftedLeftBy = (sbyte)SizeMinusFixedBits - regimeLength;

            wholePosit += exponentShiftedLeftBy >= 0
                ? (byte)(exponentBits << exponentShiftedLeftBy)
                : (byte)(exponentBits >> -exponentShiftedLeftBy);

            // Calculating rounding.
            // The exponent is shifted to the right, so no fraction bits will fit in the number.
            if (exponentShiftedLeftBy < 0)
            {
                // This places the first exponent bit that won't fit to the Most Significant Position.
                exponentBits <<= Size + exponentShiftedLeftBy;

                if ((byte)exponentBits < SignBitMask)
                {
                    // The first non-fitting exponent bit is zero, so we dont round up.
                    return signBit ? GetTwosComplement(wholePosit) : wholePosit;
                }

                if (((byte)exponentBits == SignBitMask) && (fractionBits == 0))
                {
                    wholePosit += (byte)(wholePosit & 1);
                }
                else
                {
                    // The first non fitting exponent bit is one, and the others are not all 0s, so we round up.
                    wholePosit += 1;
                }

                return signBit ? GetTwosComplement(wholePosit) : wholePosit;
            }

            var fractionShiftedLeftBy = SizeMinusFixedBits - fractionMostSignificantOneIndex - regimeLength;

            // Attaching the fraction.
            // The casts should be OK because fractionBits will still be testable to decide rounding.
            wholePosit += fractionShiftedLeftBy >= 0
                ? (byte)(fractionBits << fractionShiftedLeftBy)
                : (byte)(fractionBits >> -fractionShiftedLeftBy);

            // Calculating rounding.
            // There are lost fraction bits.
            if (fractionShiftedLeftBy < 0)
            {
                if (32 + fractionShiftedLeftBy >= 0)
                {
                    fractionBits <<= 32 + fractionShiftedLeftBy;
                }
                else
                {
                    fractionBits >>= -(32 + fractionShiftedLeftBy);
                }

                if (fractionBits >= ((uint)1 << (32 - 1)))
                {
                    if (fractionBits == ((uint)1 << (32 - 1)))
                    {
                        wholePosit += (byte)(wholePosit & 1);
                    }
                    else
                    {
                        wholePosit++;
                    }
                }
            }

            return signBit ? GetTwosComplement(wholePosit) : wholePosit;
        }
        // This method is necessary for conversions from posits wiht bigger underlying structures.
        public static byte AssemblePositBitsWithRounding(
            bool signBit,
            int regimeKValue,
            ulong exponentBits,
            ulong fractionBits)
        {
            if (regimeKValue >= Size - 2)
            {
                return signBit ? (byte)(SignBitMask + 1) : MaxValueBitMask;
            }

            if (regimeKValue < -(Size - 2))
            {
                return signBit ? byte.MaxValue : MinPositiveValueBitMask;
            }

            // Calculating the regime.
            var wholePosit = EncodeRegimeBits(regimeKValue);

            // Attaching the exponent.
            var regimeLength = PositHelper.LengthOfRunOfBits(wholePosit, FirstRegimeBitPosition);

            // Will need to be careful with this if >= Size?
            var fractionMostSignificantOneIndex = PositHelper.GetMostSignificantOnePosition(fractionBits) - 1;

            // Hiding the hidden bit as it is always 1.
            fractionBits = PositHelper.SetZero(fractionBits, (ushort)fractionMostSignificantOneIndex);
            var exponentShiftedLeftBy = (sbyte)SizeMinusFixedBits - regimeLength;

            wholePosit += exponentShiftedLeftBy >= 0
                ? (byte)(exponentBits << exponentShiftedLeftBy)
                : (byte)(exponentBits >> -exponentShiftedLeftBy);

            // Calculating rounding.
            // The exponent is shifted to the right, so no fraction bits will fit in the number.
            if (exponentShiftedLeftBy < 0)
            {
                // This places the first exponent bit that won't fit to the Most Significant Position.
                exponentBits <<= Size + exponentShiftedLeftBy;

                if ((byte)exponentBits < SignBitMask)
                {
                    // The first non-fitting exponent bit is zero, so we dont round up.
                    return signBit ? GetTwosComplement(wholePosit) : wholePosit;
                }

                if (((byte)exponentBits == SignBitMask) && (fractionBits == 0))
                {
                    wholePosit += (byte)(wholePosit & 1);
                }
                else
                {
                    // The first non fitting exponent bit is one, and the others are not all 0s, so we round up.
                    wholePosit += 1;
                }

                return signBit ? GetTwosComplement(wholePosit) : wholePosit;
            }

            var fractionShiftedLeftBy = SizeMinusFixedBits - fractionMostSignificantOneIndex - regimeLength;

            // Attaching the fraction.
            // The casts should be OK because fractionBits will still be testable to decide rounding.
            wholePosit += fractionShiftedLeftBy >= 0
                ? (byte)(fractionBits << fractionShiftedLeftBy)
                : (byte)(fractionBits >> -fractionShiftedLeftBy);

            // Calculating rounding.
            // There are lost fraction bits.
            if (fractionShiftedLeftBy < 0)
            {
                if (64 + fractionShiftedLeftBy >= 0)
                {
                    fractionBits <<= 64 + fractionShiftedLeftBy;
                }
                else
                {
                    fractionBits >>= -(64 + fractionShiftedLeftBy);
                }

                if (fractionBits >= ((ulong)1 << (64 - 1)))
                {
                    if (fractionBits == ((ulong)1 << (64 - 1)))
                    {
                        wholePosit += (byte)(wholePosit & 1);
                    }
                    else
                    {
                        wholePosit++;
                    }
                }
            }

            return signBit ? GetTwosComplement(wholePosit) : wholePosit;
        }

        #endregion

        #region Methods to handle parts of the Posit

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public sbyte GetRegimeKValue()
        {
            var bits = IsPositive() ? PositBits : GetTwosComplement(PositBits);
            var lengthOfRunOfBits = PositHelper.LengthOfRunOfBits(bits, FirstRegimeBitPosition);

            return (bits & FirstRegimeBitBitMask) == EmptyBitMask
                ? (sbyte)-lengthOfRunOfBits
                : (sbyte)(lengthOfRunOfBits - 1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public sbyte GetRegimeKValueWithoutSignCheck(byte lengthOfRunOfBits) =>
            (PositBits & FirstRegimeBitBitMask) == EmptyBitMask
                ? (sbyte)-lengthOfRunOfBits
                : (sbyte)(lengthOfRunOfBits - 1);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public short CalculateScaleFactor()
        {
            var regimeKvalue = GetRegimeKValue();

            return (regimeKvalue == -FirstRegimeBitPosition)
                ? (short)0
                : (short)((regimeKvalue * (1 << MaximumExponentSize)) + GetExponentValue());
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public byte ExponentSize()
        {
            var bits = IsPositive() ? PositBits : GetTwosComplement(PositBits);
            var lengthOfRunOfBits = PositHelper.LengthOfRunOfBits(bits, FirstRegimeBitPosition);
            byte result;

            if (lengthOfRunOfBits + 2 <= Size)
            {
                result = Size - (lengthOfRunOfBits + 2) > MaximumExponentSize
                     ? MaximumExponentSize : (byte)(Size - (lengthOfRunOfBits + 2));
            }
            else
            {
                result = (byte)(Size - lengthOfRunOfBits - 1);
            }

            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint GetExponentValue()
        {
            var exponentMask = IsPositive() ? PositBits : GetTwosComplement(PositBits);
            var exponentSize = ExponentSize();

            exponentMask = (byte)((byte)((exponentMask >> (int)FractionSize())
                << (Size - exponentSize))
                >> (Size - MaximumExponentSize));

            return exponentSize == 0 ? (byte)0 : exponentMask;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public byte ExponentSizeWithoutSignCheck()
        {
            var lengthOfRunOfBits = PositHelper.LengthOfRunOfBits(PositBits, FirstRegimeBitPosition);

            return Size - (lengthOfRunOfBits + 2) > MaximumExponentSize
                ? MaximumExponentSize
                : (byte)(Size - (lengthOfRunOfBits + 2));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint GetExponentValueWithoutSignCheck() =>
            (byte)((byte)((PositBits >> (int)FractionSizeWithoutSignCheck())
                << (Size - ExponentSize()))
                >> (Size - MaximumExponentSize));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint GetExponentValueWithoutSignCheck(uint fractionSize) =>
            (byte)((byte)((PositBits >> (int)fractionSize)
                << (Size - ExponentSize()))
                >> (Size - MaximumExponentSize));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint FractionSize()
        {
            var bits = IsPositive() ? PositBits : GetTwosComplement(PositBits);
            var fractionSize = Size - (PositHelper.LengthOfRunOfBits(bits, FirstRegimeBitPosition) + 2 + MaximumExponentSize);

            return fractionSize > 0 ? (uint)fractionSize : 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint FractionSizeWithoutSignCheck()
        {
            var fractionSize = Size - (PositHelper.LengthOfRunOfBits(PositBits, FirstRegimeBitPosition) + 2 + MaximumExponentSize);

            return fractionSize > 0 ? (uint)fractionSize : 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint FractionSizeWithoutSignCheck(byte lengthOfRunOfBits)
        {
            var fractionSize = Size - (lengthOfRunOfBits + 2 + MaximumExponentSize);

            return fractionSize > 0 ? (uint)fractionSize : 0;
        }

        #endregion

        #region Helper methods for operations and conversions

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint Fraction()
        {
            var fractionSize = FractionSize();
            var bits = IsPositive() ? PositBits : GetTwosComplement(PositBits);

            return (byte)((byte)(bits << (int)(Size - fractionSize))
                >> (int)(Size - fractionSize));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public byte FractionWithHiddenBit()
        {
            var fractionSize = FractionSize();
            var bits = IsPositive() ? PositBits : GetTwosComplement(PositBits);
            var result = (byte)((byte)(bits << (int)(Size - fractionSize))
                >> (int)(Size - fractionSize));

            return fractionSize == 0 ? (byte)1 : PositHelper.SetOne(result, (ushort)fractionSize);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public byte FractionWithHiddenBit(uint fractionSize)
        {
            var bits = IsPositive() ? PositBits : GetTwosComplement(PositBits);
            var result = (byte)((byte)(bits << (int)(Size - fractionSize))
                >> (int)(Size - fractionSize));

            return PositHelper.SetOne(result, (ushort)fractionSize);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public byte FractionWithHiddenBitWithoutSignCheck()
        {
            var fractionSizeWithoutSignCheck = FractionSizeWithoutSignCheck();
            var result = (byte)((byte)(PositBits << (int)(Size - fractionSizeWithoutSignCheck))
                >> (int)(Size - fractionSizeWithoutSignCheck));

            return PositHelper.SetOne(result, (ushort)fractionSizeWithoutSignCheck);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public byte FractionWithHiddenBitWithoutSignCheck(uint fractionSize)
        {
            var numberOfNonFractionBits = (int)(Size - fractionSize);
            var result = (byte)((byte)(PositBits << numberOfNonFractionBits)
                >> numberOfNonFractionBits);

            return PositHelper.SetOne(result, (ushort)fractionSize);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static short CalculateScaleFactor(sbyte regimeKValue, uint exponentValue, byte maximumExponentSize) =>
            (short)((regimeKValue * (1 << maximumExponentSize)) + exponentValue);

        /// <summary>Returns the exact product in quire units, including minPos squared.</summary>
        public static Quire MultiplyIntoQuire(Posit8E2 left, Posit8E2 right)
        {
            const ulong topBit = 1UL << 63;
            var result = new Quire((ushort)QuireSize);
            var leftBits = left.PositBits;
            var rightBits = right.PositBits;
            if (leftBits == NaRBitMask || rightBits == NaRBitMask)
            {
                result.Segments[(QuireSize / 64) - 1] = topBit;
                return result;
            }

            if (leftBits == 0 || rightBits == 0) return result;

            var leftNegative = (leftBits & SignBitMask) != 0;
            var rightNegative = (rightBits & SignBitMask) != 0;
            ulong a = leftNegative ? GetTwosComplement(leftBits) : leftBits;
            ulong b = rightNegative ? GetTwosComplement(rightBits) : rightBits;
            var aAligned = a << 57;
            var aRegimeIsPositive = aAligned >= topBit;
            var aRunProbe = aRegimeIsPositive ? ~aAligned : aAligned;
            var aRunLength = 0;
            while (aRunProbe < topBit)
            {
                aRunProbe <<= 1;
                aRunLength++;
            }

            var aRest = aAligned << (aRunLength + 1);
            var aScale = ((aRegimeIsPositive ? aRunLength - 1 : -aRunLength) << 2) +
                (int)(aRest >> 62);
            var aSignificand = (1UL << 6) | ((aRest << 2) >> 58);

            var bAligned = b << 57;
            var bRegimeIsPositive = bAligned >= topBit;
            var bRunProbe = bRegimeIsPositive ? ~bAligned : bAligned;
            var bRunLength = 0;
            while (bRunProbe < topBit)
            {
                bRunProbe <<= 1;
                bRunLength++;
            }

            var bRest = bAligned << (bRunLength + 1);
            var bScale = ((bRegimeIsPositive ? bRunLength - 1 : -bRunLength) << 2) +
                (int)(bRest >> 62);
            var bSignificand = (1UL << 6) | ((bRest << 2) >> 58);

            // Each hidden bit is at Size - 2, so the product fits in 62 bits. Every posit is
            // a multiple of minPos: a right shift (at most 60) discards only padding zeros.
            var product = aSignificand * bSignificand;
            var shift = QuireFractionSize + aScale + bScale - (2 * (Size - 2));
            if (shift < 0)
            {
                product >>= -shift;
                shift = 0;
            }

            var index = shift >> 6;
            var offset = shift & 63;
            result.Segments[index] = product << offset;
            if (offset + (2 * (Size - 1)) > 64)
            {
                result.Segments[index + 1] = product >> (64 - offset);
            }

            return leftNegative != rightNegative ? -result : result;
        }

        #endregion

        #region Bit-level helper methods

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Posit8E2 Abs(Posit8E2 input)
        {
            var signBit = input.PositBits >> (Size - 1);
            var maskOfSignBits = 0 - signBit;

            return new Posit8E2((byte)((input.PositBits ^ maskOfSignBits) + signBit), fromBitMask: true);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte GetTwosComplement(byte bits) =>
            (byte)(~bits + 1);

        #endregion

        #region Algebraic functions

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Posit8E2 Sqrt(Posit8E2 number)
        {
            if ((number.PositBits & SignBitMask) != EmptyBitMask) return new Posit8E2(NaRBitMask, fromBitMask: true);
            if (number.PositBits == EmptyBitMask) return number;

            const uint topBit = 1U << 31;
            uint input = number.PositBits;
            var inputAligned = input << 25;
            var inputRegimeIsPositive = inputAligned >= topBit;
            var inputRunProbe = inputRegimeIsPositive ? ~inputAligned : inputAligned;
            var inputRunLength = 0;
            while (inputRunProbe < topBit)
            {
                inputRunProbe <<= 1;
                inputRunLength++;
            }

            var inputRest = inputAligned << (inputRunLength + 1);
            var inputScale = ((inputRegimeIsPositive ? inputRunLength - 1 : -inputRunLength) << 2) +
                (int)(inputRest >> 30);
            var inputSignificand = (1U << 6) | ((inputRest << 2) >> 26);

            // Absorb the odd scale bit into the significand, placing its binary point after the top pair.
            var scale = inputScale >> 1;
            var pairs = inputSignificand << (24 + (inputScale & 1));
            uint root = 0;
            uint remainder = 0;
            for (var i = 0; i < 5; i++)
            {
                // Each pair quadruples the prefix. After doubling its root, the next square costs 2 * root + 1.
                remainder = (remainder << 2) | (pairs >> 30);
                pairs <<= 2;
                root <<= 1;
                var trial = (root << 1) + 1;
                if (remainder >= trial)
                {
                    remainder -= trial;
                    root++;
                }
            }

            uint magnitude;
            if (scale >= 24)
            {
                magnitude = SignBitMask - 1;
            }
            else
            {
                // The root includes the hidden bit, up to Size - 5 fraction bits and the U1 bit (section 4.1).
                // All input bits were consumed, so a nonzero remainder puts the exact root above this prefix.
                var regimeK = scale >> 2;
                var regime = regimeK >= 0 ? ~(uint.MaxValue >> (regimeK + 1)) : topBit >> -regimeK;
                var regimeLength = regimeK >= 0 ? regimeK + 2 : 1 - regimeK;
                var exponentAndFraction = ((uint)(scale & 3) << 30) |
                    (((root << 27) & (topBit - 1)) >> 1);
                var encoding = regime | (exponentAndFraction >> regimeLength);
                magnitude = encoding >> 25;
                if ((encoding & (1U << 24)) != 0 &&
                    (remainder != 0 || (encoding & ((1U << 24) - 1)) != 0 ||
                    (magnitude & 1) != 0))
                {
                    magnitude++;
                }
            }

            return new Posit8E2((byte)magnitude, fromBitMask: true);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Posit8E2 RSqrt(Posit8E2 number)
        {
            if (number.PositBits == EmptyBitMask || (number.PositBits & SignBitMask) != EmptyBitMask)
            {
                return new Posit8E2(NaRBitMask, fromBitMask: true);
            }

            const uint topBit = 1U << 31;
            uint input = number.PositBits;
            var inputAligned = input << 25;
            var inputRegimeIsPositive = inputAligned >= topBit;
            var inputRunProbe = inputRegimeIsPositive ? ~inputAligned : inputAligned;
            var inputRunLength = 0;
            while (inputRunProbe < topBit)
            {
                inputRunProbe <<= 1;
                inputRunLength++;
            }

            var inputRest = inputAligned << (inputRunLength + 1);
            var inputScale = ((inputRegimeIsPositive ? inputRunLength - 1 : -inputRunLength) << 2) +
                (int)(inputRest >> 30);
            var inputSignificand = (1U << 6) | ((inputRest << 2) >> 26);

            // Normalize 1/x as 2^(2 * scale) times numerator / inputSignificand in [1, 4).
            var scale = -inputScale >> 1;
            var numerator = 1U << (6 + (inputScale & 1));
            if (numerator < inputSignificand)
            {
                numerator <<= 2;
                scale--;
            }

            // Scale both the remainder and trial by the denominator. The first shift restores the full numerator.
            var remainder = numerator >> 2;
            uint scaledRoot = 0;
            uint root = 0;
            for (var i = 0; i < 5; i++)
            {
                remainder <<= 2;
                scaledRoot <<= 1;
                root <<= 1;
                var trial = (scaledRoot << 1) + inputSignificand;
                if (remainder >= trial)
                {
                    remainder -= trial;
                    scaledRoot += inputSignificand;
                    root++;
                }
            }

            uint magnitude;
            if (scale >= 24)
            {
                magnitude = SignBitMask - 1;
            }
            else
            {
                // The root includes the hidden bit, up to Size - 5 fraction bits and the U1 bit (section 4.1).
                // The exact scaled remainder retains every discarded bit of the reciprocal root.
                var regimeK = scale >> 2;
                var regime = regimeK >= 0 ? ~(uint.MaxValue >> (regimeK + 1)) : topBit >> -regimeK;
                var regimeLength = regimeK >= 0 ? regimeK + 2 : 1 - regimeK;
                var exponentAndFraction = ((uint)(scale & 3) << 30) |
                    (((root << 27) & (topBit - 1)) >> 1);
                var encoding = regime | (exponentAndFraction >> regimeLength);
                magnitude = encoding >> 25;
                if ((encoding & (1U << 24)) != 0 &&
                    (remainder != 0 || (encoding & ((1U << 24) - 1)) != 0 ||
                    (magnitude & 1) != 0))
                {
                    magnitude++;
                }
            }

            return new Posit8E2((byte)magnitude, fromBitMask: true);
        }

        #endregion

        /// <summary>Returns 2 raised to the input, rounded once per Posit Standard (2022), sections 4.1 and 5.5.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Posit8E2 Exp2(Posit8E2 input)
        {
            // Each word holds eight certified outputs, lowest input first in the low byte. See PositExp2Reference.
            // Use ranges: equality chains can decompile to a switch, losing the selected word in Hastlayer.
            var block = input.PositBits >> 3;
            ulong word;
            if (block < 8)
            {
                if (block < 4) word = 0x4040404040404040UL;
                else if (block < 5) word = 0x4141414140404040UL;
                else if (block < 6) word = 0x4141414141414141UL;
                else if (block < 7) word = 0x4343434242424242UL;
                else word = 0x4747464545444443UL;
            }
            else if (block < 16)
            {
                if (block < 9) word = 0x4F4D4C4B4A4A4948UL;
                else if (block < 10) word = 0x5D5B5A5855535250UL;
                else if (block < 11) word = 0x6E6C6A6866646260UL;
                else if (block < 12) word = 0x7B7A797876747270UL;
                else if (block < 13) word = 0x7F7F7F7F7F7F7E7CUL;
                else word = 0x7F7F7F7F7F7F7F7FUL;
            }
            else if (block < 24)
            {
                if (block < 17) word = 0x0101010101010180UL;
                else if (block < 19) word = 0x0101010101010101UL;
                else if (block < 20) word = 0x0201010101010101UL;
                else if (block < 21) word = 0x0E0C0A0807060504UL;
                else if (block < 22) word = 0x1E1C1A1816141210UL;
                else if (block < 23) word = 0x2D2B2A2825232220UL;
                else word = 0x3735343332323130UL;
            }
            else
            {
                if (block < 25) word = 0x3B3A3A3A39393838UL;
                else if (block < 26) word = 0x3D3D3D3C3C3C3C3BUL;
                else if (block < 27) word = 0x3F3E3E3E3E3E3E3DUL;
                else if (block < 28) word = 0x3F3F3F3F3F3F3F3FUL;
                else if (block < 29) word = 0x40404040403F3F3FUL;
                else word = 0x4040404040404040UL;
            }

            return new Posit8E2((byte)(word >> ((input.PositBits & 7) << 3)), fromBitMask: true);
        }

        /// <summary>Returns 2 raised to the input minus one, rounded once per Posit Standard (2022), sections 4.1 and 5.5.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Posit8E2 Exp2Minus1(Posit8E2 number)
        {
            if ((number.PositBits & (SignBitMask - 1)) == 0) return number;

            const ulong topBit = 1UL << 63;
            var negative = (number.PositBits & SignBitMask) != EmptyBitMask;
            ulong input = negative ? GetTwosComplement(number.PositBits) : number.PositBits;
            var inputAligned = input << 57;
            var inputRegimeIsPositive = inputAligned >= topBit;
            var inputRunProbe = inputRegimeIsPositive ? ~inputAligned : inputAligned;
            var inputRunLength = 0;
            while (inputRunProbe < topBit)
            {
                inputRunProbe <<= 1;
                inputRunLength++;
            }

            var inputRest = inputAligned << (inputRunLength + 1);
            var inputScale = ((inputRegimeIsPositive ? inputRunLength - 1 : -inputRunLength) << 2) +
                (int)(inputRest >> 62);
            var inputSignificand = (1UL << 6) | ((inputRest << 2) >> 58);

            if (inputScale >= 7)
            {
                return new Posit8E2(negative ? GetTwosComplement(FirstRegimeBitBitMask) : (byte)(SignBitMask - 1), fromBitMask: true);
            }

            // Split |x| into whole + fraction. Below one, retain the input scale outside the series.
            var fraction = inputSignificand << 24;
            var whole = 0;
            var shift = -inputScale;
            if (inputScale >= 0)
            {
                fraction <<= inputScale;
                whole = (int)(fraction >> 30);
                fraction &= (1UL << 30) - 1;
                shift = 0;
            }

            var delta = PositHelper.Exp2Minus1Fraction(fraction, shift > 63 ? 63 : shift, negative);
            // At whole a >= 1, factor 2^a out for positive x only. The common term is 1 - 2^-a.
            // Keep at least one unit of subtraction even beyond bit 63 to approach ties from below.
            var scale = negative ? -shift : whole - shift;
            var distance = whole > 63 ? 63 : whole;
            var unit = 1UL << (63 - distance);
            var result = (topBit - unit) + (negative ? delta >> distance : delta);
            if (result < topBit)
            {
                result <<= 1;
                scale--;
            }

            ulong magnitude;
            if (scale >= 24)
            {
                magnitude = SignBitMask - 1;
            }
            else if (scale < -24)
            {
                magnitude = 1;
            }
            else
            {
                // Nonintegral inputs cannot tie. Ticket 19 certifies the decision after subtraction.
                var regimeK = scale >> 2;
                var regime = regimeK >= 0 ? ~(ulong.MaxValue >> (regimeK + 1)) : topBit >> -regimeK;
                var regimeLength = regimeK >= 0 ? regimeK + 2 : 1 - regimeK;
                var exponentAndFraction = ((ulong)(scale & 3) << 62) |
                    (((result) & (topBit - 1)) >> 1);
                var encoding = regime | (exponentAndFraction >> regimeLength);
                magnitude = encoding >> 57;
                if ((encoding & (1UL << 56)) != 0 &&
                    (fraction != 0 || (encoding & ((1UL << 56) - 1)) != 0 ||
                    (magnitude & 1) != 0))
                {
                    magnitude++;
                }
            }

            var resultBits = (byte)magnitude;
            return new Posit8E2(negative ? GetTwosComplement(resultBits) : resultBits, fromBitMask: true);
        }

        /// <summary>Returns e raised to the input, rounded once per Posit Standard (2022), sections 4.1 and 5.5.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Posit8E2 Exp(Posit8E2 number)
        {
            if (number.PositBits == NaRBitMask) return number;
            if (number.PositBits == EmptyBitMask) return new Posit8E2(FirstRegimeBitBitMask, fromBitMask: true);

            const ulong topBit = 1UL << 63;
            var negative = (number.PositBits & SignBitMask) != EmptyBitMask;
            ulong input = negative ? GetTwosComplement(number.PositBits) : number.PositBits;
            var inputAligned = input << 57;
            var inputRegimeIsPositive = inputAligned >= topBit;
            var inputRunProbe = inputRegimeIsPositive ? ~inputAligned : inputAligned;
            var inputRunLength = 0;
            while (inputRunProbe < topBit)
            {
                inputRunProbe <<= 1;
                inputRunLength++;
            }

            var inputRest = inputAligned << (inputRunLength + 1);
            var inputScale = ((inputRegimeIsPositive ? inputRunLength - 1 : -inputRunLength) << 2) +
                (int)(inputRest >> 62);
            var inputSignificand = (1UL << 6) | ((inputRest << 2) >> 58);

            if (inputScale < -30) return new Posit8E2(FirstRegimeBitBitMask, fromBitMask: true);
            if (inputScale >= 7) return new Posit8E2((byte)(negative ? 1 : SignBitMask - 1), fromBitMask: true);

            // Multiply the Q30 significand by floor(2^63 / ln(2)). Keep the full 95-bit product.
            var m = inputSignificand << 24;
            var low = m * (PositHelper.Log2E & uint.MaxValue);
            var high = (m * (PositHelper.Log2E >> 32)) + (low >> 32);
            var scale = 0;
            ulong fraction;
            // The binary point is 61 - inputScale bits from the bottom of high.
            if (inputScale < -2)
            {
                fraction = high >> (-3 - inputScale);
            }
            else
            {
                scale = (int)(high >> (61 - inputScale));
                fraction = (high << (3 + inputScale)) | ((low & uint.MaxValue) >> (29 - inputScale));
            }

            if (negative)
            {
                scale = -1 - scale;
                fraction = ~fraction;
            }

            // Compensate the downward root/product truncations by 2^-58 relatively (ticket 20).
            var power = PositHelper.Exp2Fraction(fraction);
            power += power >> 58;

            ulong magnitude;
            if (scale >= 24)
            {
                magnitude = SignBitMask - 1;
            }
            else if (scale < -24)
            {
                magnitude = 1;
            }
            else
            {
                // Nonzero dyadic inputs cannot tie. Ticket 20 certifies the decision including base conversion.
                var regimeK = scale >> 2;
                var regime = regimeK >= 0 ? ~(ulong.MaxValue >> (regimeK + 1)) : topBit >> -regimeK;
                var regimeLength = regimeK >= 0 ? regimeK + 2 : 1 - regimeK;
                var exponentAndFraction = ((ulong)(scale & 3) << 62) |
                    (((power) & (topBit - 1)) >> 1);
                var encoding = regime | (exponentAndFraction >> regimeLength);
                magnitude = encoding >> 57;
                if ((encoding & (1UL << 56)) != 0 &&
                    (fraction != 0 || (encoding & ((1UL << 56) - 1)) != 0 ||
                    (magnitude & 1) != 0))
                {
                    magnitude++;
                }
            }

            return new Posit8E2((byte)magnitude, fromBitMask: true);
        }

        /// <summary>Returns 10 raised to the input, rounded once per Posit Standard (2022), sections 4.1 and 5.5.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Posit8E2 Exp10(Posit8E2 number)
        {
            if (number.PositBits == NaRBitMask) return number;
            if (number.PositBits == EmptyBitMask) return new Posit8E2(FirstRegimeBitBitMask, fromBitMask: true);

            const ulong topBit = 1UL << 63;
            var negative = (number.PositBits & SignBitMask) != EmptyBitMask;
            ulong input = negative ? GetTwosComplement(number.PositBits) : number.PositBits;
            var inputAligned = input << 57;
            var inputRegimeIsPositive = inputAligned >= topBit;
            var inputRunProbe = inputRegimeIsPositive ? ~inputAligned : inputAligned;
            var inputRunLength = 0;
            while (inputRunProbe < topBit)
            {
                inputRunProbe <<= 1;
                inputRunLength++;
            }

            var inputRest = inputAligned << (inputRunLength + 1);
            var inputScale = ((inputRegimeIsPositive ? inputRunLength - 1 : -inputRunLength) << 2) +
                (int)(inputRest >> 62);
            var inputSignificand = (1UL << 6) | ((inputRest << 2) >> 58);

            if (inputScale < -31) return new Posit8E2(FirstRegimeBitBitMask, fromBitMask: true);
            if (inputScale >= 6) return new Posit8E2((byte)(negative ? 1 : SignBitMask - 1), fromBitMask: true);

            // Multiply the Q31 significand by Q62 log2(10), retaining Q61 before applying the input scale.
            var m = inputSignificand << 25;
            var product = (m * (PositHelper.Log2Ten >> 32)) + ((m * (PositHelper.Log2Ten & uint.MaxValue)) >> 32);
            if (inputScale < 0)
            {
                product >>= -inputScale;
                inputScale = 0;
            }

            var scale = (int)(product >> (61 - inputScale));
            var fraction = product << (3 + inputScale);
            if (negative)
            {
                // Complement both parts: negate with one extra 2^-64 of downward error, without a carry.
                scale = ~scale;
                fraction = ~fraction;
            }

            var power = PositHelper.Exp2Fraction(fraction);

            ulong magnitude;
            if (scale >= 24)
            {
                magnitude = SignBitMask - 1;
            }
            else if (scale < -24)
            {
                magnitude = 1;
            }
            else
            {
                // Keep bits lost when shifting the fraction past the exponent and regime (ticket 22).
                var regimeK = scale >> 2;
                var regime = regimeK >= 0 ? ~(ulong.MaxValue >> (regimeK + 1)) : topBit >> -regimeK;
                var regimeLength = regimeK >= 0 ? regimeK + 2 : 1 - regimeK;
                var exponentAndFraction = ((ulong)(scale & 3) << 62) |
                    (((power) & (topBit - 1)) >> 1);
                var encoding = regime | (exponentAndFraction >> regimeLength);
                magnitude = encoding >> 57;
                if ((encoding & (1UL << 56)) != 0 &&
                    ((power << (63 - regimeLength)) != 0 || (encoding & ((1UL << 56) - 1)) != 0 ||
                    (magnitude & 1) != 0))
                {
                    magnitude++;
                }
            }

            return new Posit8E2((byte)magnitude, fromBitMask: true);
        }

        /// <summary>Returns the binary logarithm rounded once, or NaR for NaR and nonpositive inputs.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Posit8E2 Log2(Posit8E2 number)
        {
            ulong input = number.PositBits;
            if (input == 0 || input >= SignBitMask) return new Posit8E2(NaRBitMask, fromBitMask: true);
            if (input == FirstRegimeBitBitMask) return new Posit8E2(EmptyBitMask, fromBitMask: true);

            const ulong topBit = 1UL << 63;
            var inputAligned = input << 57;
            var inputRegimeIsPositive = inputAligned >= topBit;
            var inputRunProbe = inputRegimeIsPositive ? ~inputAligned : inputAligned;
            var inputRunLength = 0;
            while (inputRunProbe < topBit)
            {
                inputRunProbe <<= 1;
                inputRunLength++;
            }

            var inputRest = inputAligned << (inputRunLength + 1);
            var inputScale = ((inputRegimeIsPositive ? inputRunLength - 1 : -inputRunLength) << 2) +
                (int)(inputRest >> 62);
            var inputSignificand = (1UL << 6) | ((inputRest << 2) >> 58);

            var fraction = PositHelper.Log2Fraction(inputSignificand << 57);
            var negative = inputScale < 0;
            // Subtract before dropping low bits near one. Q57 holds both 120 and the finest U1.
            var whole = negative ? -inputScale : inputScale;
            if (negative && fraction != 0)
            {
                whole--;
                fraction = topBit - fraction;
            }

            var result = ((ulong)whole << 57) | (fraction >> 6);
            var scale = 6;
            while (result < topBit)
            {
                result <<= 1;
                scale--;
            }

            ulong magnitude;
            if (scale >= 24)
            {
                magnitude = SignBitMask - 1;
            }
            else
            {
                // Only powers of two have rational logarithms. Keep exact ties (posit8 exponents +/-18).
                var regimeK = scale >> 2;
                var regime = regimeK >= 0 ? ~(ulong.MaxValue >> (regimeK + 1)) : topBit >> -regimeK;
                var regimeLength = regimeK >= 0 ? regimeK + 2 : 1 - regimeK;
                var exponentAndFraction = ((ulong)(scale & 3) << 62) |
                    (((result) & (topBit - 1)) >> 1);
                var encoding = regime | (exponentAndFraction >> regimeLength);
                magnitude = encoding >> 57;
                if ((encoding & (1UL << 56)) != 0 &&
                    (fraction != 0 || (encoding & ((1UL << 56) - 1)) != 0 ||
                    (magnitude & 1) != 0))
                {
                    magnitude++;
                }
            }

            var resultBits = (byte)magnitude;
            return new Posit8E2(negative ? GetTwosComplement(resultBits) : resultBits, fromBitMask: true);
        }

        #region Fused operations

        /// <summary>Returns the exact product of three factors rounded once (Posit Standard 2022, section 5.7).</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Posit8E2 FMM(Posit8E2 a, Posit8E2 b, Posit8E2 c)
        {
            var leftBits = a.PositBits;
            var rightBits = b.PositBits;
            var thirdBits = c.PositBits;
            if (leftBits == NaRBitMask || rightBits == NaRBitMask || thirdBits == NaRBitMask)
                return new Posit8E2(NaRBitMask, fromBitMask: true);
            if (leftBits == EmptyBitMask || rightBits == EmptyBitMask || thirdBits == EmptyBitMask)
                return new Posit8E2(EmptyBitMask, fromBitMask: true);

            const uint topBit = 1U << 31;
            var leftIsNegative = (leftBits & SignBitMask) != EmptyBitMask;
            var rightIsNegative = (rightBits & SignBitMask) != EmptyBitMask;
            uint left = leftIsNegative ? GetTwosComplement(leftBits) : leftBits;
            uint right = rightIsNegative ? GetTwosComplement(rightBits) : rightBits;
            var thirdIsNegative = (thirdBits & SignBitMask) != EmptyBitMask;
            uint third = thirdIsNegative ? GetTwosComplement(thirdBits) : thirdBits;

            var leftAligned = left << 25;
            var leftRegimeIsPositive = leftAligned >= topBit;
            var leftRunProbe = leftRegimeIsPositive ? ~leftAligned : leftAligned;
            var leftRunLength = 0;
            while (leftRunProbe < topBit)
            {
                leftRunProbe <<= 1;
                leftRunLength++;
            }

            var leftRest = leftAligned << (leftRunLength + 1);
            var leftScale = ((leftRegimeIsPositive ? leftRunLength - 1 : -leftRunLength) << 2) +
                (int)(leftRest >> 30);
            var leftSignificand = (1U << 6) | ((leftRest << 2) >> 26);

            var rightAligned = right << 25;
            var rightRegimeIsPositive = rightAligned >= topBit;
            var rightRunProbe = rightRegimeIsPositive ? ~rightAligned : rightAligned;
            var rightRunLength = 0;
            while (rightRunProbe < topBit)
            {
                rightRunProbe <<= 1;
                rightRunLength++;
            }

            var rightRest = rightAligned << (rightRunLength + 1);
            var rightScale = ((rightRegimeIsPositive ? rightRunLength - 1 : -rightRunLength) << 2) +
                (int)(rightRest >> 30);
            var rightSignificand = (1U << 6) | ((rightRest << 2) >> 26);

            var thirdAligned = third << 25;
            var thirdRegimeIsPositive = thirdAligned >= topBit;
            var thirdRunProbe = thirdRegimeIsPositive ? ~thirdAligned : thirdAligned;
            var thirdRunLength = 0;
            while (thirdRunProbe < topBit)
            {
                thirdRunProbe <<= 1;
                thirdRunLength++;
            }

            var thirdRest = thirdAligned << (thirdRunLength + 1);
            var thirdScale = ((thirdRegimeIsPositive ? thirdRunLength - 1 : -thirdRunLength) << 2) +
                (int)(thirdRest >> 30);
            var thirdSignificand = (1U << 6) | ((thirdRest << 2) >> 26);

            // E2 has at most Size - 5 fraction bits, so each decoded significand ends in three zeros.
            var pair = (leftSignificand >> 3) * (rightSignificand >> 3);
            var factor = thirdSignificand >> 3;
            var product = pair * factor;

            // Three normalized factors give [1, 8), so the leading bit advances by 0, 1 or 2.
            var carry = (int)(product >> 10);
            if (carry > 2) carry = 2;
            var scale = leftScale + rightScale + thirdScale + carry;
            var significand = product << (22 - carry);

            uint magnitude;
            if (scale >= 24)
            {
                magnitude = SignBitMask - 1;
            }
            else if (scale < -24)
            {
                magnitude = 1;
            }
            else
            {
                // The entire product fits even after the regime shift.
                var regimeK = scale >> 2;
                var regime = regimeK >= 0 ? ~(uint.MaxValue >> (regimeK + 1)) : topBit >> -regimeK;
                var regimeLength = regimeK >= 0 ? regimeK + 2 : 1 - regimeK;
                var exponentAndFraction = ((uint)(scale & 3) << 30) |
                    (((significand) & (topBit - 1)) >> 1);
                var encoding = regime | (exponentAndFraction >> regimeLength);
                magnitude = encoding >> 25;
                if ((encoding & (1U << 24)) != 0 &&
                    ((encoding & ((1U << 24) - 1)) != 0 || (magnitude & 1) != 0))
                {
                    magnitude++;
                }
            }

            var resultBits = (byte)magnitude;
            if ((leftIsNegative != rightIsNegative) != thirdIsNegative) resultBits = GetTwosComplement(resultBits);
            return new Posit8E2(resultBits, fromBitMask: true);
        }

        /// <summary>Returns accumulator + left * right exactly, or NaR on overflow or any NaR input.</summary>
        public static Quire QuireMultiplyAdd(Quire accumulator, Posit8E2 left, Posit8E2 right) =>
            accumulator + MultiplyIntoQuire(left, right);

        /// <summary>Returns accumulator - left * right exactly, or NaR on overflow or any NaR input.</summary>
        public static Quire QuireMultiplySubtract(Quire accumulator, Posit8E2 left, Posit8E2 right) =>
            accumulator - MultiplyIntoQuire(left, right);

        public static Posit8E2 FusedSum(Posit8E2[] posits) =>
            new Posit8E2(FusedSum(posits, new Quire((ushort)QuireSize)));

        public static Quire FusedSum(Posit8E2[] posits, Quire startingValue)
        {
            // Even an empty chunk must validate the width and return independent storage.
            if (posits.Length == 0) return startingValue + new Quire((ushort)QuireSize);

            // Hastlayer writes class parameters back to callers. Start with an independent result.
            var sum = startingValue + (Quire)posits[0];
            for (var i = 1; i < posits.Length; i++) sum += (Quire)posits[i];
            return sum;
        }

        public static Posit8E2 FusedDotProduct(Posit8E2[] positArray1, Posit8E2[] positArray2)
        {
            if (positArray1.Length != positArray2.Length) return new Posit8E2(NaRBitMask, fromBitMask: true);

            var sum = new Quire((ushort)QuireSize);
            for (var i = 0; i < positArray1.Length; i++)
            {
                sum = QuireMultiplyAdd(sum, positArray1[i], positArray2[i]);
            }

            return new Posit8E2(sum);
        }

        public static Posit8E2 FusedMultiplyAdd(Posit8E2 a, Posit8E2 b, Posit8E2 c) =>
            new Posit8E2(QuireMultiplyAdd((Quire)c, a, b));

        public static Posit8E2 FusedAddMultiply(Posit8E2 a, Posit8E2 b, Posit8E2 c) =>
            new Posit8E2(QuireMultiplyAdd(MultiplyIntoQuire(a, c), b, c));

        public static Posit8E2 FusedMultiplyMultiplySubtract(Posit8E2 a, Posit8E2 b, Posit8E2 c, Posit8E2 d) =>
            new Posit8E2(QuireMultiplySubtract(MultiplyIntoQuire(a, b), c, d));
        #endregion

        #region Arithmetic Operators

        public static Posit8E2 operator +(Posit8E2 left, Posit8E2 right) =>
            new Posit8E2(AddBits(left.PositBits, right.PositBits), fromBitMask: true);

        // Adds the exact signed operands, then rounds once as sections 4.1 and 5.4 of the Posit Standard (2022) require.
        // Significands keep the hidden bit at bit Size - 2, so only operands whose scales differ by more than three lose
        // bits to alignment. Their sum then exceeds half the larger operand, putting the lost bits below every (Size + 1)-bit
        // rounding boundary near the sum, so keeping their OR as a sticky bit preserves the correctly rounded result.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static byte AddBits(byte leftBits, byte rightBits)
        {
            if (leftBits == NaNBitMask || rightBits == NaNBitMask) return NaNBitMask;
            if (leftBits == EmptyBitMask) return rightBits;
            if (rightBits == EmptyBitMask) return leftBits;

            const uint topBit = 1U << 31;
            var leftIsNegative = (leftBits & SignBitMask) != EmptyBitMask;
            var rightIsNegative = (rightBits & SignBitMask) != EmptyBitMask;
            uint left = leftIsNegative ? GetTwosComplement(leftBits) : leftBits;
            uint right = rightIsNegative ? GetTwosComplement(rightBits) : rightBits;
            var resultIsNegative = leftIsNegative;
            if (left < right)
            {
                var smallerMagnitude = left;
                left = right;
                right = smallerMagnitude;
                resultIsNegative = rightIsNegative;
            }

            // Decode both magnitudes from their top-aligned regime; truncated exponent and fraction bits read as 0.
            var leftAligned = left << 25;
            var leftRegimeIsPositive = leftAligned >= topBit;
            var leftRunProbe = leftRegimeIsPositive ? ~leftAligned : leftAligned;
            var leftRunLength = 0;
            while (leftRunProbe < topBit)
            {
                leftRunProbe <<= 1;
                leftRunLength++;
            }

            var leftRest = leftAligned << (leftRunLength + 1);
            var leftScale = ((leftRegimeIsPositive ? leftRunLength - 1 : -leftRunLength) << 2) +
                (int)(leftRest >> 30);
            var leftSignificand = (1U << 6) | ((leftRest << 2) >> 26);

            var rightAligned = right << 25;
            var rightRegimeIsPositive = rightAligned >= topBit;
            var rightRunProbe = rightRegimeIsPositive ? ~rightAligned : rightAligned;
            var rightRunLength = 0;
            while (rightRunProbe < topBit)
            {
                rightRunProbe <<= 1;
                rightRunLength++;
            }

            var rightRest = rightAligned << (rightRunLength + 1);
            var rightScale = ((rightRegimeIsPositive ? rightRunLength - 1 : -rightRunLength) << 2) +
                (int)(rightRest >> 30);
            var rightSignificand = (1U << 6) | ((rightRest << 2) >> 26);

            var scaleDifference = leftScale - rightScale;
            uint alignedRight = 1;
            if (scaleDifference < 7)
            {
                alignedRight = rightSignificand >> scaleDifference;
                if ((alignedRight << scaleDifference) != rightSignificand) alignedRight |= 1;
            }

            var sum = leftIsNegative == rightIsNegative
                ? leftSignificand + alignedRight
                : leftSignificand - alignedRight;
            if (sum == 0) return EmptyBitMask;

            var mostSignificantBit = 7;
            while ((sum >> mostSignificantBit) == 0) mostSignificantBit--;

            var scale = leftScale + mostSignificantBit - 6;
            uint magnitude;
            if (scale >= 24)
            {
                magnitude = SignBitMask - 1;
            }
            else
            {
                // Every posit value is a multiple of minPos, so a nonzero sum never needs the minPos clamp. Lay out the
                // unbounded encoding from the top bit and round it to nearest, ties to an even encoding: since encodings
                // are ordered like values, this is the section 4.1 comparison with the U1 boundary.
                var regimeK = scale >> 2;
                var regime = regimeK >= 0 ? ~(uint.MaxValue >> (regimeK + 1)) : topBit >> -regimeK;
                var regimeLength = regimeK >= 0 ? regimeK + 2 : 1 - regimeK;
                var exponentAndFraction = ((uint)(scale & 3) << 30) |
                    (((sum << (31 - mostSignificantBit)) & (topBit - 1)) >> 1);
                var encoding = regime | (exponentAndFraction >> regimeLength);
                magnitude = encoding >> 25;
                if ((encoding & (1U << 24)) != 0 &&
                    ((encoding & ((1U << 24) - 1)) != 0 || (magnitude & 1) != 0))
                {
                    magnitude++;
                }
            }

            var resultBits = (byte)magnitude;
            return resultIsNegative ? GetTwosComplement(resultBits) : resultBits;
        }

        public static Posit8E2 operator +(Posit8E2 left, int right) => left + new Posit8E2(right);

        public static Posit8E2 operator -(Posit8E2 left, Posit8E2 right) => left + -right;

        public static Posit8E2 operator -(Posit8E2 left, int right) => left - new Posit8E2(right);

        public static Posit8E2 operator -(Posit8E2 x) =>
            x.IsNaN() || x.IsZero()
                ? new Posit8E2(x.PositBits, fromBitMask: true)
                : new Posit8E2(GetTwosComplement(x.PositBits), fromBitMask: true);

        public static bool operator ==(Posit8E2 left, Posit8E2 right) => left.PositBits == right.PositBits;

        public static bool operator >(Posit8E2 left, Posit8E2 right) => left.CompareTo(right) > 0;

        public static bool operator <(Posit8E2 left, Posit8E2 right) => left.CompareTo(right) < 0;

        public static bool operator !=(Posit8E2 left, Posit8E2 right) => !(left == right);

        public static bool operator <=(Posit8E2 left, Posit8E2 right) => left.CompareTo(right) <= 0;

        public static bool operator >=(Posit8E2 left, Posit8E2 right) => left.CompareTo(right) >= 0;

        public static Posit8E2 operator *(Posit8E2 left, int right) => left * new Posit8E2(right);

        public static Posit8E2 operator *(Posit8E2 left, Posit8E2 right) =>
            new Posit8E2(MultiplyBits(left.PositBits, right.PositBits), fromBitMask: true);

        // Multiplies the exact operands, then rounds once as sections 4.1 and 5.4 of the Posit Standard (2022) require.
        // The decoded significands have Size - 1 bits, so their product is exact in the word. No sticky bit is needed:
        // with rl1, rl2 and rl the operand and result regime lengths, rl <= rl1 + rl2 - 1, and operand i has
        // Size - 3 - rli fraction bits if that is positive. An operand without fraction bits gives no carry.
        // An unclamped rl is at most Size - 1, so rl plus the product's fraction bits is at most 10 of 30 bits:
        // the shift behind the regime drops no bit.
        // A NaR operand wins over zero. Both checks must come first: the regime scans below never end for them.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static byte MultiplyBits(byte leftBits, byte rightBits)
        {
            if (leftBits == NaNBitMask || rightBits == NaNBitMask) return NaNBitMask;
            if (leftBits == EmptyBitMask || rightBits == EmptyBitMask) return EmptyBitMask;

            const uint topBit = 1U << 31;
            var leftIsNegative = (leftBits & SignBitMask) != EmptyBitMask;
            var rightIsNegative = (rightBits & SignBitMask) != EmptyBitMask;
            uint left = leftIsNegative ? GetTwosComplement(leftBits) : leftBits;
            uint right = rightIsNegative ? GetTwosComplement(rightBits) : rightBits;

            // Decode both magnitudes from their top-aligned regime; truncated exponent and fraction bits read as 0.
            var leftAligned = left << 25;
            var leftRegimeIsPositive = leftAligned >= topBit;
            var leftRunProbe = leftRegimeIsPositive ? ~leftAligned : leftAligned;
            var leftRunLength = 0;
            while (leftRunProbe < topBit)
            {
                leftRunProbe <<= 1;
                leftRunLength++;
            }

            var leftRest = leftAligned << (leftRunLength + 1);
            var leftScale = ((leftRegimeIsPositive ? leftRunLength - 1 : -leftRunLength) << 2) +
                (int)(leftRest >> 30);
            var leftSignificand = (1U << 6) | ((leftRest << 2) >> 26);

            var rightAligned = right << 25;
            var rightRegimeIsPositive = rightAligned >= topBit;
            var rightRunProbe = rightRegimeIsPositive ? ~rightAligned : rightAligned;
            var rightRunLength = 0;
            while (rightRunProbe < topBit)
            {
                rightRunProbe <<= 1;
                rightRunLength++;
            }

            var rightRest = rightAligned << (rightRunLength + 1);
            var rightScale = ((rightRegimeIsPositive ? rightRunLength - 1 : -rightRunLength) << 2) +
                (int)(rightRest >> 30);
            var rightSignificand = (1U << 6) | ((rightRest << 2) >> 26);

            // Both significands are in [2^6, 2^7), so the product has its hidden bit at bit 12 or 13; carry tells which.
            var product = leftSignificand * rightSignificand;
            var carry = (int)(product >> 13);
            var scale = leftScale + rightScale + carry;

            uint magnitude;
            if (scale >= 24)
            {
                magnitude = SignBitMask - 1;
            }
            else if (scale < -24)
            {
                magnitude = 1;
            }
            else
            {
                // Lay out the unbounded encoding from the top bit and round it to nearest, ties to an even encoding: since
                // encodings are ordered like values, this is the section 4.1 comparison with the U1 boundary.
                var regimeK = scale >> 2;
                var regime = regimeK >= 0 ? ~(uint.MaxValue >> (regimeK + 1)) : topBit >> -regimeK;
                var regimeLength = regimeK >= 0 ? regimeK + 2 : 1 - regimeK;
                var exponentAndFraction = ((uint)(scale & 3) << 30) |
                    (((product << (19 - carry)) & (topBit - 1)) >> 1);
                var encoding = regime | (exponentAndFraction >> regimeLength);
                magnitude = encoding >> 25;
                if ((encoding & (1U << 24)) != 0 &&
                    ((encoding & ((1U << 24) - 1)) != 0 || (magnitude & 1) != 0))
                {
                    magnitude++;
                }
            }

            var resultBits = (byte)magnitude;
            return leftIsNegative != rightIsNegative ? GetTwosComplement(resultBits) : resultBits;
        }

        public static Posit8E2 operator /(Posit8E2 left, int right) => left / new Posit8E2(right);

        public static Posit8E2 operator /(Posit8E2 left, Posit8E2 right) =>
            new Posit8E2(DivideBits(left.PositBits, right.PositBits), fromBitMask: true);

        // Divides the exact operands, then rounds once as sections 4.1 and 5.4 of the Posit Standard (2022) require. One
        // bounded integer division yields the hidden bit, every fraction bit a result can store and the (Size + 1)-bit
        // rounding boundary bit. The exact quotient lies less than one quotient unit above the truncated one, so the
        // remainder only decides whether a quotient on that boundary is exact; nonterminating quotients never tie.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static byte DivideBits(byte leftBits, byte rightBits)
        {
            if (leftBits == NaNBitMask || rightBits == NaNBitMask || rightBits == EmptyBitMask) return NaNBitMask;
            if (leftBits == EmptyBitMask) return EmptyBitMask;

            const uint topBit = 1U << 31;
            var leftIsNegative = (leftBits & SignBitMask) != EmptyBitMask;
            var rightIsNegative = (rightBits & SignBitMask) != EmptyBitMask;
            uint left = leftIsNegative ? GetTwosComplement(leftBits) : leftBits;
            uint right = rightIsNegative ? GetTwosComplement(rightBits) : rightBits;

            // Decode both magnitudes from their top-aligned regime; truncated exponent and fraction bits read as 0.
            var leftAligned = left << 25;
            var leftRegimeIsPositive = leftAligned >= topBit;
            var leftRunProbe = leftRegimeIsPositive ? ~leftAligned : leftAligned;
            var leftRunLength = 0;
            while (leftRunProbe < topBit)
            {
                leftRunProbe <<= 1;
                leftRunLength++;
            }

            var leftRest = leftAligned << (leftRunLength + 1);
            var leftScale = ((leftRegimeIsPositive ? leftRunLength - 1 : -leftRunLength) << 2) +
                (int)(leftRest >> 30);
            var leftSignificand = (1U << 6) | ((leftRest << 2) >> 26);

            var rightAligned = right << 25;
            var rightRegimeIsPositive = rightAligned >= topBit;
            var rightRunProbe = rightRegimeIsPositive ? ~rightAligned : rightAligned;
            var rightRunLength = 0;
            while (rightRunProbe < topBit)
            {
                rightRunProbe <<= 1;
                rightRunLength++;
            }

            var rightRest = rightAligned << (rightRunLength + 1);
            var rightScale = ((rightRegimeIsPositive ? rightRunLength - 1 : -rightRunLength) << 2) +
                (int)(rightRest >> 30);
            var rightSignificand = (1U << 6) | ((rightRest << 2) >> 26);

            // The significand ratio is in (1/2, 2), so the quotient has its hidden bit at bit Size - 3 or Size - 4. The
            // appended zero bit of the latter case is below the rounding boundary bit, just as the remainder is.
            var dividend = leftSignificand << 5;
            var quotient = dividend / rightSignificand;
            var isInexact = quotient * rightSignificand != dividend;
            var scale = leftScale - rightScale;
            if (quotient < (1U << 5))
            {
                quotient <<= 1;
                scale--;
            }

            uint magnitude;
            if (scale >= 24)
            {
                magnitude = SignBitMask - 1;
            }
            else if (scale < -24)
            {
                magnitude = 1;
            }
            else
            {
                // Lay out the unbounded encoding from the top bit and round it to nearest, ties to an even encoding: since
                // encodings are ordered like values, this is the section 4.1 comparison with the U1 boundary.
                var regimeK = scale >> 2;
                var regime = regimeK >= 0 ? ~(uint.MaxValue >> (regimeK + 1)) : topBit >> -regimeK;
                var regimeLength = regimeK >= 0 ? regimeK + 2 : 1 - regimeK;
                var exponentAndFraction = ((uint)(scale & 3) << 30) |
                    (((quotient << 26) & (topBit - 1)) >> 1);
                var encoding = regime | (exponentAndFraction >> regimeLength);
                magnitude = encoding >> 25;
                if ((encoding & (1U << 24)) != 0 &&
                    (isInexact || (encoding & ((1U << 24) - 1)) != 0 ||
                    (magnitude & 1) != 0))
                {
                    magnitude++;
                }
            }

            var resultBits = (byte)magnitude;
            return leftIsNegative != rightIsNegative ? GetTwosComplement(resultBits) : resultBits;
        }

        #endregion

        #region Conversion Operators

        /// <summary>Converts exactly to the matching quire, preserving zero and NaR.</summary>
        public static explicit operator Quire(Posit8E2 x)
        {
            var bits = x.PositBits;
            const ulong topBit = 1UL << 63;
            var result = new Quire((ushort)QuireSize);
            if ((bits & (SignBitMask - 1)) == 0)
            {
                if (bits == NaRBitMask) result.Segments[(QuireSize / 64) - 1] = topBit;
            }
            else
            {
                var negative = (bits & SignBitMask) != 0;
                ulong value = negative ? GetTwosComplement(bits) : bits;
                var valueAligned = value << 57;
                var valueRegimeIsPositive = valueAligned >= topBit;
                var valueRunProbe = valueRegimeIsPositive ? ~valueAligned : valueAligned;
                var valueRunLength = 0;
                while (valueRunProbe < topBit)
                {
                    valueRunProbe <<= 1;
                    valueRunLength++;
                }

                var valueRest = valueAligned << (valueRunLength + 1);
                var valueScale = ((valueRegimeIsPositive ? valueRunLength - 1 : -valueRunLength) << 2) +
                    (int)(valueRest >> 62);
                var valueSignificand = (1UL << 6) | ((valueRest << 2) >> 58);

                // Move the hidden bit from Size - 2 to QuireFractionSize + valueScale. The entire
                // significand fits in at most two limbs, with room to spare at both ends (section 3.4).
                var shift = QuireFractionSize + valueScale - (Size - 2);
                var index = shift >> 6;
                var offset = shift & 63;
                result.Segments[index] = valueSignificand << offset;
                if (offset + Size - 1 > 64)
                {
                    result.Segments[index + 1] = valueSignificand >> (64 - offset);
                }

                if (negative)
                {
                    var carry = true;
                    for (var i = index; i < QuireSize / 64; i++)
                    {
                        var limb = result.Segments[i];
                        result.Segments[i] = carry ? 0UL - limb : ~limb;
                        carry = carry && limb == 0;
                    }
                }
            }

            return result;
        }

        /// <summary>Adds the posit exactly to a matching quire without modifying it.</summary>
        public static Quire operator +(Quire left, Posit8E2 right) => left + (Quire)right;

        /// <summary>Subtracts the posit exactly from a matching quire without modifying it.</summary>
        public static Quire operator -(Quire left, Posit8E2 right) => left - (Quire)right;

        #endregion

        #region Conversions to other Posit environments

        public static explicit operator Posit8E0(Posit8E2 x)
        {
            if (x.IsNaN()) return new Posit8E0(Posit8E0.NaNBitMask, fromBitMask: true);
            if (x.IsZero()) return new Posit8E0(0, fromBitMask: true);

            return new Posit8E0(!x.IsPositive(), x.CalculateScaleFactor(), x.FractionWithHiddenBit());
        }

        public static explicit operator Posit8E1(Posit8E2 x)
        {
            if (x.IsNaN()) return new Posit8E1(Posit8E1.NaNBitMask, fromBitMask: true);
            if (x.IsZero()) return new Posit8E1(0, fromBitMask: true);

            return new Posit8E1(!x.IsPositive(), x.CalculateScaleFactor(), x.FractionWithHiddenBit());
        }

        public static explicit operator Posit8E3(Posit8E2 x)
        {
            if (x.IsNaN()) return new Posit8E3(Posit8E3.NaNBitMask, fromBitMask: true);
            if (x.IsZero()) return new Posit8E3(0, fromBitMask: true);

            return new Posit8E3(!x.IsPositive(), x.CalculateScaleFactor(), x.FractionWithHiddenBit());
        }

        public static explicit operator Posit8E4(Posit8E2 x)
        {
            if (x.IsNaN()) return new Posit8E4(Posit8E4.NaNBitMask, fromBitMask: true);
            if (x.IsZero()) return new Posit8E4(0, fromBitMask: true);

            return new Posit8E4(!x.IsPositive(), x.CalculateScaleFactor(), x.FractionWithHiddenBit());
        }

        public static explicit operator Posit16E0(Posit8E2 x)
        {
            if (x.IsNaN()) return new Posit16E0(Posit16E0.NaNBitMask, fromBitMask: true);
            if (x.IsZero()) return new Posit16E0(0, fromBitMask: true);

            return new Posit16E0(!x.IsPositive(), x.CalculateScaleFactor(), x.FractionWithHiddenBit());
        }

        public static explicit operator Posit16E1(Posit8E2 x)
        {
            if (x.IsNaN()) return new Posit16E1(Posit16E1.NaNBitMask, fromBitMask: true);
            if (x.IsZero()) return new Posit16E1(0, fromBitMask: true);

            return new Posit16E1(!x.IsPositive(), x.CalculateScaleFactor(), x.FractionWithHiddenBit());
        }

        public static explicit operator Posit16E2(Posit8E2 x)
        {
            if (x.IsNaN()) return new Posit16E2(Posit16E2.NaNBitMask, fromBitMask: true);
            if (x.IsZero()) return new Posit16E2(0, fromBitMask: true);

            return new Posit16E2(
                (ushort)Posit32.ConvertE2PrecisionBits((uint)x.PositBits, Size, 16),
                fromBitMask: true);
        }

        public static explicit operator Posit16E3(Posit8E2 x)
        {
            if (x.IsNaN()) return new Posit16E3(Posit16E3.NaNBitMask, fromBitMask: true);
            if (x.IsZero()) return new Posit16E3(0, fromBitMask: true);

            return new Posit16E3(!x.IsPositive(), x.CalculateScaleFactor(), x.FractionWithHiddenBit());
        }

        public static explicit operator Posit16E4(Posit8E2 x)
        {
            if (x.IsNaN()) return new Posit16E4(Posit16E4.NaNBitMask, fromBitMask: true);
            if (x.IsZero()) return new Posit16E4(0, fromBitMask: true);

            return new Posit16E4(!x.IsPositive(), x.CalculateScaleFactor(), x.FractionWithHiddenBit());
        }

        public static explicit operator Posit32E0(Posit8E2 x)
        {
            if (x.IsNaN()) return new Posit32E0(Posit32E0.NaNBitMask, fromBitMask: true);
            if (x.IsZero()) return new Posit32E0(0, fromBitMask: true);

            return new Posit32E0(!x.IsPositive(), x.CalculateScaleFactor(), x.FractionWithHiddenBit());
        }

        public static explicit operator Posit32E1(Posit8E2 x)
        {
            if (x.IsNaN()) return new Posit32E1(Posit32E1.NaNBitMask, fromBitMask: true);
            if (x.IsZero()) return new Posit32E1(0, fromBitMask: true);

            return new Posit32E1(!x.IsPositive(), x.CalculateScaleFactor(), x.FractionWithHiddenBit());
        }

        public static explicit operator Posit32E2(Posit8E2 x)
        {
            if (x.IsNaN()) return new Posit32E2(Posit32E2.NaNBitMask, fromBitMask: true);
            if (x.IsZero()) return new Posit32E2(0, fromBitMask: true);

            return new Posit32E2(
                (uint)Posit32.ConvertE2PrecisionBits((uint)x.PositBits, Size, 32),
                fromBitMask: true);
        }

        public static explicit operator Posit32E3(Posit8E2 x)
        {
            if (x.IsNaN()) return new Posit32E3(Posit32E3.NaNBitMask, fromBitMask: true);
            if (x.IsZero()) return new Posit32E3(0, fromBitMask: true);

            return new Posit32E3(!x.IsPositive(), x.CalculateScaleFactor(), x.FractionWithHiddenBit());
        }

        public static explicit operator Posit32E4(Posit8E2 x)
        {
            if (x.IsNaN()) return new Posit32E4(Posit32E4.NaNBitMask, fromBitMask: true);
            if (x.IsZero()) return new Posit32E4(0, fromBitMask: true);

            return new Posit32E4(!x.IsPositive(), x.CalculateScaleFactor(), x.FractionWithHiddenBit());
        }

        #endregion

        #region Support methods

        public int CompareTo(object obj) => obj switch
        {
            null => 1,
            Posit8E2 posit => CompareTo(posit),
            _ => throw new ArgumentException("Argument must be an other posit."),
        };

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int CompareTo(Posit8E2 obj)
        {
            var left = unchecked((sbyte)PositBits);
            var right = unchecked((sbyte)obj.PositBits);
            if (left < right) return -1;
            if (left > right) return 1;
            return 0;
        }

        public override string ToString() => ToString(CultureInfo.InvariantCulture);

        public string ToString(string format, IFormatProvider formatProvider)
        {
            var characters = new uint[PositDecimal.Capacity];
            var status = FormatDecimal(characters, characters.Length, out var length);
            if (status != PositDecimal.Success) throw new OverflowException("Posit decimal output exceeds capacity.");
            return PositDecimal.GetText(characters, length, format, formatProvider);
        }

        public string ToString(IFormatProvider provider) => ToString(null, provider);

        /// <summary>Writes exact invariant ASCII and returns a <see cref="PositDecimal"/> status.</summary>
        public int FormatDecimal(uint[] characters, int capacity, out int length)
        {
            var negative = (PositBits & SignBitMask) != 0;
            ulong value = negative ? GetTwosComplement(PositBits) : PositBits;
            if (value == 0 || value == NaRBitMask)
            {
                return PositDecimal.Write(characters, capacity, out length, negative, 0, 0);
            }

            const ulong topBit = 1UL << 63;
            var valueAligned = value << 57;
            var valueRegimeIsPositive = valueAligned >= topBit;
            var valueRunProbe = valueRegimeIsPositive ? ~valueAligned : valueAligned;
            var valueRunLength = 0;
            while (valueRunProbe < topBit)
            {
                valueRunProbe <<= 1;
                valueRunLength++;
            }

            var valueRest = valueAligned << (valueRunLength + 1);
            var valueScale = ((valueRegimeIsPositive ? valueRunLength - 1 : -valueRunLength) << 2) +
                (int)(valueRest >> 62);
            var valueSignificand = (1UL << 6) | ((valueRest << 2) >> 58);

            var significand = (uint)(valueSignificand << (33 - Size));
            return PositDecimal.Write(characters, capacity, out length, negative, significand, valueScale);
        }

        public override int GetHashCode() => (int)PositBits;

        public Posit8E2 Parse(string number) => Parse(number, CultureInfo.InvariantCulture);

        public Posit8E2 Parse(string number, IFormatProvider provider)
        {
            var characters = PositDecimal.GetCharacters(number, provider);
            var result = ParseDecimal(characters, characters.Length, out var status);
            if (status != PositDecimal.Success) throw new FormatException("Invalid posit decimal input.");
            return result;
        }

        public bool TryParse(string number, out Posit8E2 positResult)
        {
            positResult = default;
            if (number == null || number.Length > PositDecimal.Capacity) return false;
            var characters = PositDecimal.GetCharacters(number, CultureInfo.InvariantCulture);
            positResult = ParseDecimal(characters, characters.Length, out var status);
            return status == PositDecimal.Success;
        }

        /// <summary>Parses ASCII codes, returning a <see cref="PositDecimal"/> status separately from the value.</summary>
        public static Posit8E2 ParseDecimal(uint[] characters, int length, out int status)
        {
            var significand = PositDecimal.Read(characters, length, out status, out var isNaR, out var negative, out var scale);
            if (significand == 0) return new Posit8E2(isNaR ? NaRBitMask : EmptyBitMask, fromBitMask: true);

            const ulong topBit = 1UL << 63;
            ulong magnitude;
            if (scale >= 24)
            {
                magnitude = SignBitMask - 1;
            }
            else if (scale < -24)
            {
                magnitude = 1;
            }
            else
            {
                // The low sticky bit stays below U1 but survives even the longest regime shift (31).
                var regimeK = scale >> 2;
                var regime = regimeK >= 0 ? ~(ulong.MaxValue >> (regimeK + 1)) : topBit >> -regimeK;
                var regimeLength = regimeK >= 0 ? regimeK + 2 : 1 - regimeK;
                var exponentAndFraction = ((ulong)(scale & 3) << 62) |
                    ((((ulong)significand << 32) & (topBit - 1)) >> 1);
                var encoding = regime | (exponentAndFraction >> regimeLength);
                magnitude = encoding >> 57;
                if ((encoding & (1UL << 56)) != 0 &&
                    ((encoding & ((1UL << 56) - 1)) != 0 || (magnitude & 1) != 0))
                {
                    magnitude++;
                }
            }

            var bits = (byte)magnitude;
            return new Posit8E2(negative ? GetTwosComplement(bits) : bits, fromBitMask: true);
        }

        public bool Equals(Posit8E2 other) => this == other;

        public override bool Equals(object obj) => obj is Posit8E2 posit && Equals(posit);

        public TypeCode GetTypeCode() => TypeCode.Object;

        public bool ToBoolean(IFormatProvider provider) => !IsZero();

        public char ToChar(IFormatProvider provider) => throw new InvalidCastException();

        public sbyte ToSByte(IFormatProvider provider) => (sbyte)this;

        public byte ToByte(IFormatProvider provider) => (byte)this;

        public short ToInt16(IFormatProvider provider) => (short)this;

        public ushort ToUInt16(IFormatProvider provider) => (ushort)this;

        public int ToInt32(IFormatProvider provider) => (int)this;

        public uint ToUInt32(IFormatProvider provider) => (uint)this;

        public long ToInt64(IFormatProvider provider) => (long)this;

        public ulong ToUInt64(IFormatProvider provider) => (ulong)this;

        public float ToSingle(IFormatProvider provider) => (float)this;

        public double ToDouble(IFormatProvider provider) => (double)this;

        public decimal ToDecimal(IFormatProvider provider) => throw new InvalidCastException();

        public DateTime ToDateTime(IFormatProvider provider) => throw new InvalidCastException();

        public object ToType(Type conversionType, IFormatProvider provider) => throw new InvalidCastException();

        #endregion

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Posit8E2 Negate(Posit8E2 input) =>
            new Posit8E2(GetTwosComplement(input.PositBits), fromBitMask: true);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Posit8E2 Sign(Posit8E2 input)
        {
            if (input.IsNaR() || input.IsZero()) return input;
            return new Posit8E2(
                input.IsPositive() ? FirstRegimeBitBitMask : GetTwosComplement(FirstRegimeBitBitMask),
                fromBitMask: true);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Posit8E2 NearestInt(Posit8E2 input)
        {
            if (input.IsNaR() || input.IsZero()) return input;
            var magnitude = Abs(input);
            var negative = !input.IsPositive();
            byte resultBits;
            if (magnitude.PositBits < FirstRegimeBitBitMask)
            {
                const byte halfBits = FirstRegimeBitBitMask - (1 << (Size - 3 - MaximumExponentSize));
                resultBits = magnitude.PositBits > halfBits ? FirstRegimeBitBitMask : EmptyBitMask;
            }
            else
            {
                var scale = magnitude.CalculateScaleFactor();
                var fractionalBits = (int)magnitude.FractionSizeWithoutSignCheck() - scale;
                // Integral values can exceed every machine integer type; preserve their encoding.
                if (fractionalBits <= 0) return input;

                var unit = 1U << fractionalBits;
                var remainder = magnitude.PositBits & (unit - 1);
                if (remainder == 0) return input;
                var truncated = magnitude.PositBits & ~(unit - 1);
                // At scale zero the integer's one bit is implicit, not an encoding bit.
                var odd = scale == 0 || ((truncated >> fractionalBits) & 1) != 0;
                if (remainder > (unit >> 1) || (remainder == (unit >> 1) && odd)) truncated += unit;
                resultBits = (byte)truncated;
            }

            return new Posit8E2(negative ? GetTwosComplement(resultBits) : resultBits, fromBitMask: true);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Posit8E2 Ceiling(Posit8E2 input)
        {
            if (input.IsNaR() || input.IsZero()) return input;
            var magnitude = Abs(input);
            var negative = !input.IsPositive();
            byte resultBits;
            if (magnitude.PositBits < FirstRegimeBitBitMask)
            {
                resultBits = !negative ? FirstRegimeBitBitMask : EmptyBitMask;
            }
            else
            {
                var scale = magnitude.CalculateScaleFactor();
                var fractionalBits = (int)magnitude.FractionSizeWithoutSignCheck() - scale;
                // Integral values can exceed every machine integer type; preserve their encoding.
                if (fractionalBits <= 0) return input;

                var unit = 1U << fractionalBits;
                var remainder = magnitude.PositBits & (unit - 1);
                if (remainder == 0) return input;
                var truncated = magnitude.PositBits & ~(unit - 1);
                if (!negative) truncated += unit;
                resultBits = (byte)truncated;
            }

            return new Posit8E2(negative ? GetTwosComplement(resultBits) : resultBits, fromBitMask: true);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Posit8E2 Floor(Posit8E2 input)
        {
            if (input.IsNaR() || input.IsZero()) return input;
            var magnitude = Abs(input);
            var negative = !input.IsPositive();
            byte resultBits;
            if (magnitude.PositBits < FirstRegimeBitBitMask)
            {
                resultBits = negative ? FirstRegimeBitBitMask : EmptyBitMask;
            }
            else
            {
                var scale = magnitude.CalculateScaleFactor();
                var fractionalBits = (int)magnitude.FractionSizeWithoutSignCheck() - scale;
                // Integral values can exceed every machine integer type; preserve their encoding.
                if (fractionalBits <= 0) return input;

                var unit = 1U << fractionalBits;
                var remainder = magnitude.PositBits & (unit - 1);
                if (remainder == 0) return input;
                var truncated = magnitude.PositBits & ~(unit - 1);
                if (negative) truncated += unit;
                resultBits = (byte)truncated;
            }

            return new Posit8E2(negative ? GetTwosComplement(resultBits) : resultBits, fromBitMask: true);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Posit8E2 Next(Posit8E2 input) =>
            new Posit8E2(unchecked((byte)(input.PositBits + 1)), fromBitMask: true);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Posit8E2 Prior(Posit8E2 input) =>
            new Posit8E2(unchecked((byte)(input.PositBits - 1)), fromBitMask: true);

    }
}
