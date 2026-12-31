using Xunit;

using Assert = Lombiq.Arithmetics.Tests.CompatibilityAssert;

namespace Lombiq.Arithmetics.Tests
{
    public class Posit16E1Tests
    {
        [Fact]
        public void ComparisonsUseSignedEncodingOrder()
        {
            ushort[] bits =
            [
                0, 1, Posit16E1.MaxValueBitMask, Posit16E1.NaRBitMask,
                Posit16E1.NaRBitMask + 1, ushort.MaxValue,
            ];
            foreach (var leftBits in bits)
            {
                foreach (var rightBits in bits)
                {
                    var left = new Posit16E1(leftBits, fromBitMask: true);
                    var right = new Posit16E1(rightBits, fromBitMask: true);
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
        public void UnaryOperationsPreserveParameterizedFormats()
        {
            var zero = new Posit16E1(0, fromBitMask: true);
            var one = new Posit16E1(Posit16E1.FirstRegimeBitBitMask, fromBitMask: true);
            var nar = new Posit16E1(Posit16E1.NaRBitMask, fromBitMask: true);
            var maximum = new Posit16E1(Posit16E1.MaxValueBitMask, fromBitMask: true);
            var half = new Posit16E1((ushort)(Posit16E1.FirstRegimeBitBitMask -
                (1 << (16 - 3 - 1))), fromBitMask: true);
            Xunit.Assert.Equal(zero, Posit16E1.NearestInt(half));
            Xunit.Assert.Equal(zero, Posit16E1.NearestInt(-half));
            Xunit.Assert.Equal(one, Posit16E1.Ceiling(half));
            Xunit.Assert.Equal(-one, Posit16E1.Floor(-half));
            Xunit.Assert.Equal(maximum, Posit16E1.Floor(maximum));
            Xunit.Assert.Equal(maximum, Posit16E1.Ceiling(maximum));
            Xunit.Assert.Equal(maximum, Posit16E1.NearestInt(maximum));
            Xunit.Assert.Equal(one, Posit16E1.Sign(maximum));
            Xunit.Assert.Equal(-one, Posit16E1.Sign(-maximum));
            Xunit.Assert.Equal(nar, Posit16E1.Sign(nar));
            Xunit.Assert.Equal(nar, Posit16E1.Next(maximum));
            Xunit.Assert.Equal(maximum, Posit16E1.Prior(nar));
            Xunit.Assert.Equal(nar, Posit16E1.Negate(nar));
            Xunit.Assert.Equal(maximum, Posit16E1.Abs(-maximum));
        }

        [Fact]
        public void Posit16E1_IntConversionIsCorrect()
        {
            Assert.AreEqual(new Posit16E1(0).PositBits, 0);
            Assert.AreEqual((int)new Posit16E1(1), 1);
            Assert.AreEqual((int)new Posit16E1(-1), -1);
            Assert.AreEqual((int)new Posit16E1(3), 3);
            Assert.AreEqual((int)new Posit16E1(-3), -3);
            Assert.AreEqual((int)new Posit16E1(8), 8);
            Assert.AreEqual((int)new Posit16E1(-16), -16);
            Assert.AreEqual((int)new Posit16E1(1024), 1024);
                        Assert.AreEqual((ulong)new Posit16E1((ulong)268435455), 268435456U);
            
            Assert.AreEqual((int)new Posit16E1(-1024), -1024);

            Assert.AreEqual((int)new Posit16E1(int.MaxValue), 268435456);
            Assert.AreEqual((int)new Posit16E1(int.MinValue), -268435456);
            Assert.AreEqual((int)new Posit16E1(100), 100);						
        }

        [Fact]
        public void Posit16E1_FloatConversionIsCorrect()
        {
            Xunit.Assert.True(new Posit16E1(float.NegativeInfinity).IsNaR());
            Xunit.Assert.True(new Posit16E1(-0.0F).IsZero());
            Assert.AreEqual(new Posit16E1((float)0.0).PositBits, 0);
            
            Assert.AreEqual((float)new Posit16E1((float)1.0), 1);
            Assert.AreEqual((float)new Posit16E1((float)2.0), 2);
            Assert.AreEqual((float)new Posit16E1((float)0.5), 0.5);
            Assert.AreEqual((float)new Posit16E1((float)0.0625), 0.0625);

            Assert.AreEqual((float)new Posit16E1((float)0.09375), 0.09375);
            Assert.AreEqual((float)new Posit16E1((float)1.5), 1.5);
            Assert.AreEqual((float)new Posit16E1((float)-0.09375),- 0.09375);
            Assert.AreEqual((float)new Posit16E1((float)-1.5), -1.5);
            Assert.AreEqual((float)new Posit16E1((float)6), 6);
            Assert.AreEqual((float)new Posit16E1((float)-6), -6);
            Assert.AreEqual((float)new Posit16E1((float) 268435456),(float)268435456);
            Assert.AreEqual((float)new Posit16E1((float) -268435456),(float)-268435456);			
            }

        [Fact]
        public void Posit16E1_DoubleConversionIsCorrect()
        {
            Xunit.Assert.True(new Posit16E1(double.NaN).IsNaR());
            Xunit.Assert.True(new Posit16E1(-0.0).IsZero());
            Assert.AreEqual((double)new Posit16E1(0.0).PositBits, 0);
            
            Assert.AreEqual(new Posit16E1(double.Epsilon), new Posit16E1(Posit16E1.MinPositiveValueBitMask, true));

            Assert.AreEqual((double)new Posit16E1(1.0), 1.0);
            Assert.AreEqual((double)new Posit16E1(2.0), 2);
            Assert.AreEqual((double)new Posit16E1(0.5), 0.5);
            Assert.AreEqual((double)new Posit16E1(0.0625), 0.0625);

            Assert.AreEqual((double)new Posit16E1(0.09375), 0.09375);
            Assert.AreEqual((double)new Posit16E1(1.5), 1.5);
            Assert.AreEqual((double)new Posit16E1(-0.09375),-0.09375);
            Assert.AreEqual((double)new Posit16E1(-1.5), -1.5);
            Assert.AreEqual((double)new Posit16E1(6), 6);
            Assert.AreEqual((double)new Posit16E1(-6), -6);
            Assert.AreEqual((float)(double)new Posit16E1( 268435456),(float)268435456);
            Assert.AreEqual((float)(double)new Posit16E1( -268435456),(float)-268435456);			
        }
        
        [Fact]
        public void Posit16E1_AdditionIsCorrectForPositives()
        {
            var posit1 = new Posit16E1(1);

            for (var i = 1; i < 256; i++)
            {
                posit1 += 1;
            }
            Assert.AreEqual(((uint)posit1), (uint)new Posit16E1(256));
        }

        [Fact]
        public void Posit16E1_AdditionIsCorrectForNegatives()
        {
            var posit1 = new Posit16E1(-128);

            for (var i = 1; i < 256; i++)
            {
                posit1 += 1;
            }
            Assert.AreEqual(((uint)posit1), (uint)new Posit16E1(127));
        }

        [Fact]
        public void Posit16E1_AdditionIsCorrectForReals()
        {
            var posit1 = new Posit16E1(0.015625);
            var posit2 = posit1 + posit1;
            Assert.AreEqual(posit2, new Posit16E1(0.03125));
            Assert.AreEqual((posit1-posit2), new Posit16E1(-0.015625));
            Assert.AreEqual((new Posit16E1(1) - new Posit16E1(0.1)), new Posit16E1(0.9));
            
            Assert.AreEqual((new Posit16E1(10.015625) - new Posit16E1(0.015625)), new Posit16E1(10));
            Assert.AreEqual((new Posit16E1(127.5) + new Posit16E1(127.5)), new Posit16E1(255));
            Assert.AreEqual((new Posit16E1(-16.625) + new Posit16E1(21.875)), new Posit16E1(-16.625 + 21.875));
              					
        }	

        [Fact]
        public void Posit16E1_MultiplicationIsCorrect()
        {
             var posit1 = new Posit16E1(1);
             Assert.AreEqual((posit1 * new Posit16E1(0.015625)), new Posit16E1(0.015625));
             Assert.AreEqual((posit1 * new Posit16E1(256)), new Posit16E1(256));
             Assert.AreEqual((-posit1 * new Posit16E1(3)), new Posit16E1(-3));
             Assert.AreEqual((new Posit16E1(2) * new Posit16E1(0.015625)), new Posit16E1(0.03125));
             Assert.AreEqual((new Posit16E1(4) * new Posit16E1(16)), new Posit16E1(64));
             Assert.AreEqual((new Posit16E1(-3) * new Posit16E1(-4)), new Posit16E1(12));
            
        	 Assert.AreEqual((new Posit16E1(127.5) * new Posit16E1(2)), new Posit16E1(255));
             Assert.AreEqual((new Posit16E1(-16.625) * new Posit16E1(-4)), new Posit16E1(66.5));          					
        }	

        [Fact]
        public void Posit16E1_DivisionIsCorrect()
        {
             var posit1 = new Posit16E1(1);
             Assert.AreEqual((posit1 / new Posit16E1(0)), new Posit16E1(Posit16E1.NaNBitMask, true));
             Assert.AreEqual((new Posit16E1(0.015625) / posit1), new Posit16E1(0.015625));
             Assert.AreEqual((new Posit16E1(256) / posit1), new Posit16E1(256));
             Assert.AreEqual((new Posit16E1(3) / -posit1), new Posit16E1(-3));
             Assert.AreEqual((new Posit16E1(0.03125) / new Posit16E1(2)), new Posit16E1(0.015625));
             Assert.AreEqual((new Posit16E1(64) / new Posit16E1(16)), new Posit16E1(4));
             Assert.AreEqual((new Posit16E1(12) / new Posit16E1(-4)), new Posit16E1(-3));
            
             Assert.AreEqual((new Posit16E1(252) / new Posit16E1(2)), new Posit16E1(126));
             Assert.AreEqual((new Posit16E1(66.5) / new Posit16E1(-4)), new Posit16E1(-16.625));
               
         }	

        [Fact]
        public void Posit16E1_SqrtIsCorrect()
        {
             var posit1 = new Posit16E1(1);
             Assert.AreEqual(Posit16E1.Sqrt(posit1), posit1);
             Assert.AreEqual(Posit16E1.Sqrt(-posit1), new Posit16E1(Posit16E1.NaNBitMask, true));
     
             Assert.AreEqual((Posit16E1.Sqrt(new Posit16E1(4))), new Posit16E1(2));
             Assert.AreEqual((Posit16E1.Sqrt(new Posit16E1(64))), new Posit16E1(8));
             Assert.AreEqual((Posit16E1.Sqrt(new Posit16E1(0.25))), new Posit16E1(0.5));
             
             Assert.AreEqual((Posit16E1.Sqrt(new Posit16E1(100))), new Posit16E1(10));
             Assert.AreEqual((Posit16E1.Sqrt(new Posit16E1(144))), new Posit16E1(12));
             Assert.AreEqual((Posit16E1.Sqrt(new Posit16E1(896))), new Posit16E1(29.9332590942));
                         
                     }
        
        [Fact]
        public void Posit16E1_FusedSumIsCorrect()
        {
            //System.Console.WriteLine("Posit16E1 " +  Posit16E1.QuireSize + " fs: "+  Posit16E1.QuireFractionSize);
            var positArray = new Posit16E1[257];
            positArray[0] = new Posit16E1(-64);
            for(var i=1; i <= 256; i++) positArray[i] = new Posit16E1(0.5);          
            
            Assert.AreEqual(Posit16E1.FusedSum(positArray).PositBits, new Posit16E1(64).PositBits);

            positArray[2] = new Posit16E1(Posit16E1.NaNBitMask, true);
            Assert.AreEqual(Posit16E1.FusedSum(positArray).PositBits, positArray[2].PositBits);

            var positArray2 = new Posit16E1[1281];
            positArray2[0] = new Posit16E1(0);
            for(var i=1; i <= 1280; i++) positArray2[i] = new Posit16E1(0.1);
            Assert.AreEqual(Posit16E1.FusedSum(positArray2).PositBits, new Posit16E1(128).PositBits);
        }

        [Fact]
        public void Posit16E1_FusedDotProductIsCorrect()
        {
            var positArray1 = new Posit16E1[3];
            var positArray2 = new Posit16E1[3];
            positArray1[0] = new Posit16E1(1);
            positArray1[1] = new Posit16E1(2);
            positArray1[2] = new Posit16E1(3);

            positArray2[0] = new Posit16E1(1);
            positArray2[1] = new Posit16E1(2);
            positArray2[2] = new Posit16E1(4);
            Assert.AreEqual(Posit16E1.FusedDotProduct(positArray1, positArray2).PositBits, new Posit16E1(17).PositBits);

            var positArray3 = new Posit16E1[3];
            positArray3[0] = new Posit16E1(-1);
            positArray3[1] = new Posit16E1(2);
            positArray3[2] = new Posit16E1(-100);
            Assert.AreEqual(Posit16E1.FusedDotProduct(positArray1, positArray3), new Posit16E1(-297));

             var positArray4 = new Posit16E1[3];
            positArray4[0] = new Posit16E1(-1);
            positArray4[1] = new Posit16E1(2);
            positArray4[2] = new Posit16E1(Posit16E1.MaxValueBitMask, true);
            Assert.AreEqual(Posit16E1.FusedDotProduct(positArray1, positArray4), new Posit16E1(Posit16E1.MaxValueBitMask, true));
        }

        [Fact]
        public void Posit16E1_ConversionToOtherEnvsIsCorrect()
        {

            Assert.AreEqual((Posit8E0)new Posit16E1(Posit16E1.NaNBitMask, true), new Posit8E0( Posit8E0.NaNBitMask, true));	
            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit8E0 : " + 0.01*i*i*i*1 + " i: " + i );
                Assert.AreEqual(((Posit8E0)new Posit16E1(0.01*i*i*i*1 )), new Posit8E0((double) new Posit16E1(0.01*i*i*i*1)), "Converting value " + (0.01*i*i*i*1) + "to Posit8E0 has failed. ");	
            }

            for(var i = 0; i < 800; i++){
                //System.Console.WriteLine("Posit8E0 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit8E0)new Posit16E1(1.0-(1.0/(i+1))), new Posit8E0((double) new Posit16E1( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit8E0 has failed. ");	
            }
    
            Assert.AreEqual((Posit8E1)new Posit16E1(Posit16E1.NaNBitMask, true), new Posit8E1( Posit8E1.NaNBitMask, true));	
            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit8E1 : " + 0.01*i*i*i*2 + " i: " + i );
                Assert.AreEqual(((Posit8E1)new Posit16E1(0.01*i*i*i*2 )), new Posit8E1((double) new Posit16E1(0.01*i*i*i*2)), "Converting value " + (0.01*i*i*i*2) + "to Posit8E1 has failed. ");	
            }

            for(var i = 0; i < 800; i++){
                //System.Console.WriteLine("Posit8E1 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit8E1)new Posit16E1(1.0-(1.0/(i+1))), new Posit8E1((double) new Posit16E1( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit8E1 has failed. ");	
            }
    
            Assert.AreEqual((Posit8E2)new Posit16E1(Posit16E1.NaNBitMask, true), new Posit8E2( Posit8E2.NaNBitMask, true));	
            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit8E2 : " + 0.01*i*i*i*3 + " i: " + i );
                Assert.AreEqual(((Posit8E2)new Posit16E1(0.01*i*i*i*3 )), new Posit8E2((double) new Posit16E1(0.01*i*i*i*3)), "Converting value " + (0.01*i*i*i*3) + "to Posit8E2 has failed. ");	
            }

            for(var i = 0; i < 800; i++){
                //System.Console.WriteLine("Posit8E2 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit8E2)new Posit16E1(1.0-(1.0/(i+1))), new Posit8E2((double) new Posit16E1( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit8E2 has failed. ");	
            }
    
            Assert.AreEqual((Posit8E3)new Posit16E1(Posit16E1.NaNBitMask, true), new Posit8E3( Posit8E3.NaNBitMask, true));	
            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit8E3 : " + 0.01*i*i*i*4 + " i: " + i );
                Assert.AreEqual(((Posit8E3)new Posit16E1(0.01*i*i*i*4 )), new Posit8E3((double) new Posit16E1(0.01*i*i*i*4)), "Converting value " + (0.01*i*i*i*4) + "to Posit8E3 has failed. ");	
            }

