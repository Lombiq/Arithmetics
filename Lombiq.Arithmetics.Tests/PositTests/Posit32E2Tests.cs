using Xunit;

using Assert = Lombiq.Arithmetics.Tests.CompatibilityAssert;

namespace Lombiq.Arithmetics.Tests
{
    public class Posit32E2Tests
    {
        [Fact]
        public void ComparisonsUseSignedEncodingOrder()
        {
            uint[] bits =
            [
                0, 1, Posit32E2.MaxValueBitMask, Posit32E2.NaRBitMask,
                Posit32E2.NaRBitMask + 1, uint.MaxValue,
            ];
            foreach (var leftBits in bits)
            {
                foreach (var rightBits in bits)
                {
                    var left = new Posit32E2(leftBits, fromBitMask: true);
                    var right = new Posit32E2(rightBits, fromBitMask: true);
                    var expected = System.Math.Sign(unchecked((int)leftBits)
                        .CompareTo(unchecked((int)rightBits)));
                    Xunit.Assert.Equal(expected, left.CompareTo(right));
                    Xunit.Assert.Equal(
                        PositEncodingTests.ComparisonFlags(expected == 0, expected != 0, expected > 0, expected >= 0, expected < 0, expected <= 0),
                        PositEncodingTests.ComparisonFlags(left == right, left != right, left > right, left >= right, left < right, left <= right));
                }
            }
        }

        [Fact]
        public void EncodingAndComparisonsMatchStandard() =>
            PositEncodingTests.VerifySurface(
                32,
                bits => new Posit32E2((uint)bits, fromBitMask: true),
                posit => posit.PositBits,
                posit => posit.IsNaR(),
                posit => posit.IsNaN(),
                posit => posit.IsNegative(),
                (left, right) => PositEncodingTests.ComparisonFlags(left == right, left != right, left > right, left >= right, left < right, left <= right));

        [Fact]
        public void StandardPrecisionConversionsMatchExactRationalReference() =>
            PositPrecisionConversionTests.VerifyConversionsFrom(32);

        [Fact]
        public void UnaryOperationsMatchExactReference() =>
            PositUnaryTests.Verify(32, bits =>
            {
                var input = new Posit32E2((uint)bits, fromBitMask: true);
                Xunit.Assert.Equal(Posit32E2.Negate(input), -input);
                return
                [
                    Posit32E2.Negate(input).PositBits, Posit32E2.Abs(input).PositBits, Posit32E2.Sign(input).PositBits,
                    Posit32E2.NearestInt(input).PositBits, Posit32E2.Ceiling(input).PositBits, Posit32E2.Floor(input).PositBits,
                    Posit32E2.Next(input).PositBits, Posit32E2.Prior(input).PositBits,
                ];
            });

        [Fact]
        public void AdditionAndSubtractionMatchExactReference() =>
            PositAdditionTests.Verify(
                32,
                (left, right) => (new Posit32E2((uint)left, fromBitMask: true) +
                    new Posit32E2((uint)right, fromBitMask: true)).PositBits,
                (left, right) => (new Posit32E2((uint)left, fromBitMask: true) -
                    new Posit32E2((uint)right, fromBitMask: true)).PositBits);

        [Fact]
        public void AdditionExpressionsRoundInSourceOrder() =>
            PositAdditionTests.VerifyExpressions(
                32,
                (aBits, bBits, cBits) =>
                {
                    var a = new Posit32E2((uint)aBits, fromBitMask: true);
                    var b = new Posit32E2((uint)bBits, fromBitMask: true);
                    var c = new Posit32E2((uint)cBits, fromBitMask: true);
                    return [((a + b) - c).PositBits, (a + (b - c)).PositBits, ((a - c) + b).PositBits];
                },
                (a, b, c) => Posit32E2.FusedSum(
                [
                    new Posit32E2((uint)a, fromBitMask: true),
                    new Posit32E2((uint)b, fromBitMask: true),
                    -new Posit32E2((uint)c, fromBitMask: true),
                ]).PositBits);

        [Fact]
        public void Posit32E2ProductsAndFusionMatchExactIntegers()
        {
            const int size = 32;
            foreach (var (raw, first, second, third, fourth) in PositQuireReference.FusedInputs(size))
            {
                var expected = PositQuireReference.FusedResults(size, raw, first, second, third, fourth);
                var limbs = PositQuireReference.Segments(raw, size);
                var q = new Quire(limbs);
                var a = new Posit32E2((uint)first, fromBitMask: true);
                var b = new Posit32E2((uint)second, fromBitMask: true);
                var c = new Posit32E2((uint)third, fromBitMask: true);
                var d = new Posit32E2((uint)fourth, fromBitMask: true);
                Check(expected.Product, Posit32E2.MultiplyIntoQuire(a, b));
                Check(expected.Add, Posit32E2.QuireMultiplyAdd(q, a, b));
                Check(expected.Subtract, Posit32E2.QuireMultiplySubtract(q, a, b));
                Check(expected.Sum, Posit32E2.FusedSum([a, c], q));
                Xunit.Assert.True(System.MemoryExtensions.SequenceEqual<ulong>(limbs, q.Segments));
                Xunit.Assert.Equal(expected.Rounded[0], Posit32E2.FusedSum([a, c]).PositBits);
                Xunit.Assert.Equal(expected.Rounded[1], Posit32E2.FusedDotProduct([a, c], [b, d]).PositBits);
                Xunit.Assert.Equal(expected.Rounded[2], Posit32E2.FusedMultiplyAdd(a, b, c).PositBits);
                Xunit.Assert.Equal(expected.Rounded[3], Posit32E2.FusedAddMultiply(a, b, c).PositBits);
                Xunit.Assert.Equal(expected.Rounded[4], Posit32E2.FusedMultiplyMultiplySubtract(a, b, c, d).PositBits);

                void Check(System.Numerics.BigInteger value, Quire result)
                {
                    Xunit.Assert.Equal(16 * size, result.Size);
                    Xunit.Assert.NotSame(q.Segments, result.Segments);
                    Xunit.Assert.True(System.MemoryExtensions.SequenceEqual<ulong>(PositQuireReference.Segments(value, size), result.Segments));
                }
            }
        }

