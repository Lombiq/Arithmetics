using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Lombiq.Arithmetics;

[SuppressMessage(
    "Major Code Smell",
    "S4035:Classes implementing \"IEquatable<T>\" should be sealed",
    Justification = "False positive, it actually implements IEqualityComparer<T>.")]
public class Quire : IEqualityComparer<Quire>
{
    private const ulong SegmentMaskWithLeadingOne = 0x_8000_0000_0000_0000;
    private const ulong SegmentMaskWithClosingOne = 1;

    /// <summary>Width in bits. Standard E2 quires have 16 bits per bit of posit precision.</summary>
    public ushort Size { get; }
    public ushort SegmentCount { get; }

    [SuppressMessage(
        "Performance",
        "CA1819:Properties should not return arrays",
        Justification = "Not currently posisble due to IArraySizeHolder limitations.")]
    // See: https://github.com/Lombiq/Hastlayer-SDK/issues/63
    public ulong[] Segments { get; }

    public Quire(ushort size)
    {
        var partialSegment = size % 64;
        SegmentCount = (ushort)((size >> 6) + (partialSegment == 0 ? 0 : 1));
        Size = size;
        Segments = new ulong[SegmentCount];
        for (int i = 0; i < SegmentCount; i++)
            Segments[i] = 0;
    }

    /// <summary>Copies least-significant segment first. An omitted width uses all supplied 64-bit segments.</summary>
    public Quire(ulong[] segments, ushort size = 0)
    {
        SegmentCount = (ushort)segments.Length;
        Size = size == 0 ? (ushort)(SegmentCount << 6) : size;
        if (size > SegmentCount << 6)
        {
            SegmentCount = (ushort)((size >> 6) + (size % 32 == 0 ? 0 : 1));
        }

        Segments = new ulong[SegmentCount];

        Array.Copy(segments, Segments, segments.Length);
        for (int i = segments.Length; i < SegmentCount; i++)
            Segments[i] = 0;
    }

    public Quire(uint firstSegment, ushort size)
    {
        Size = size;
        SegmentCount = (ushort)((size >> 6) + (size % 32 == 0 ? 0 : 1));
        Segments = new ulong[SegmentCount];
        Segments[0] = firstSegment;
        for (int i = 1; i < SegmentCount; i++)
            Segments[i] = 0;
    }

    /// <summary>Negates without modifying the operand. Zero and NaR are their own negatives.</summary>
    public static Quire operator -(Quire value) => new Quire(value.Size) - value;

    /// <summary>Returns the magnitude in independent storage, preserving NaR.</summary>
    public static Quire Abs(Quire value)
    {
        if (value.SegmentCount == 0) throw new ArgumentException("A quire cannot be empty.", nameof(value));
        return AddOrSubtract(new Quire(value.Size), value, value.Segments[value.SegmentCount - 1] >= SegmentMaskWithLeadingOne);
    }

    /// <summary>Adds equal-width quires exactly into new storage. NaR inputs and signed overflow yield NaR.</summary>
    public static Quire operator +(Quire left, Quire right) => AddOrSubtract(left, right, subtract: false);

    public static Quire operator +(Quire left, uint right) => left + new Quire(right, (ushort)(left.SegmentCount << 6));

