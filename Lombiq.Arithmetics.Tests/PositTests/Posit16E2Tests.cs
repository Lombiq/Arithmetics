using Xunit;

using Assert = Lombiq.Arithmetics.Tests.CompatibilityAssert;

namespace Lombiq.Arithmetics.Tests
{
    public class Posit16E2Tests
    {
        [Fact]
        public void ComparisonsUseSignedEncodingOrder()
        {
            ushort[] bits =
            [
                0, 1, Posit16E2.MaxValueBitMask, Posit16E2.NaRBitMask,
                Posit16E2.NaRBitMask + 1, ushort.MaxValue,
            ];
            foreach (var leftBits in bits)
            {
                foreach (var rightBits in bits)
                {
                    var left = new Posit16E2(leftBits, fromBitMask: true);
                    var right = new Posit16E2(rightBits, fromBitMask: true);
                    var expected = System.Math.Sign(unchecked((short)leftBits)
                        .CompareTo(unchecked((short)rightBits)));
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
                16,
                bits => new Posit16E2((ushort)bits, fromBitMask: true),
                posit => posit.PositBits,
                posit => posit.IsNaR(),
                posit => posit.IsNaN(),
                posit => posit.IsNegative(),
                (left, right) => PositEncodingTests.ComparisonFlags(left == right, left != right, left > right, left >= right, left < right, left <= right));

        [Fact]
        public void StandardPrecisionConversionsMatchExactRationalReference() =>
            PositPrecisionConversionTests.VerifyConversionsFrom(16);

        [Fact]
        public void UnaryOperationsMatchExactReference() =>
            PositUnaryTests.Verify(16, bits =>
            {
                var input = new Posit16E2((ushort)bits, fromBitMask: true);
                Xunit.Assert.Equal(Posit16E2.Negate(input), -input);
                return
                [
                    Posit16E2.Negate(input).PositBits, Posit16E2.Abs(input).PositBits, Posit16E2.Sign(input).PositBits,
                    Posit16E2.NearestInt(input).PositBits, Posit16E2.Ceiling(input).PositBits, Posit16E2.Floor(input).PositBits,
                    Posit16E2.Next(input).PositBits, Posit16E2.Prior(input).PositBits,
                ];
            });

        [Fact]
        public void AdditionAndSubtractionMatchExactReference() =>
            PositAdditionTests.Verify(
                16,
                (left, right) => (new Posit16E2((ushort)left, fromBitMask: true) +
                    new Posit16E2((ushort)right, fromBitMask: true)).PositBits,
                (left, right) => (new Posit16E2((ushort)left, fromBitMask: true) -
                    new Posit16E2((ushort)right, fromBitMask: true)).PositBits);

        [Fact]
        public void AdditionExpressionsRoundInSourceOrder() =>
            PositAdditionTests.VerifyExpressions(
                16,
                (aBits, bBits, cBits) =>
                {
                    var a = new Posit16E2((ushort)aBits, fromBitMask: true);
                    var b = new Posit16E2((ushort)bBits, fromBitMask: true);
                    var c = new Posit16E2((ushort)cBits, fromBitMask: true);
                    return [((a + b) - c).PositBits, (a + (b - c)).PositBits, ((a - c) + b).PositBits];
                },
                (a, b, c) => Posit16E2.FusedSum(
                [
                    new Posit16E2((ushort)a, fromBitMask: true),
                    new Posit16E2((ushort)b, fromBitMask: true),
                    -new Posit16E2((ushort)c, fromBitMask: true),
                ]).PositBits);

        [Fact]
        public void Posit16E2ProductsAndFusionMatchExactIntegers()
        {
            const int size = 16;
            foreach (var (raw, first, second, third, fourth) in PositQuireReference.FusedInputs(size))
            {
                var expected = PositQuireReference.FusedResults(size, raw, first, second, third, fourth);
                var limbs = PositQuireReference.Segments(raw, size);
                var q = new Quire(limbs);
                var a = new Posit16E2((ushort)first, fromBitMask: true);
                var b = new Posit16E2((ushort)second, fromBitMask: true);
                var c = new Posit16E2((ushort)third, fromBitMask: true);
                var d = new Posit16E2((ushort)fourth, fromBitMask: true);
                Check(expected.Product, Posit16E2.MultiplyIntoQuire(a, b));
                Check(expected.Add, Posit16E2.QuireMultiplyAdd(q, a, b));
                Check(expected.Subtract, Posit16E2.QuireMultiplySubtract(q, a, b));
                Check(expected.Sum, Posit16E2.FusedSum([a, c], q));
                Xunit.Assert.True(System.MemoryExtensions.SequenceEqual<ulong>(limbs, q.Segments));
                Xunit.Assert.Equal(expected.Rounded[0], Posit16E2.FusedSum([a, c]).PositBits);
                Xunit.Assert.Equal(expected.Rounded[1], Posit16E2.FusedDotProduct([a, c], [b, d]).PositBits);
                Xunit.Assert.Equal(expected.Rounded[2], Posit16E2.FusedMultiplyAdd(a, b, c).PositBits);
                Xunit.Assert.Equal(expected.Rounded[3], Posit16E2.FusedAddMultiply(a, b, c).PositBits);
                Xunit.Assert.Equal(expected.Rounded[4], Posit16E2.FusedMultiplyMultiplySubtract(a, b, c, d).PositBits);

                void Check(System.Numerics.BigInteger value, Quire result)
                {
                    Xunit.Assert.Equal(16 * size, result.Size);
                    Xunit.Assert.NotSame(q.Segments, result.Segments);
                    Xunit.Assert.True(System.MemoryExtensions.SequenceEqual<ulong>(PositQuireReference.Segments(value, size), result.Segments));
                }
            }
        }

        [Fact]
        public void Posit16E2ReductionsPreserveResidualsAcrossChunks()
        {
            var min = new Posit16E2(1, fromBitMask: true);
            var max = new Posit16E2((ushort)(Posit16E2.NaRBitMask - 1), fromBitMask: true);
            var q = (Quire)max;
            var partial = Posit16E2.FusedSum([min], q);
            var empty = Posit16E2.FusedSum([], partial);
            Xunit.Assert.NotSame(partial.Segments, empty.Segments);
            Xunit.Assert.Equal(min, new Posit16E2(Posit16E2.FusedSum([-max], empty)));
            Xunit.Assert.Equal(min, Posit16E2.FusedSum([max, -max, min]));
            Xunit.Assert.Equal(min, Posit16E2.FusedDotProduct([max, min, -max], [max, min, max]));
            Xunit.Assert.Equal(min, Posit16E2.FusedDotProduct([-max, max, min], [max, max, min]));
            var product = Posit16E2.MultiplyIntoQuire(max, max);
            var stream = Posit16E2.QuireMultiplyAdd(product, min, min);
            var residual = Posit16E2.QuireMultiplySubtract(stream, max, max);
            Xunit.Assert.Equal(PositQuireReference.Segments(1, 16), residual.Segments);
            var last = new Quire(PositQuireReference.Segments(-PositQuireReference.NaR(16) - 1, 16));
            var overflow = Posit16E2.QuireMultiplyAdd(last, min, min);
            Xunit.Assert.True(new Posit16E2(Posit16E2.QuireMultiplySubtract(overflow, min, min)).IsNaR());
            Xunit.Assert.Equal(default, Posit16E2.FusedSum([]));
            Xunit.Assert.Equal(default, Posit16E2.FusedDotProduct([], []));
            Xunit.Assert.True(Posit16E2.FusedDotProduct([min], []).IsNaR());
            Xunit.Assert.True(Posit16E2.FusedDotProduct([], [min]).IsNaR());
            var wrong = new Quire(64);
            Xunit.Assert.Throws<System.ArgumentException>(() => Posit16E2.FusedSum([], wrong));
            Xunit.Assert.Throws<System.ArgumentException>(() => Posit16E2.QuireMultiplyAdd(wrong, min, max));
            Xunit.Assert.Throws<System.ArgumentException>(() => Posit16E2.QuireMultiplySubtract(wrong, min, max));
        }

        [Fact]
        public void Posit16E2FusionAvoidsIntermediateClamps()
        {
            var min = new Posit16E2(1, fromBitMask: true);
            var max = new Posit16E2((ushort)(Posit16E2.NaRBitMask - 1), fromBitMask: true);
            var one = new Posit16E2(1);
            Xunit.Assert.Equal(default, (max * max) - max);
            Xunit.Assert.Equal(max, Posit16E2.FusedMultiplyAdd(max, max, -max));
            Xunit.Assert.Equal(max, Posit16E2.FusedMultiplyMultiplySubtract(max, max, max, one));
            Xunit.Assert.Equal(one, (max + max) * min);
            Xunit.Assert.Equal(new Posit16E2(2), Posit16E2.FusedAddMultiply(max, max, min));
        }

        [Fact]
        public void UnaryOperationsPreserveParameterizedFormats()
        {
            var zero = new Posit16E2(0, fromBitMask: true);
            var one = new Posit16E2(Posit16E2.FirstRegimeBitBitMask, fromBitMask: true);
            var nar = new Posit16E2(Posit16E2.NaRBitMask, fromBitMask: true);
            var maximum = new Posit16E2(Posit16E2.MaxValueBitMask, fromBitMask: true);
            var half = new Posit16E2((ushort)(Posit16E2.FirstRegimeBitBitMask -
                (1 << (16 - 3 - 2))), fromBitMask: true);
            Xunit.Assert.Equal(zero, Posit16E2.NearestInt(half));
            Xunit.Assert.Equal(zero, Posit16E2.NearestInt(-half));
            Xunit.Assert.Equal(one, Posit16E2.Ceiling(half));
            Xunit.Assert.Equal(-one, Posit16E2.Floor(-half));
            Xunit.Assert.Equal(maximum, Posit16E2.Floor(maximum));
            Xunit.Assert.Equal(maximum, Posit16E2.Ceiling(maximum));
            Xunit.Assert.Equal(maximum, Posit16E2.NearestInt(maximum));
            Xunit.Assert.Equal(one, Posit16E2.Sign(maximum));
            Xunit.Assert.Equal(-one, Posit16E2.Sign(-maximum));
            Xunit.Assert.Equal(nar, Posit16E2.Sign(nar));
            Xunit.Assert.Equal(nar, Posit16E2.Next(maximum));
            Xunit.Assert.Equal(maximum, Posit16E2.Prior(nar));
            Xunit.Assert.Equal(nar, Posit16E2.Negate(nar));
            Xunit.Assert.Equal(maximum, Posit16E2.Abs(-maximum));
        }

        [Fact]
        public void IeeeConversionsMatchExactValues() =>
            PositIeeeTests.Verify(
                16,
                (h, s, d) => (new Posit16E2(h).PositBits, new Posit16E2(s).PositBits, new Posit16E2(d).PositBits),
                bits => new Posit16E2((ushort)bits, fromBitMask: true),
                value => ((System.Half)value, (float)value, (double)value));

        [Fact]
        public void IntegerConversionsMatchExactValues() =>
            PositIntegerTests.Verify(16, bits =>
            [
                new Posit16E2((sbyte)bits).PositBits, new Posit16E2((byte)bits).PositBits,
                new Posit16E2((short)bits).PositBits, new Posit16E2((ushort)bits).PositBits,
                new Posit16E2((int)bits).PositBits, new Posit16E2((uint)bits).PositBits,
                new Posit16E2((long)bits).PositBits, new Posit16E2((ulong)bits).PositBits,
                new Posit16E2((System.Int128)bits).PositBits, new Posit16E2(bits).PositBits,
                new Posit16E2((nint)bits).PositBits, new Posit16E2((nuint)bits).PositBits,
            ], bits => new Posit16E2((ushort)bits, fromBitMask: true),
            value => ((System.Int128)value, (System.UInt128)value, (nint)value, (nuint)value));

        [Fact]
        public void Posit16E2_IntConversionIsCorrect()
        {
            Assert.AreEqual(new Posit16E2(0).PositBits, 0);
            Assert.AreEqual((int)new Posit16E2(1), 1);
            Assert.AreEqual((int)new Posit16E2(-1), -1);
            Assert.AreEqual((int)new Posit16E2(3), 3);
            Assert.AreEqual((int)new Posit16E2(-3), -3);
            Assert.AreEqual((int)new Posit16E2(8), 8);
            Assert.AreEqual((int)new Posit16E2(-16), -16);
            Assert.AreEqual((int)new Posit16E2(1024), 1024);
                        Assert.AreEqual((ulong)new Posit16E2((ulong)7.20575940379279E+16), 72057594037927936U);
            
            Assert.AreEqual((int)new Posit16E2(-1024), -1024);

            Assert.AreEqual(new Posit16E2(int.MinValue).PositBits, Posit16E2.NaRBitMask);
            Assert.AreEqual((int)new Posit16E2(int.MaxValue), int.MinValue);
            Assert.AreEqual((int)new Posit16E2(int.MinValue), -2147483648);
            Assert.AreEqual((int)new Posit16E2(100), 100);						
        }

        [Fact]
        public void Posit16E2_FloatConversionIsCorrect()
        {
            Xunit.Assert.True(new Posit16E2(float.NegativeInfinity).IsNaR());
            Xunit.Assert.True(new Posit16E2(-0.0F).IsZero());
            Assert.AreEqual(new Posit16E2((float)0.0).PositBits, 0);
            
            Assert.AreEqual((float)new Posit16E2((float)1.0), 1);
            Assert.AreEqual((float)new Posit16E2((float)2.0), 2);
            Assert.AreEqual((float)new Posit16E2((float)0.5), 0.5);
            Assert.AreEqual((float)new Posit16E2((float)0.0625), 0.0625);

            Assert.AreEqual((float)new Posit16E2((float)0.09375), 0.09375);
            Assert.AreEqual((float)new Posit16E2((float)1.5), 1.5);
            Assert.AreEqual((float)new Posit16E2((float)-0.09375),- 0.09375);
            Assert.AreEqual((float)new Posit16E2((float)-1.5), -1.5);
            Assert.AreEqual((float)new Posit16E2((float)6), 6);
            Assert.AreEqual((float)new Posit16E2((float)-6), -6);
            Assert.AreEqual((float)new Posit16E2((float) 7.20575940379279E+16),(float)7.20575940379279E+16);
            Assert.AreEqual((float)new Posit16E2((float) -7.20575940379279E+16),(float)-7.20575940379279E+16);			
            }

        [Fact]
        public void Posit16E2_DoubleConversionIsCorrect()
        {
            Xunit.Assert.True(new Posit16E2(double.NaN).IsNaR());
            Xunit.Assert.True(new Posit16E2(-0.0).IsZero());
            Assert.AreEqual((double)new Posit16E2(0.0).PositBits, 0);
            
            Assert.AreEqual(new Posit16E2(double.Epsilon), new Posit16E2(Posit16E2.MinPositiveValueBitMask, true));

            Assert.AreEqual((double)new Posit16E2(1.0), 1.0);
            Assert.AreEqual((double)new Posit16E2(2.0), 2);
            Assert.AreEqual((double)new Posit16E2(0.5), 0.5);
            Assert.AreEqual((double)new Posit16E2(0.0625), 0.0625);

            Assert.AreEqual((double)new Posit16E2(0.09375), 0.09375);
            Assert.AreEqual((double)new Posit16E2(1.5), 1.5);
            Assert.AreEqual((double)new Posit16E2(-0.09375),-0.09375);
            Assert.AreEqual((double)new Posit16E2(-1.5), -1.5);
            Assert.AreEqual((double)new Posit16E2(6), 6);
            Assert.AreEqual((double)new Posit16E2(-6), -6);
            Assert.AreEqual((float)(double)new Posit16E2( 7.20575940379279E+16),(float)7.20575940379279E+16);
            Assert.AreEqual((float)(double)new Posit16E2( -7.20575940379279E+16),(float)-7.20575940379279E+16);			
        }
        
        [Fact]
        public void Posit16E2_AdditionIsCorrectForPositives()
        {
            var posit1 = new Posit16E2(1);

            for (var i = 1; i < 512; i++)
            {
                posit1 += 1;
            }
            Assert.AreEqual(((uint)posit1), (uint)new Posit16E2(512));
        }

        [Fact]
        public void Posit16E2_AdditionIsCorrectForNegatives()
        {
            var posit1 = new Posit16E2(-256);

            for (var i = 1; i < 512; i++)
            {
                posit1 += 1;
            }
            Assert.AreEqual(((uint)posit1), (uint)new Posit16E2(255));
        }

        [Fact]
        public void Posit16E2_AdditionIsCorrectForReals()
        {
            var posit1 = new Posit16E2(0.015625);
            var posit2 = posit1 + posit1;
            Assert.AreEqual(posit2, new Posit16E2(0.03125));
            Assert.AreEqual((posit1-posit2), new Posit16E2(-0.015625));
            Assert.AreEqual((new Posit16E2(1) - new Posit16E2(0.1)), new Posit16E2(0.9));
            
            Assert.AreEqual((new Posit16E2(10.015625) - new Posit16E2(0.015625)), new Posit16E2(10));
            Assert.AreEqual((new Posit16E2(127.5) + new Posit16E2(127.5)), new Posit16E2(255));
            Assert.AreEqual((new Posit16E2(-16.625) + new Posit16E2(21.875)), new Posit16E2(-16.625 + 21.875));
              					
        }	

        [Fact]
        public void Posit16E2_MultiplicationIsCorrect()
        {
             var posit1 = new Posit16E2(1);
             Assert.AreEqual((posit1 * new Posit16E2(0.015625)), new Posit16E2(0.015625));
             Assert.AreEqual((posit1 * new Posit16E2(256)), new Posit16E2(256));
             Assert.AreEqual((-posit1 * new Posit16E2(3)), new Posit16E2(-3));
             Assert.AreEqual((new Posit16E2(2) * new Posit16E2(0.015625)), new Posit16E2(0.03125));
             Assert.AreEqual((new Posit16E2(4) * new Posit16E2(16)), new Posit16E2(64));
             Assert.AreEqual((new Posit16E2(-3) * new Posit16E2(-4)), new Posit16E2(12));
            
        	 Assert.AreEqual((new Posit16E2(127.5) * new Posit16E2(2)), new Posit16E2(255));
             Assert.AreEqual((new Posit16E2(-16.625) * new Posit16E2(-4)), new Posit16E2(66.5));          					
        }	

        [Fact]
        public void Posit16E2_DivisionIsCorrect()
        {
             var posit1 = new Posit16E2(1);
             Assert.AreEqual((posit1 / new Posit16E2(0)), new Posit16E2(Posit16E2.NaNBitMask, true));
             Assert.AreEqual((new Posit16E2(0.015625) / posit1), new Posit16E2(0.015625));
             Assert.AreEqual((new Posit16E2(256) / posit1), new Posit16E2(256));
             Assert.AreEqual((new Posit16E2(3) / -posit1), new Posit16E2(-3));
             Assert.AreEqual((new Posit16E2(0.03125) / new Posit16E2(2)), new Posit16E2(0.015625));
             Assert.AreEqual((new Posit16E2(64) / new Posit16E2(16)), new Posit16E2(4));
             Assert.AreEqual((new Posit16E2(12) / new Posit16E2(-4)), new Posit16E2(-3));
            
             Assert.AreEqual((new Posit16E2(252) / new Posit16E2(2)), new Posit16E2(126));
             Assert.AreEqual((new Posit16E2(66.5) / new Posit16E2(-4)), new Posit16E2(-16.625));
               
         }	

        [Fact]
        public void Posit16E2_SqrtIsCorrect()
        {
             var posit1 = new Posit16E2(1);
             Assert.AreEqual(Posit16E2.Sqrt(posit1), posit1);
             Assert.AreEqual(Posit16E2.Sqrt(-posit1), new Posit16E2(Posit16E2.NaNBitMask, true));
     
             Assert.AreEqual((Posit16E2.Sqrt(new Posit16E2(4))), new Posit16E2(2));
             Assert.AreEqual((Posit16E2.Sqrt(new Posit16E2(64))), new Posit16E2(8));
             Assert.AreEqual((Posit16E2.Sqrt(new Posit16E2(0.25))), new Posit16E2(0.5));
             
             Assert.AreEqual((Posit16E2.Sqrt(new Posit16E2(100))), new Posit16E2(10));
             Assert.AreEqual((Posit16E2.Sqrt(new Posit16E2(144))), new Posit16E2(12));
             Assert.AreEqual((Posit16E2.Sqrt(new Posit16E2(896))), new Posit16E2(29.9332590942));
                         
                     }
        
        [Fact]
        public void Posit16E2_FusedSumIsCorrect()
        {
            //System.Console.WriteLine("Posit16E2 " +  Posit16E2.QuireSize + " fs: "+  Posit16E2.QuireFractionSize);
            var positArray = new Posit16E2[257];
            positArray[0] = new Posit16E2(-64);
            for(var i=1; i <= 256; i++) positArray[i] = new Posit16E2(0.5);          
            
            Assert.AreEqual(Posit16E2.FusedSum(positArray).PositBits, new Posit16E2(64).PositBits);

            positArray[2] = new Posit16E2(Posit16E2.NaNBitMask, true);
            Assert.AreEqual(Posit16E2.FusedSum(positArray).PositBits, positArray[2].PositBits);

            var positArray2 = new Posit16E2[1281];
            positArray2[0] = new Posit16E2(0);
            for(var i=1; i <= 1280; i++) positArray2[i] = new Posit16E2(0.1);
            Assert.AreEqual(Posit16E2.FusedSum(positArray2).PositBits, new Posit16E2(128).PositBits);
        }

        [Fact]
        public void Posit16E2_FusedDotProductIsCorrect()
        {
            var positArray1 = new Posit16E2[3];
            var positArray2 = new Posit16E2[3];
            positArray1[0] = new Posit16E2(1);
            positArray1[1] = new Posit16E2(2);
            positArray1[2] = new Posit16E2(3);

            positArray2[0] = new Posit16E2(1);
            positArray2[1] = new Posit16E2(2);
            positArray2[2] = new Posit16E2(4);
            Assert.AreEqual(Posit16E2.FusedDotProduct(positArray1, positArray2).PositBits, new Posit16E2(17).PositBits);

            var positArray3 = new Posit16E2[3];
            positArray3[0] = new Posit16E2(-1);
            positArray3[1] = new Posit16E2(2);
            positArray3[2] = new Posit16E2(-100);
            Assert.AreEqual(Posit16E2.FusedDotProduct(positArray1, positArray3), new Posit16E2(-297));

             var positArray4 = new Posit16E2[3];
            positArray4[0] = new Posit16E2(-1);
            positArray4[1] = new Posit16E2(2);
            positArray4[2] = new Posit16E2(Posit16E2.MaxValueBitMask, true);
            Assert.AreEqual(Posit16E2.FusedDotProduct(positArray1, positArray4), new Posit16E2(Posit16E2.MaxValueBitMask, true));
        }

        [Fact]
        public void Posit16E2_ConversionToOtherEnvsIsCorrect()
        {

            Assert.AreEqual((Posit8E0)new Posit16E2(Posit16E2.NaNBitMask, true), new Posit8E0( Posit8E0.NaNBitMask, true));	
            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit8E0 : " + 0.01*i*i*i*1 + " i: " + i );
                Assert.AreEqual(((Posit8E0)new Posit16E2(0.01*i*i*i*1 )), new Posit8E0((double) new Posit16E2(0.01*i*i*i*1)), "Converting value " + (0.01*i*i*i*1) + "to Posit8E0 has failed. ");	
            }

            for(var i = 0; i < 800; i++){
                //System.Console.WriteLine("Posit8E0 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit8E0)new Posit16E2(1.0-(1.0/(i+1))), new Posit8E0((double) new Posit16E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit8E0 has failed. ");	
            }
    
            Assert.AreEqual((Posit8E1)new Posit16E2(Posit16E2.NaNBitMask, true), new Posit8E1( Posit8E1.NaNBitMask, true));	
            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit8E1 : " + 0.01*i*i*i*2 + " i: " + i );
                Assert.AreEqual(((Posit8E1)new Posit16E2(0.01*i*i*i*2 )), new Posit8E1((double) new Posit16E2(0.01*i*i*i*2)), "Converting value " + (0.01*i*i*i*2) + "to Posit8E1 has failed. ");	
            }

            for(var i = 0; i < 800; i++){
                //System.Console.WriteLine("Posit8E1 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit8E1)new Posit16E2(1.0-(1.0/(i+1))), new Posit8E1((double) new Posit16E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit8E1 has failed. ");	
            }
    
            Assert.AreEqual((Posit8E2)new Posit16E2(Posit16E2.NaNBitMask, true), new Posit8E2( Posit8E2.NaNBitMask, true));	
            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit8E2 : " + 0.01*i*i*i*3 + " i: " + i );
                Assert.AreEqual(((Posit8E2)new Posit16E2(0.01*i*i*i*3 )), new Posit8E2((double) new Posit16E2(0.01*i*i*i*3)), "Converting value " + (0.01*i*i*i*3) + "to Posit8E2 has failed. ");	
            }