        [Fact]
        public void Posit32E2ReductionsPreserveResidualsAcrossChunks()
        {
            var min = new Posit32E2(1, fromBitMask: true);
            var max = new Posit32E2((uint)(Posit32E2.NaRBitMask - 1), fromBitMask: true);
            var q = (Quire)max;
            var partial = Posit32E2.FusedSum([min], q);
            var empty = Posit32E2.FusedSum([], partial);
            Xunit.Assert.NotSame(partial.Segments, empty.Segments);
            Xunit.Assert.Equal(min, new Posit32E2(Posit32E2.FusedSum([-max], empty)));
            Xunit.Assert.Equal(min, Posit32E2.FusedSum([max, -max, min]));
            Xunit.Assert.Equal(min, Posit32E2.FusedDotProduct([max, min, -max], [max, min, max]));
            Xunit.Assert.Equal(min, Posit32E2.FusedDotProduct([-max, max, min], [max, max, min]));
            var product = Posit32E2.MultiplyIntoQuire(max, max);
            var stream = Posit32E2.QuireMultiplyAdd(product, min, min);
            var residual = Posit32E2.QuireMultiplySubtract(stream, max, max);
            Xunit.Assert.Equal(PositQuireReference.Segments(1, 32), residual.Segments);
            var last = new Quire(PositQuireReference.Segments(-PositQuireReference.NaR(32) - 1, 32));
            var overflow = Posit32E2.QuireMultiplyAdd(last, min, min);
            Xunit.Assert.True(new Posit32E2(Posit32E2.QuireMultiplySubtract(overflow, min, min)).IsNaR());
            Xunit.Assert.Equal(default, Posit32E2.FusedSum([]));
            Xunit.Assert.Equal(default, Posit32E2.FusedDotProduct([], []));
            Xunit.Assert.True(Posit32E2.FusedDotProduct([min], []).IsNaR());
            Xunit.Assert.True(Posit32E2.FusedDotProduct([], [min]).IsNaR());
            var wrong = new Quire(64);
            Xunit.Assert.Throws<System.ArgumentException>(() => Posit32E2.FusedSum([], wrong));
            Xunit.Assert.Throws<System.ArgumentException>(() => Posit32E2.QuireMultiplyAdd(wrong, min, max));
            Xunit.Assert.Throws<System.ArgumentException>(() => Posit32E2.QuireMultiplySubtract(wrong, min, max));
        }

        [Fact]
        public void Posit32E2FusionAvoidsIntermediateClamps()
        {
            var min = new Posit32E2(1, fromBitMask: true);
            var max = new Posit32E2((uint)(Posit32E2.NaRBitMask - 1), fromBitMask: true);
            var one = new Posit32E2(1);
            Xunit.Assert.Equal(default, (max * max) - max);
            Xunit.Assert.Equal(max, Posit32E2.FusedMultiplyAdd(max, max, -max));
            Xunit.Assert.Equal(max, Posit32E2.FusedMultiplyMultiplySubtract(max, max, max, one));
            Xunit.Assert.Equal(one, (max + max) * min);
            Xunit.Assert.Equal(new Posit32E2(2), Posit32E2.FusedAddMultiply(max, max, min));
        }