    /// <summary>Subtracts equal-width quires exactly into new storage. NaR inputs and signed overflow yield NaR.</summary>
    public static Quire operator -(Quire left, Quire right) => AddOrSubtract(left, right, subtract: true);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Quire AddOrSubtract(Quire left, Quire right, bool subtract)
    {
        if (left.Size == 0 || left.Size != left.SegmentCount << 6 ||
            left.Size != right.Size || left.SegmentCount != right.SegmentCount)
        {
            throw new ArgumentException("Quires must have matching widths of whole 64-bit segments.");
        }

        var result = new ulong[left.Segments.Length];
        var last = left.SegmentCount - 1;
        var leftLow = 0UL;
        var rightLow = 0UL;
        // A - B = A + ~B + 1. Test each unsigned addition separately to retain the carry across full limbs.
        var carry = subtract ? 1UL : 0UL;
        for (var i = 0; i <= last; i++)
        {
            var a = left.Segments[i];
            var b = right.Segments[i];
            if (i < last)
            {
                leftLow |= a;
                rightLow |= b;
            }

            var partial = a + (subtract ? ~b : b);
            var sum = partial + carry;
            result[i] = sum;
            carry = partial < a || sum < partial ? 1UL : 0UL;
        }

        var leftHigh = left.Segments[last];
        var rightHigh = right.Segments[last];
        var leftNaR = leftHigh == SegmentMaskWithLeadingOne && leftLow == 0;
        var rightNaR = rightHigh == SegmentMaskWithLeadingOne && rightLow == 0;
        var leftNegative = leftHigh >= SegmentMaskWithLeadingOne;
        var rightNegative = rightHigh >= SegmentMaskWithLeadingOne;
        var resultNegative = result[last] >= SegmentMaskWithLeadingOne;
        // Overflow changes the sign when adding like signs or subtracting unlike signs. An exact result at
        // the reserved negative endpoint already has the NaR encoding, even without signed overflow.
        var overflow = (leftNegative != rightNegative) == subtract && leftNegative != resultNegative;
        if (leftNaR || rightNaR || overflow)
        {
            for (var i = 0; i < last; i++) result[i] = 0;
            result[last] = SegmentMaskWithLeadingOne;
        }

        return new Quire(result);
    }

    public static Quire operator ~(Quire q)
    {
        var result = new Quire(q.Segments, q.Size);
        for (ushort i = 0; i < q.SegmentCount; i++)
        {
            result.Segments[i] = ~q.Segments[i];
        }

        return result;
    }

    public static bool operator ==(Quire left, Quire right)
    {
        if (left.SegmentCount != right.SegmentCount) return false;

        for (ushort i = 0; i < left.SegmentCount; i++)
        {
            if (left.Segments[i] != right.Segments[i]) return false;
        }

        return true;
    }

    public static bool operator !=(Quire left, Quire right) => !(left == right);

    public static Quire operator >>(Quire left, int right)
    {
        right &= (left.SegmentCount * 64) - 1;

        var segments = new ulong[left.SegmentCount];
        Array.Copy(left.Segments, segments, left.Segments.Length);

        for (ushort i = 0; i < right; i++)
        {
            bool carryOld = false;

            for (ushort j = 1; j <= segments.Length; j++)
            {
                ushort currentIndex = (ushort)(segments.Length - j);
                bool carryNew = (segments[currentIndex] & 1) == 1;
                segments[currentIndex] >>= 1;
                if (carryOld) segments[currentIndex] |= SegmentMaskWithLeadingOne;
                carryOld = carryNew;
            }
        }

        return new Quire(segments);
    }

    public static Quire operator <<(Quire left, int right)
    {
        right &= (left.SegmentCount*64)- 1;

        var segments = new ulong[left.SegmentCount];
        Array.Copy(left.Segments, segments, left.Segments.Length);

        for (ushort i = 0; i < right; i++)
        {
            bool carryOld = false;

            for (ushort j = 0; j < segments.Length; j++)
            {
                bool carryNew = (segments[j] & SegmentMaskWithLeadingOne) == SegmentMaskWithLeadingOne;
                segments[j] <<= 1;
                if (carryOld) segments[j] |= SegmentMaskWithClosingOne;
                carryOld = carryNew;
            }
        }

        return new Quire(segments);
    }

    public static explicit operator ulong(Quire x) => x.Segments[0];

    public static explicit operator uint(Quire x) => (uint)x.Segments[0];

    protected bool Equals(Quire other) => this == other;

    public bool Equals(Quire x, Quire y) => x == y;

    public override bool Equals(object obj) => obj is Quire other && this == other;

    public int GetHashCode(Quire obj) => obj.GetHashCode();

    public override int GetHashCode()
    {
        unchecked
        {
            var hashCode = Segments != null ? Segments.GetHashCode() : 0;
            hashCode = (hashCode * 397) ^ Size.GetHashCode();
            hashCode = (hashCode * 397) ^ SegmentCount.GetHashCode();
            return hashCode;
        }
    }

    public override string ToString()
    {
        string result = "";
        for (int  i = 0;  i <SegmentCount;  i++)
        {
            result += Segments[i].ToString();
            result += " ";
        }
        return result;
    }
}
