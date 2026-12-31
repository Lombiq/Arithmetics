using Xunit;
using Reference = Lombiq.Arithmetics.Tests.PositMultiplicationReference;

namespace Lombiq.Arithmetics.Tests;

public class PositFmmTests
{
    [Fact]
    public void EveryPosit8TripleMatchesTheExactProduct()
    {
        // Section 5.7, note 12: share the oracle result, not the implementation result, among all permutations.
        for (uint a = 0; a <= byte.MaxValue; a++)
        {
            for (var b = a; b <= byte.MaxValue; b++)
            {
                for (var c = b; c <= byte.MaxValue; c++) CheckPermutations(a, b, c, 8);
            }
        }
    }

    [Theory]
    [InlineData(16)]
    [InlineData(32)]
    public void WideTriplesMatchTheExactProductInEveryOrder(int size)
    {
        foreach (var (a, b, c) in Reference.HardAndSeededTriples(size)) CheckPermutations(a, b, c, size);
    }

    [Fact]
    public void FusionDoesNotClampTheIntermediateProduct()
    {
        var max = new Posit32(0x7FFF_FFFFU, fromBitMask: true);
        var min = new Posit32(1U, fromBitMask: true);
        Assert.Equal(0x4000_0000U, ((max * max) * min).PositBits);
        Assert.Equal(max, Posit32.FMM(max, max, min));
        Assert.Equal(0x4000_0000U, ((min * min) * max).PositBits);
        Assert.Equal(min, Posit32.FMM(min, min, max));
    }

    [Theory]
    [InlineData(0x4000_0001U, 0x4800_0000U, 0x5800_0000U, 0x6000_0000U)] // 16 + half a step, even lower.
    [InlineData(0x4000_0003U, 0x4800_0000U, 0x5800_0000U, 0x6000_0002U)] // 16 + 1.5 steps, odd lower.
    [InlineData(0x5FFF_FFFCU, 0x4FFF_FFFCU, 0x5800_0001U, 0x71FF_FFFFU)] // Only the low limb breaks the tie.
    public void ExactTiesAndLowProductBitsDecideRounding(uint a, uint b, uint c, uint expected)
    {
        Assert.Equal(expected, Reference.FusedProduct(a, b, c, 32));
        CheckPermutations(a, b, c, 32);
        CheckPermutations(0U - a, b, c, 32);
    }

    private static void CheckPermutations(uint a, uint b, uint c, int size)
    {
        var expected = Reference.FusedProduct(a, b, c, size);
        Check(a, b, c);
        Check(a, c, b);
        Check(b, a, c);
        Check(b, c, a);
        Check(c, a, b);
        Check(c, b, a);

        void Check(uint first, uint second, uint third)
        {
            if (size == 8)
            {
                Verify(Posit8E2.FMM(new((byte)first, true), new((byte)second, true), new((byte)third, true)).PositBits, nameof(Posit8E2));
            }
            else if (size == 16)
            {
                Verify(Posit16E2.FMM(new((ushort)first, true), new((ushort)second, true), new((ushort)third, true)).PositBits, nameof(Posit16E2));
            }
            else
            {
                Verify(Posit32E2.FMM(new(first, true), new(second, true), new(third, true)).PositBits, nameof(Posit32E2));
                Verify(Posit32.FMM(new(first, true), new(second, true), new(third, true)).PositBits, nameof(Posit32));
            }

            void Verify(uint actual, string type)
            {
                if (actual == expected) return;
                throw new Xunit.Sdk.XunitException(
                    $"{type}.FMM(0x{first:X}, 0x{second:X}, 0x{third:X}): expected 0x{expected:X}, got 0x{actual:X}.");
            }
        }
    }
}