        [Fact]
        public void Posit32ProductsAndFusionMatchExactIntegers()
        {
            const int size = 32;
            foreach (var (raw, first, second, third, fourth) in PositQuireReference.FusedInputs(size))
            {
                var expected = PositQuireReference.FusedResults(size, raw, first, second, third, fourth);
                var limbs = PositQuireReference.Segments(raw, size);
                var q = new Quire(limbs);
                var a = new Posit32((uint)first, fromBitMask: true);
                var b = new Posit32((uint)second, fromBitMask: true);
                var c = new Posit32((uint)third, fromBitMask: true);
                var d = new Posit32((uint)fourth, fromBitMask: true);
                Check(expected.Product, Posit32.MultiplyIntoQuire(a, b));
                Check(expected.Add, Posit32.QuireMultiplyAdd(q, a, b));
                Check(expected.Subtract, Posit32.QuireMultiplySubtract(q, a, b));
                Check(expected.Sum, Posit32.FusedSum([a, c], q));
                Xunit.Assert.True(System.MemoryExtensions.SequenceEqual<ulong>(limbs, q.Segments));
                Xunit.Assert.Equal(expected.Rounded[0], Posit32.FusedSum([a, c]).PositBits);
                Xunit.Assert.Equal(expected.Rounded[1], Posit32.FusedDotProduct([a, c], [b, d]).PositBits);
                Xunit.Assert.Equal(expected.Rounded[2], Posit32.FusedMultiplyAdd(a, b, c).PositBits);
                Xunit.Assert.Equal(expected.Rounded[3], Posit32.FusedAddMultiply(a, b, c).PositBits);
                Xunit.Assert.Equal(expected.Rounded[4], Posit32.FusedMultiplyMultiplySubtract(a, b, c, d).PositBits);

                void Check(System.Numerics.BigInteger value, Quire result)
                {
                    Xunit.Assert.Equal(16 * size, result.Size);
                    Xunit.Assert.NotSame(q.Segments, result.Segments);
                    Xunit.Assert.True(System.MemoryExtensions.SequenceEqual<ulong>(PositQuireReference.Segments(value, size), result.Segments));
                }
            }
        }

        [Fact]
        public void Posit32ReductionsPreserveResidualsAcrossChunks()
        {
            var min = new Posit32(1, fromBitMask: true);
            var max = new Posit32((uint)(Posit32.NaRBitMask - 1), fromBitMask: true);
            var q = (Quire)max;
            var partial = Posit32.FusedSum([min], q);
            var empty = Posit32.FusedSum([], partial);
            Xunit.Assert.NotSame(partial.Segments, empty.Segments);
            Xunit.Assert.Equal(min, new Posit32(Posit32.FusedSum([-max], empty)));
            Xunit.Assert.Equal(min, Posit32.FusedSum([max, -max, min]));
            Xunit.Assert.Equal(min, Posit32.FusedDotProduct([max, min, -max], [max, min, max]));
            Xunit.Assert.Equal(min, Posit32.FusedDotProduct([-max, max, min], [max, max, min]));
            var product = Posit32.MultiplyIntoQuire(max, max);
            var stream = Posit32.QuireMultiplyAdd(product, min, min);
            var residual = Posit32.QuireMultiplySubtract(stream, max, max);
            Xunit.Assert.Equal(PositQuireReference.Segments(1, 32), residual.Segments);
            var last = new Quire(PositQuireReference.Segments(-PositQuireReference.NaR(32) - 1, 32));
            var overflow = Posit32.QuireMultiplyAdd(last, min, min);
            Xunit.Assert.True(new Posit32(Posit32.QuireMultiplySubtract(overflow, min, min)).IsNaR());
            Xunit.Assert.Equal(default, Posit32.FusedSum([]));
            Xunit.Assert.Equal(default, Posit32.FusedDotProduct([], []));
            Xunit.Assert.True(Posit32.FusedDotProduct([min], []).IsNaR());
            Xunit.Assert.True(Posit32.FusedDotProduct([], [min]).IsNaR());
            var wrong = new Quire(64);
            Xunit.Assert.Throws<System.ArgumentException>(() => Posit32.FusedSum([], wrong));
            Xunit.Assert.Throws<System.ArgumentException>(() => Posit32.QuireMultiplyAdd(wrong, min, max));
            Xunit.Assert.Throws<System.ArgumentException>(() => Posit32.QuireMultiplySubtract(wrong, min, max));
        }

        [Fact]
        public void Posit32FusionAvoidsIntermediateClamps()
        {
            var min = new Posit32(1, fromBitMask: true);
            var max = new Posit32((uint)(Posit32.NaRBitMask - 1), fromBitMask: true);
            var one = new Posit32(1);
            Xunit.Assert.Equal(default, (max * max) - max);
            Xunit.Assert.Equal(max, Posit32.FusedMultiplyAdd(max, max, -max));
            Xunit.Assert.Equal(max, Posit32.FusedMultiplyMultiplySubtract(max, max, max, one));
            Xunit.Assert.Equal(one, (max + max) * min);
            Xunit.Assert.Equal(new Posit32(2), Posit32.FusedAddMultiply(max, max, min));
        }