            for(var i = 0; i < 800; i++){
                //System.Console.WriteLine("Posit8E3 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit8E3)new Posit16E1(1.0-(1.0/(i+1))), new Posit8E3((double) new Posit16E1( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit8E3 has failed. ");	
            }
    
            Assert.AreEqual((Posit8E4)new Posit16E1(Posit16E1.NaNBitMask, true), new Posit8E4( Posit8E4.NaNBitMask, true));	
            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit8E4 : " + 0.01*i*i*i*5 + " i: " + i );
                Assert.AreEqual(((Posit8E4)new Posit16E1(0.01*i*i*i*5 )), new Posit8E4((double) new Posit16E1(0.01*i*i*i*5)), "Converting value " + (0.01*i*i*i*5) + "to Posit8E4 has failed. ");	
            }

            for(var i = 0; i < 800; i++){
                //System.Console.WriteLine("Posit8E4 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit8E4)new Posit16E1(1.0-(1.0/(i+1))), new Posit8E4((double) new Posit16E1( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit8E4 has failed. ");	
            }
    
            Assert.AreEqual((Posit16E0)new Posit16E1(Posit16E1.NaNBitMask, true), new Posit16E0( Posit16E0.NaNBitMask, true));	
            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit16E0 : " + 0.01*i*i*i*1 + " i: " + i );
                Assert.AreEqual(((Posit16E0)new Posit16E1(0.01*i*i*i*1 )), new Posit16E0((double) new Posit16E1(0.01*i*i*i*1)), "Converting value " + (0.01*i*i*i*1) + "to Posit16E0 has failed. ");	
            }

            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit16E0 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit16E0)new Posit16E1(1.0-(1.0/(i+1))), new Posit16E0((double) new Posit16E1( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit16E0 has failed. ");	
            }
    
            Assert.AreEqual((Posit16E2)new Posit16E1(Posit16E1.NaNBitMask, true), new Posit16E2( Posit16E2.NaNBitMask, true));	
            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit16E2 : " + 0.01*i*i*i*3 + " i: " + i );
                Assert.AreEqual(((Posit16E2)new Posit16E1(0.01*i*i*i*3 )), new Posit16E2((double) new Posit16E1(0.01*i*i*i*3)), "Converting value " + (0.01*i*i*i*3) + "to Posit16E2 has failed. ");	
            }

            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit16E2 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit16E2)new Posit16E1(1.0-(1.0/(i+1))), new Posit16E2((double) new Posit16E1( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit16E2 has failed. ");	
            }
    
            Assert.AreEqual((Posit16E3)new Posit16E1(Posit16E1.NaNBitMask, true), new Posit16E3( Posit16E3.NaNBitMask, true));	
            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit16E3 : " + 0.01*i*i*i*4 + " i: " + i );
                Assert.AreEqual(((Posit16E3)new Posit16E1(0.01*i*i*i*4 )), new Posit16E3((double) new Posit16E1(0.01*i*i*i*4)), "Converting value " + (0.01*i*i*i*4) + "to Posit16E3 has failed. ");	
            }

            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit16E3 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit16E3)new Posit16E1(1.0-(1.0/(i+1))), new Posit16E3((double) new Posit16E1( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit16E3 has failed. ");	
            }
    
            Assert.AreEqual((Posit16E4)new Posit16E1(Posit16E1.NaNBitMask, true), new Posit16E4( Posit16E4.NaNBitMask, true));	
            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit16E4 : " + 0.01*i*i*i*5 + " i: " + i );
                Assert.AreEqual(((Posit16E4)new Posit16E1(0.01*i*i*i*5 )), new Posit16E4((double) new Posit16E1(0.01*i*i*i*5)), "Converting value " + (0.01*i*i*i*5) + "to Posit16E4 has failed. ");	
            }

            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit16E4 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit16E4)new Posit16E1(1.0-(1.0/(i+1))), new Posit16E4((double) new Posit16E1( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit16E4 has failed. ");	
            }
    
            Assert.AreEqual((Posit32E0)new Posit16E1(Posit16E1.NaNBitMask, true), new Posit32E0( Posit32E0.NaNBitMask, true));	
            for(var i = 0; i < 6400; i++){
                //System.Console.WriteLine("Posit32E0 : " + 0.01*i*i*i*1 + " i: " + i );
                Assert.AreEqual(((Posit32E0)new Posit16E1(0.01*i*i*i*1 )), new Posit32E0((double) new Posit16E1(0.01*i*i*i*1)), "Converting value " + (0.01*i*i*i*1) + "to Posit32E0 has failed. ");	
            }

            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit32E0 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit32E0)new Posit16E1(1.0-(1.0/(i+1))), new Posit32E0((double) new Posit16E1( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit32E0 has failed. ");	
            }
    
            Assert.AreEqual((Posit32E1)new Posit16E1(Posit16E1.NaNBitMask, true), new Posit32E1( Posit32E1.NaNBitMask, true));	
            for(var i = 0; i < 6400; i++){
                //System.Console.WriteLine("Posit32E1 : " + 0.01*i*i*i*2 + " i: " + i );
                Assert.AreEqual(((Posit32E1)new Posit16E1(0.01*i*i*i*2 )), new Posit32E1((double) new Posit16E1(0.01*i*i*i*2)), "Converting value " + (0.01*i*i*i*2) + "to Posit32E1 has failed. ");	
            }

            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit32E1 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit32E1)new Posit16E1(1.0-(1.0/(i+1))), new Posit32E1((double) new Posit16E1( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit32E1 has failed. ");	
            }
    
            Assert.AreEqual((Posit32E2)new Posit16E1(Posit16E1.NaNBitMask, true), new Posit32E2( Posit32E2.NaNBitMask, true));	
            for(var i = 0; i < 6400; i++){
                //System.Console.WriteLine("Posit32E2 : " + 0.01*i*i*i*3 + " i: " + i );
                Assert.AreEqual(((Posit32E2)new Posit16E1(0.01*i*i*i*3 )), new Posit32E2((double) new Posit16E1(0.01*i*i*i*3)), "Converting value " + (0.01*i*i*i*3) + "to Posit32E2 has failed. ");	
            }

            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit32E2 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit32E2)new Posit16E1(1.0-(1.0/(i+1))), new Posit32E2((double) new Posit16E1( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit32E2 has failed. ");	
            }
    
            Assert.AreEqual((Posit32E3)new Posit16E1(Posit16E1.NaNBitMask, true), new Posit32E3( Posit32E3.NaNBitMask, true));	
            for(var i = 0; i < 6400; i++){
                //System.Console.WriteLine("Posit32E3 : " + 0.01*i*i*i*4 + " i: " + i );
                Assert.AreEqual(((Posit32E3)new Posit16E1(0.01*i*i*i*4 )), new Posit32E3((double) new Posit16E1(0.01*i*i*i*4)), "Converting value " + (0.01*i*i*i*4) + "to Posit32E3 has failed. ");	
            }

            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit32E3 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit32E3)new Posit16E1(1.0-(1.0/(i+1))), new Posit32E3((double) new Posit16E1( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit32E3 has failed. ");	
            }
    
            Assert.AreEqual((Posit32E4)new Posit16E1(Posit16E1.NaNBitMask, true), new Posit32E4( Posit32E4.NaNBitMask, true));	
            for(var i = 0; i < 6400; i++){
                //System.Console.WriteLine("Posit32E4 : " + 0.01*i*i*i*5 + " i: " + i );
                Assert.AreEqual(((Posit32E4)new Posit16E1(0.01*i*i*i*5 )), new Posit32E4((double) new Posit16E1(0.01*i*i*i*5)), "Converting value " + (0.01*i*i*i*5) + "to Posit32E4 has failed. ");	
            }

            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit32E4 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit32E4)new Posit16E1(1.0-(1.0/(i+1))), new Posit32E4((double) new Posit16E1( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit32E4 has failed. ");	
            }
            }
    }
}