            for(var i = 0; i < 800; i++){
                //System.Console.WriteLine("Posit8E2 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit8E2)new Posit16E2(1.0-(1.0/(i+1))), new Posit8E2((double) new Posit16E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit8E2 has failed. ");	
            }
    
            Assert.AreEqual((Posit8E3)new Posit16E2(Posit16E2.NaNBitMask, true), new Posit8E3( Posit8E3.NaNBitMask, true));	
            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit8E3 : " + 0.01*i*i*i*4 + " i: " + i );
                Assert.AreEqual(((Posit8E3)new Posit16E2(0.01*i*i*i*4 )), new Posit8E3((double) new Posit16E2(0.01*i*i*i*4)), "Converting value " + (0.01*i*i*i*4) + "to Posit8E3 has failed. ");	
            }

            for(var i = 0; i < 800; i++){
                //System.Console.WriteLine("Posit8E3 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit8E3)new Posit16E2(1.0-(1.0/(i+1))), new Posit8E3((double) new Posit16E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit8E3 has failed. ");	
            }
    
            Assert.AreEqual((Posit8E4)new Posit16E2(Posit16E2.NaNBitMask, true), new Posit8E4( Posit8E4.NaNBitMask, true));	
            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit8E4 : " + 0.01*i*i*i*5 + " i: " + i );
                Assert.AreEqual(((Posit8E4)new Posit16E2(0.01*i*i*i*5 )), new Posit8E4((double) new Posit16E2(0.01*i*i*i*5)), "Converting value " + (0.01*i*i*i*5) + "to Posit8E4 has failed. ");	
            }

            for(var i = 0; i < 800; i++){
                //System.Console.WriteLine("Posit8E4 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit8E4)new Posit16E2(1.0-(1.0/(i+1))), new Posit8E4((double) new Posit16E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit8E4 has failed. ");	
            }
    
            Assert.AreEqual((Posit16E0)new Posit16E2(Posit16E2.NaNBitMask, true), new Posit16E0( Posit16E0.NaNBitMask, true));	
            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit16E0 : " + 0.01*i*i*i*1 + " i: " + i );
                Assert.AreEqual(((Posit16E0)new Posit16E2(0.01*i*i*i*1 )), new Posit16E0((double) new Posit16E2(0.01*i*i*i*1)), "Converting value " + (0.01*i*i*i*1) + "to Posit16E0 has failed. ");	
            }

            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit16E0 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit16E0)new Posit16E2(1.0-(1.0/(i+1))), new Posit16E0((double) new Posit16E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit16E0 has failed. ");	
            }
    
            Assert.AreEqual((Posit16E1)new Posit16E2(Posit16E2.NaNBitMask, true), new Posit16E1( Posit16E1.NaNBitMask, true));	
            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit16E1 : " + 0.01*i*i*i*2 + " i: " + i );
                Assert.AreEqual(((Posit16E1)new Posit16E2(0.01*i*i*i*2 )), new Posit16E1((double) new Posit16E2(0.01*i*i*i*2)), "Converting value " + (0.01*i*i*i*2) + "to Posit16E1 has failed. ");	
            }

            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit16E1 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit16E1)new Posit16E2(1.0-(1.0/(i+1))), new Posit16E1((double) new Posit16E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit16E1 has failed. ");	
            }
    
            Assert.AreEqual((Posit16E3)new Posit16E2(Posit16E2.NaNBitMask, true), new Posit16E3( Posit16E3.NaNBitMask, true));	
            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit16E3 : " + 0.01*i*i*i*4 + " i: " + i );
                Assert.AreEqual(((Posit16E3)new Posit16E2(0.01*i*i*i*4 )), new Posit16E3((double) new Posit16E2(0.01*i*i*i*4)), "Converting value " + (0.01*i*i*i*4) + "to Posit16E3 has failed. ");	
            }

            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit16E3 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit16E3)new Posit16E2(1.0-(1.0/(i+1))), new Posit16E3((double) new Posit16E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit16E3 has failed. ");	
            }
    
            Assert.AreEqual((Posit16E4)new Posit16E2(Posit16E2.NaNBitMask, true), new Posit16E4( Posit16E4.NaNBitMask, true));	
            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit16E4 : " + 0.01*i*i*i*5 + " i: " + i );
                Assert.AreEqual(((Posit16E4)new Posit16E2(0.01*i*i*i*5 )), new Posit16E4((double) new Posit16E2(0.01*i*i*i*5)), "Converting value " + (0.01*i*i*i*5) + "to Posit16E4 has failed. ");	
            }

            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit16E4 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit16E4)new Posit16E2(1.0-(1.0/(i+1))), new Posit16E4((double) new Posit16E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit16E4 has failed. ");	
            }
    
            Assert.AreEqual((Posit32E0)new Posit16E2(Posit16E2.NaNBitMask, true), new Posit32E0( Posit32E0.NaNBitMask, true));	
            for(var i = 0; i < 6400; i++){
                //System.Console.WriteLine("Posit32E0 : " + 0.01*i*i*i*1 + " i: " + i );
                Assert.AreEqual(((Posit32E0)new Posit16E2(0.01*i*i*i*1 )), new Posit32E0((double) new Posit16E2(0.01*i*i*i*1)), "Converting value " + (0.01*i*i*i*1) + "to Posit32E0 has failed. ");	
            }

            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit32E0 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit32E0)new Posit16E2(1.0-(1.0/(i+1))), new Posit32E0((double) new Posit16E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit32E0 has failed. ");	
            }
    
            Assert.AreEqual((Posit32E1)new Posit16E2(Posit16E2.NaNBitMask, true), new Posit32E1( Posit32E1.NaNBitMask, true));	
            for(var i = 0; i < 6400; i++){
                //System.Console.WriteLine("Posit32E1 : " + 0.01*i*i*i*2 + " i: " + i );
                Assert.AreEqual(((Posit32E1)new Posit16E2(0.01*i*i*i*2 )), new Posit32E1((double) new Posit16E2(0.01*i*i*i*2)), "Converting value " + (0.01*i*i*i*2) + "to Posit32E1 has failed. ");	
            }

            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit32E1 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit32E1)new Posit16E2(1.0-(1.0/(i+1))), new Posit32E1((double) new Posit16E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit32E1 has failed. ");	
            }
    
            Assert.AreEqual((Posit32E2)new Posit16E2(Posit16E2.NaNBitMask, true), new Posit32E2( Posit32E2.NaNBitMask, true));	
            for(var i = 0; i < 6400; i++){
                //System.Console.WriteLine("Posit32E2 : " + 0.01*i*i*i*3 + " i: " + i );
                Assert.AreEqual(((Posit32E2)new Posit16E2(0.01*i*i*i*3 )), new Posit32E2((double) new Posit16E2(0.01*i*i*i*3)), "Converting value " + (0.01*i*i*i*3) + "to Posit32E2 has failed. ");	
            }

            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit32E2 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit32E2)new Posit16E2(1.0-(1.0/(i+1))), new Posit32E2((double) new Posit16E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit32E2 has failed. ");	
            }
    
            Assert.AreEqual((Posit32E3)new Posit16E2(Posit16E2.NaNBitMask, true), new Posit32E3( Posit32E3.NaNBitMask, true));	
            for(var i = 0; i < 6400; i++){
                //System.Console.WriteLine("Posit32E3 : " + 0.01*i*i*i*4 + " i: " + i );
                Assert.AreEqual(((Posit32E3)new Posit16E2(0.01*i*i*i*4 )), new Posit32E3((double) new Posit16E2(0.01*i*i*i*4)), "Converting value " + (0.01*i*i*i*4) + "to Posit32E3 has failed. ");	
            }

            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit32E3 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit32E3)new Posit16E2(1.0-(1.0/(i+1))), new Posit32E3((double) new Posit16E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit32E3 has failed. ");	
            }
    
            Assert.AreEqual((Posit32E4)new Posit16E2(Posit16E2.NaNBitMask, true), new Posit32E4( Posit32E4.NaNBitMask, true));	
            for(var i = 0; i < 6400; i++){
                //System.Console.WriteLine("Posit32E4 : " + 0.01*i*i*i*5 + " i: " + i );
                Assert.AreEqual(((Posit32E4)new Posit16E2(0.01*i*i*i*5 )), new Posit32E4((double) new Posit16E2(0.01*i*i*i*5)), "Converting value " + (0.01*i*i*i*5) + "to Posit32E4 has failed. ");	
            }

            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit32E4 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit32E4)new Posit16E2(1.0-(1.0/(i+1))), new Posit32E4((double) new Posit16E2( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit32E4 has failed. ");	
            }
            }
    }
}