        [Fact]
        public void UnaryOperationsPreserveParameterizedFormats()
        {
            var zero = new Posit32E2(0, fromBitMask: true);
            var one = new Posit32E2(Posit32E2.FirstRegimeBitBitMask, fromBitMask: true);
            var nar = new Posit32E2(Posit32E2.NaRBitMask, fromBitMask: true);
            var maximum = new Posit32E2(Posit32E2.MaxValueBitMask, fromBitMask: true);
            var half = new Posit32E2((uint)(Posit32E2.FirstRegimeBitBitMask -
                (1 << (32 - 3 - 2))), fromBitMask: true);
            Xunit.Assert.Equal(zero, Posit32E2.NearestInt(half));
            Xunit.Assert.Equal(zero, Posit32E2.NearestInt(-half));
            Xunit.Assert.Equal(one, Posit32E2.Ceiling(half));
            Xunit.Assert.Equal(-one, Posit32E2.Floor(-half));
            Xunit.Assert.Equal(maximum, Posit32E2.Floor(maximum));
            Xunit.Assert.Equal(maximum, Posit32E2.Ceiling(maximum));
            Xunit.Assert.Equal(maximum, Posit32E2.NearestInt(maximum));
            Xunit.Assert.Equal(one, Posit32E2.Sign(maximum));
            Xunit.Assert.Equal(-one, Posit32E2.Sign(-maximum));
            Xunit.Assert.Equal(nar, Posit32E2.Sign(nar));
            Xunit.Assert.Equal(nar, Posit32E2.Next(maximum));
            Xunit.Assert.Equal(maximum, Posit32E2.Prior(nar));
            Xunit.Assert.Equal(nar, Posit32E2.Negate(nar));
            Xunit.Assert.Equal(maximum, Posit32E2.Abs(-maximum));
        }

        [Fact]
        public void IeeeConversionsMatchExactValues() =>
            PositIeeeTests.Verify(
                32,
                (h, s, d) => (new Posit32E2(h).PositBits, new Posit32E2(s).PositBits, new Posit32E2(d).PositBits),
                bits => new Posit32E2((uint)bits, fromBitMask: true),
                value => ((System.Half)value, (float)value, (double)value));

        [Fact]
        public void IntegerConversionsMatchExactValues() =>
            PositIntegerTests.Verify(32, bits =>
            [
                new Posit32E2((sbyte)bits).PositBits, new Posit32E2((byte)bits).PositBits,
                new Posit32E2((short)bits).PositBits, new Posit32E2((ushort)bits).PositBits,
                new Posit32E2((int)bits).PositBits, new Posit32E2((uint)bits).PositBits,
                new Posit32E2((long)bits).PositBits, new Posit32E2((ulong)bits).PositBits,
                new Posit32E2((System.Int128)bits).PositBits, new Posit32E2(bits).PositBits,
                new Posit32E2((nint)bits).PositBits, new Posit32E2((nuint)bits).PositBits,
            ], bits => new Posit32E2((uint)bits, fromBitMask: true),
            value => ((System.Int128)value, (System.UInt128)value, (nint)value, (nuint)value));

        [Fact]
        public void Posit32E2_IntConversionIsCorrect()
        {
            Assert.AreEqual(new Posit32E2(0).PositBits, 0);
            Assert.AreEqual((int)new Posit32E2(1), 1);
            Assert.AreEqual((int)new Posit32E2(-1), -1);
            Assert.AreEqual((int)new Posit32E2(3), 3);
            Assert.AreEqual((int)new Posit32E2(-3), -3);
            Assert.AreEqual((int)new Posit32E2(8), 8);
            Assert.AreEqual((int)new Posit32E2(-16), -16);
            Assert.AreEqual((int)new Posit32E2(1024), 1024);
            
            Assert.AreEqual((int)new Posit32E2(-1024), -1024);

            Assert.AreEqual(new Posit32E2(int.MinValue).PositBits, Posit32E2.NaRBitMask);
            Assert.AreEqual((int)new Posit32E2(int.MaxValue), int.MinValue);
            Assert.AreEqual((int)new Posit32E2(int.MinValue), -2147483648);
            Assert.AreEqual((int)new Posit32E2(100), 100);						
        }

        [Fact]
        public void Posit32E2_FloatConversionIsCorrect()
        {
            Xunit.Assert.True(new Posit32E2(float.NegativeInfinity).IsNaR());
            Xunit.Assert.True(new Posit32E2(-0.0F).IsZero());
            Assert.AreEqual(new Posit32E2((float)0.0).PositBits, 0);
            
            Assert.AreEqual((float)new Posit32E2((float)1.0), 1);
            Assert.AreEqual((float)new Posit32E2((float)2.0), 2);
            Assert.AreEqual((float)new Posit32E2((float)0.5), 0.5);
            Assert.AreEqual((float)new Posit32E2((float)0.0625), 0.0625);

            Assert.AreEqual((float)new Posit32E2((float)0.09375), 0.09375);
            Assert.AreEqual((float)new Posit32E2((float)1.5), 1.5);
            Assert.AreEqual((float)new Posit32E2((float)-0.09375),- 0.09375);
            Assert.AreEqual((float)new Posit32E2((float)-1.5), -1.5);
            Assert.AreEqual((float)new Posit32E2((float)6), 6);
            Assert.AreEqual((float)new Posit32E2((float)-6), -6);
            Assert.AreEqual((float)new Posit32E2((float) 1.32922799578492E+36),(float)1.32922799578492E+36);
            Assert.AreEqual((float)new Posit32E2((float) -1.32922799578492E+36),(float)-1.32922799578492E+36);			
            }

        [Fact]
        public void Posit32E2_DoubleConversionIsCorrect()
        {
            Xunit.Assert.True(new Posit32E2(double.NaN).IsNaR());
            Xunit.Assert.True(new Posit32E2(-0.0).IsZero());
            Assert.AreEqual((double)new Posit32E2(0.0).PositBits, 0);
            
            Assert.AreEqual(new Posit32E2(double.Epsilon), new Posit32E2(Posit32E2.MinPositiveValueBitMask, true));

            Assert.AreEqual((double)new Posit32E2(1.0), 1.0);
            Assert.AreEqual((double)new Posit32E2(2.0), 2);
            Assert.AreEqual((double)new Posit32E2(0.5), 0.5);
            Assert.AreEqual((double)new Posit32E2(0.0625), 0.0625);

            Assert.AreEqual((double)new Posit32E2(0.09375), 0.09375);
            Assert.AreEqual((double)new Posit32E2(1.5), 1.5);
            Assert.AreEqual((double)new Posit32E2(-0.09375),-0.09375);
            Assert.AreEqual((double)new Posit32E2(-1.5), -1.5);
            Assert.AreEqual((double)new Posit32E2(6), 6);
            Assert.AreEqual((double)new Posit32E2(-6), -6);
            Assert.AreEqual((float)(double)new Posit32E2( 1.32922799578492E+36),(float)1.32922799578492E+36);
            Assert.AreEqual((float)(double)new Posit32E2( -1.32922799578492E+36),(float)-1.32922799578492E+36);			
        }
        
        [Fact]
        public void Posit32E2_AdditionIsCorrectForPositives()
        {
            var posit1 = new Posit32E2(1);

            for (var i = 1; i < 1000; i++)
            {
                posit1 += 1;
            }
            Assert.AreEqual(((uint)posit1), (uint)new Posit32E2(1000));
        }

        [Fact]
        public void Posit32E2_AdditionIsCorrectForNegatives()
        {
            var posit1 = new Posit32E2(-500);

            for (var i = 1; i < 1000; i++)
            {
                posit1 += 1;
            }
            Assert.AreEqual(((uint)posit1), (uint)new Posit32E2(499));
        }

        [Fact]
        public void Posit32E2_AdditionIsCorrectForReals()
        {
            var posit1 = new Posit32E2(0.015625);
            var posit2 = posit1 + posit1;
            Assert.AreEqual(posit2, new Posit32E2(0.03125));
            Assert.AreEqual((posit1-posit2), new Posit32E2(-0.015625));
            Assert.AreEqual((new Posit32E2(1) - new Posit32E2(0.1)), new Posit32E2(0.9));
            
            Assert.AreEqual((new Posit32E2(10.015625) - new Posit32E2(0.015625)), new Posit32E2(10));
            Assert.AreEqual((new Posit32E2(127.5) + new Posit32E2(127.5)), new Posit32E2(255));
            Assert.AreEqual((new Posit32E2(-16.625) + new Posit32E2(21.875)), new Posit32E2(-16.625 + 21.875));
            Assert.AreEqual((new Posit32E2(0.00001) + new Posit32E2(100)), new Posit32E2(100.00001));  					
        }	

        [Fact]
        public void Posit32E2_MultiplicationIsCorrect()
        {
             var posit1 = new Posit32E2(1);
             Assert.AreEqual((posit1 * new Posit32E2(0.015625)), new Posit32E2(0.015625));
             Assert.AreEqual((posit1 * new Posit32E2(256)), new Posit32E2(256));
             Assert.AreEqual((-posit1 * new Posit32E2(3)), new Posit32E2(-3));
             Assert.AreEqual((new Posit32E2(2) * new Posit32E2(0.015625)), new Posit32E2(0.03125));
             Assert.AreEqual((new Posit32E2(4) * new Posit32E2(16)), new Posit32E2(64));
             Assert.AreEqual((new Posit32E2(-3) * new Posit32E2(-4)), new Posit32E2(12));
            
        	 Assert.AreEqual((new Posit32E2(127.5) * new Posit32E2(2)), new Posit32E2(255));
             Assert.AreEqual((new Posit32E2(-16.625) * new Posit32E2(-4)), new Posit32E2(66.5));        Assert.AreEqual((new Posit32E2(100) * new Posit32E2(0.9)), new Posit32E2(90));
             Assert.AreEqual((new Posit32E2(-0.95) * new Posit32E2(-10000)), new Posit32E2(9500));
             Assert.AreEqual((new Posit32E2(-0.995) * new Posit32E2(100000)), new Posit32E2(-99500));  					
        }	

        [Fact]
        public void Posit32E2_DivisionIsCorrect()
        {
             var posit1 = new Posit32E2(1);
             Assert.AreEqual((posit1 / new Posit32E2(0)), new Posit32E2(Posit32E2.NaNBitMask, true));
             Assert.AreEqual((new Posit32E2(0.015625) / posit1), new Posit32E2(0.015625));
             Assert.AreEqual((new Posit32E2(256) / posit1), new Posit32E2(256));
             Assert.AreEqual((new Posit32E2(3) / -posit1), new Posit32E2(-3));
             Assert.AreEqual((new Posit32E2(0.03125) / new Posit32E2(2)), new Posit32E2(0.015625));
             Assert.AreEqual((new Posit32E2(64) / new Posit32E2(16)), new Posit32E2(4));
             Assert.AreEqual((new Posit32E2(12) / new Posit32E2(-4)), new Posit32E2(-3));
            
             Assert.AreEqual((new Posit32E2(252) / new Posit32E2(2)), new Posit32E2(126));
             Assert.AreEqual((new Posit32E2(66.5) / new Posit32E2(-4)), new Posit32E2(-16.625));
             Assert.AreEqual((new Posit32E2(90) / new Posit32E2(0.9)), new Posit32E2(100));
             Assert.AreEqual((new Posit32E2(9200)  / new Posit32E2(-10000)), new Posit32E2(-0.92));
             Assert.AreEqual((new Posit32E2(-80800) / new Posit32E2(1000)), new Posit32E2(-80.80));  
         }	

        [Fact]
        public void Posit32E2_SqrtIsCorrect()
        {
             var posit1 = new Posit32E2(1);
             Assert.AreEqual(Posit32E2.Sqrt(posit1), posit1);
             Assert.AreEqual(Posit32E2.Sqrt(-posit1), new Posit32E2(Posit32E2.NaNBitMask, true));
     
             Assert.AreEqual((Posit32E2.Sqrt(new Posit32E2(4))), new Posit32E2(2));
             Assert.AreEqual((Posit32E2.Sqrt(new Posit32E2(64))), new Posit32E2(8));
             Assert.AreEqual((Posit32E2.Sqrt(new Posit32E2(0.25))), new Posit32E2(0.5));
             
             Assert.AreEqual((Posit32E2.Sqrt(new Posit32E2(100))), new Posit32E2(10));
             Assert.AreEqual((Posit32E2.Sqrt(new Posit32E2(144))), new Posit32E2(12));
             Assert.AreEqual((Posit32E2.Sqrt(new Posit32E2(896))), new Posit32E2(29.9332590942));
                         
             Assert.AreEqual((Posit32E2.Sqrt(new Posit32E2(10000))), new Posit32E2(100));			
             Assert.AreEqual((Posit32E2.Sqrt(new Posit32E2(999936))), new Posit32E2(999.967999));
                     }
        
        [Fact]
        public void Posit32E2_FusedSumIsCorrect()
        {
            //System.Console.WriteLine("Posit32E2 " +  Posit32E2.QuireSize + " fs: "+  Posit32E2.QuireFractionSize);
            var positArray = new Posit32E2[257];
            positArray[0] = new Posit32E2(-64);
            for(var i=1; i <= 256; i++) positArray[i] = new Posit32E2(0.5);          
            
            Assert.AreEqual(Posit32E2.FusedSum(positArray).PositBits, new Posit32E2(64).PositBits);

            positArray[2] = new Posit32E2(Posit32E2.NaNBitMask, true);
            Assert.AreEqual(Posit32E2.FusedSum(positArray).PositBits, positArray[2].PositBits);

            var positArray2 = new Posit32E2[1281];
            positArray2[0] = new Posit32E2(0);
            for(var i=1; i <= 1280; i++) positArray2[i] = new Posit32E2(0.1);
            Assert.AreEqual(Posit32E2.FusedSum(positArray2).PositBits, new Posit32E2(128).PositBits);
        }

        [Fact]
        public void Posit32E2_FusedDotProductIsCorrect()
        {
            var positArray1 = new Posit32E2[3];
            var positArray2 = new Posit32E2[3];
            positArray1[0] = new Posit32E2(1);
            positArray1[1] = new Posit32E2(2);
            positArray1[2] = new Posit32E2(3);

            positArray2[0] = new Posit32E2(1);
            positArray2[1] = new Posit32E2(2);
            positArray2[2] = new Posit32E2(4);
            Assert.AreEqual(Posit32E2.FusedDotProduct(positArray1, positArray2).PositBits, new Posit32E2(17).PositBits);

            var positArray3 = new Posit32E2[3];
            positArray3[0] = new Posit32E2(-1);
            positArray3[1] = new Posit32E2(2);
            positArray3[2] = new Posit32E2(-100);
            Assert.AreEqual(Posit32E2.FusedDotProduct(positArray1, positArray3), new Posit32E2(-297));

             var positArray4 = new Posit32E2[3];
            positArray4[0] = new Posit32E2(-1);
            positArray4[1] = new Posit32E2(2);
            positArray4[2] = new Posit32E2(Posit32E2.MaxValueBitMask, true);
            Assert.AreEqual(Posit32E2.FusedDotProduct(positArray1, positArray4), new Posit32E2(Posit32E2.MaxValueBitMask, true));
        }

        [Fact]
        public void Posit32E2_ConversionToOtherEnvsIsCorrect()
        {

            Assert.AreEqual((Posit8E0)new Posit32E2(Posit32E2.NaNBitMask, true), new Posit8E0( Posit8E0.NaNBitMask, true));	
            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit8E0 : " + 0.01*i*i*i*1 + " i: " + i );
                Assert.AreEqual(((Posit8E0)new Posit32E2(0.01*i*i*i*1 )), new Posit8E0((double) new Posit32E2(0.01*i*i*i*1)), "Converting value " + (0.01*i*i*i*1) + "to Posit8E0 has failed. ");	
            }

            for(var i = 0; i < 800; i++){
                //System.Console.WriteLine("Posit8E0 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit8E0)new Posit32E2(1.0-(1.0/(i+1))), new Posit8E0((double) new Posit32E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit8E0 has failed. ");	
            }
    
            Assert.AreEqual((Posit8E1)new Posit32E2(Posit32E2.NaNBitMask, true), new Posit8E1( Posit8E1.NaNBitMask, true));	
            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit8E1 : " + 0.01*i*i*i*2 + " i: " + i );
                Assert.AreEqual(((Posit8E1)new Posit32E2(0.01*i*i*i*2 )), new Posit8E1((double) new Posit32E2(0.01*i*i*i*2)), "Converting value " + (0.01*i*i*i*2) + "to Posit8E1 has failed. ");	
            }

            for(var i = 0; i < 800; i++){
                //System.Console.WriteLine("Posit8E1 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit8E1)new Posit32E2(1.0-(1.0/(i+1))), new Posit8E1((double) new Posit32E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit8E1 has failed. ");	
            }
    
            Assert.AreEqual((Posit8E2)new Posit32E2(Posit32E2.NaNBitMask, true), new Posit8E2( Posit8E2.NaNBitMask, true));	
            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit8E2 : " + 0.01*i*i*i*3 + " i: " + i );
                Assert.AreEqual(((Posit8E2)new Posit32E2(0.01*i*i*i*3 )), new Posit8E2((double) new Posit32E2(0.01*i*i*i*3)), "Converting value " + (0.01*i*i*i*3) + "to Posit8E2 has failed. ");	
            }

            for(var i = 0; i < 800; i++){
                //System.Console.WriteLine("Posit8E2 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit8E2)new Posit32E2(1.0-(1.0/(i+1))), new Posit8E2((double) new Posit32E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit8E2 has failed. ");	
            }
    
            Assert.AreEqual((Posit8E3)new Posit32E2(Posit32E2.NaNBitMask, true), new Posit8E3( Posit8E3.NaNBitMask, true));	
            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit8E3 : " + 0.01*i*i*i*4 + " i: " + i );
                Assert.AreEqual(((Posit8E3)new Posit32E2(0.01*i*i*i*4 )), new Posit8E3((double) new Posit32E2(0.01*i*i*i*4)), "Converting value " + (0.01*i*i*i*4) + "to Posit8E3 has failed. ");	
            }

            for(var i = 0; i < 800; i++){
                //System.Console.WriteLine("Posit8E3 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit8E3)new Posit32E2(1.0-(1.0/(i+1))), new Posit8E3((double) new Posit32E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit8E3 has failed. ");	
            }
    
            Assert.AreEqual((Posit8E4)new Posit32E2(Posit32E2.NaNBitMask, true), new Posit8E4( Posit8E4.NaNBitMask, true));	
            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit8E4 : " + 0.01*i*i*i*5 + " i: " + i );
                Assert.AreEqual(((Posit8E4)new Posit32E2(0.01*i*i*i*5 )), new Posit8E4((double) new Posit32E2(0.01*i*i*i*5)), "Converting value " + (0.01*i*i*i*5) + "to Posit8E4 has failed. ");	
            }

            for(var i = 0; i < 800; i++){
                //System.Console.WriteLine("Posit8E4 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit8E4)new Posit32E2(1.0-(1.0/(i+1))), new Posit8E4((double) new Posit32E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit8E4 has failed. ");	
            }
    
            Assert.AreEqual((Posit16E0)new Posit32E2(Posit32E2.NaNBitMask, true), new Posit16E0( Posit16E0.NaNBitMask, true));	
            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit16E0 : " + 0.01*i*i*i*1 + " i: " + i );
                Assert.AreEqual(((Posit16E0)new Posit32E2(0.01*i*i*i*1 )), new Posit16E0((double) new Posit32E2(0.01*i*i*i*1)), "Converting value " + (0.01*i*i*i*1) + "to Posit16E0 has failed. ");	
            }

            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit16E0 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit16E0)new Posit32E2(1.0-(1.0/(i+1))), new Posit16E0((double) new Posit32E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit16E0 has failed. ");	
            }
    
            Assert.AreEqual((Posit16E1)new Posit32E2(Posit32E2.NaNBitMask, true), new Posit16E1( Posit16E1.NaNBitMask, true));	
            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit16E1 : " + 0.01*i*i*i*2 + " i: " + i );
                Assert.AreEqual(((Posit16E1)new Posit32E2(0.01*i*i*i*2 )), new Posit16E1((double) new Posit32E2(0.01*i*i*i*2)), "Converting value " + (0.01*i*i*i*2) + "to Posit16E1 has failed. ");	
            }

            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit16E1 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit16E1)new Posit32E2(1.0-(1.0/(i+1))), new Posit16E1((double) new Posit32E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit16E1 has failed. ");	
            }
    
            Assert.AreEqual((Posit16E2)new Posit32E2(Posit32E2.NaNBitMask, true), new Posit16E2( Posit16E2.NaNBitMask, true));	
            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit16E2 : " + 0.01*i*i*i*3 + " i: " + i );
                Assert.AreEqual(((Posit16E2)new Posit32E2(0.01*i*i*i*3 )), new Posit16E2((double) new Posit32E2(0.01*i*i*i*3)), "Converting value " + (0.01*i*i*i*3) + "to Posit16E2 has failed. ");	
            }

            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit16E2 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit16E2)new Posit32E2(1.0-(1.0/(i+1))), new Posit16E2((double) new Posit32E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit16E2 has failed. ");	
            }
    
            Assert.AreEqual((Posit16E3)new Posit32E2(Posit32E2.NaNBitMask, true), new Posit16E3( Posit16E3.NaNBitMask, true));	
            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit16E3 : " + 0.01*i*i*i*4 + " i: " + i );
                Assert.AreEqual(((Posit16E3)new Posit32E2(0.01*i*i*i*4 )), new Posit16E3((double) new Posit32E2(0.01*i*i*i*4)), "Converting value " + (0.01*i*i*i*4) + "to Posit16E3 has failed. ");	
            }

            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit16E3 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit16E3)new Posit32E2(1.0-(1.0/(i+1))), new Posit16E3((double) new Posit32E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit16E3 has failed. ");	
            }
    
            Assert.AreEqual((Posit16E4)new Posit32E2(Posit32E2.NaNBitMask, true), new Posit16E4( Posit16E4.NaNBitMask, true));	
            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit16E4 : " + 0.01*i*i*i*5 + " i: " + i );
                Assert.AreEqual(((Posit16E4)new Posit32E2(0.01*i*i*i*5 )), new Posit16E4((double) new Posit32E2(0.01*i*i*i*5)), "Converting value " + (0.01*i*i*i*5) + "to Posit16E4 has failed. ");	
            }

            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit16E4 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit16E4)new Posit32E2(1.0-(1.0/(i+1))), new Posit16E4((double) new Posit32E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit16E4 has failed. ");	
            }
    
            Assert.AreEqual((Posit32E0)new Posit32E2(Posit32E2.NaNBitMask, true), new Posit32E0( Posit32E0.NaNBitMask, true));	
            for(var i = 0; i < 6400; i++){
                //System.Console.WriteLine("Posit32E0 : " + 0.01*i*i*i*1 + " i: " + i );
                Assert.AreEqual(((Posit32E0)new Posit32E2(0.01*i*i*i*1 )), new Posit32E0((double) new Posit32E2(0.01*i*i*i*1)), "Converting value " + (0.01*i*i*i*1) + "to Posit32E0 has failed. ");	
            }

            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit32E0 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit32E0)new Posit32E2(1.0-(1.0/(i+1))), new Posit32E0((double) new Posit32E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit32E0 has failed. ");	
            }
    
            Assert.AreEqual((Posit32E1)new Posit32E2(Posit32E2.NaNBitMask, true), new Posit32E1( Posit32E1.NaNBitMask, true));	
            for(var i = 0; i < 6400; i++){
                //System.Console.WriteLine("Posit32E1 : " + 0.01*i*i*i*2 + " i: " + i );
                Assert.AreEqual(((Posit32E1)new Posit32E2(0.01*i*i*i*2 )), new Posit32E1((double) new Posit32E2(0.01*i*i*i*2)), "Converting value " + (0.01*i*i*i*2) + "to Posit32E1 has failed. ");	
            }

            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit32E1 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit32E1)new Posit32E2(1.0-(1.0/(i+1))), new Posit32E1((double) new Posit32E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit32E1 has failed. ");	
            }
    
            Assert.AreEqual((Posit32E3)new Posit32E2(Posit32E2.NaNBitMask, true), new Posit32E3( Posit32E3.NaNBitMask, true));	
            for(var i = 0; i < 6400; i++){
                //System.Console.WriteLine("Posit32E3 : " + 0.01*i*i*i*4 + " i: " + i );
                Assert.AreEqual(((Posit32E3)new Posit32E2(0.01*i*i*i*4 )), new Posit32E3((double) new Posit32E2(0.01*i*i*i*4)), "Converting value " + (0.01*i*i*i*4) + "to Posit32E3 has failed. ");	
            }

            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit32E3 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit32E3)new Posit32E2(1.0-(1.0/(i+1))), new Posit32E3((double) new Posit32E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit32E3 has failed. ");	
            }
    
            Assert.AreEqual((Posit32E4)new Posit32E2(Posit32E2.NaNBitMask, true), new Posit32E4( Posit32E4.NaNBitMask, true));	
            for(var i = 0; i < 6400; i++){
                //System.Console.WriteLine("Posit32E4 : " + 0.01*i*i*i*5 + " i: " + i );
                Assert.AreEqual(((Posit32E4)new Posit32E2(0.01*i*i*i*5 )), new Posit32E4((double) new Posit32E2(0.01*i*i*i*5)), "Converting value " + (0.01*i*i*i*5) + "to Posit32E4 has failed. ");	
            }

            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit32E4 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit32E4)new Posit32E2(1.0-(1.0/(i+1))), new Posit32E4((double) new Posit32E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit32E4 has failed. ");	
            }
            }
    }
}
