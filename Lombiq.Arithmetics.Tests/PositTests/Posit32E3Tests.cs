using Xunit;

using Assert = Lombiq.Arithmetics.Tests.CompatibilityAssert;

namespace Lombiq.Arithmetics.Tests
{
    public class Posit32E3Tests
    {
        [Fact]
        public void ComparisonsUseSignedEncodingOrder()
        {
            uint[] bits =
            [
                0, 1, Posit32E3.MaxValueBitMask, Posit32E3.NaRBitMask,
                Posit32E3.NaRBitMask + 1, uint.MaxValue,
            ];
            foreach (var leftBits in bits)
            {
                foreach (var rightBits in bits)
                {
                    var left = new Posit32E3(leftBits, fromBitMask: true);
                    var right = new Posit32E3(rightBits, fromBitMask: true);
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
        public void UnaryOperationsPreserveParameterizedFormats()
        {
            var zero = new Posit32E3(0, fromBitMask: true);
            var one = new Posit32E3(Posit32E3.FirstRegimeBitBitMask, fromBitMask: true);
            var nar = new Posit32E3(Posit32E3.NaRBitMask, fromBitMask: true);
            var maximum = new Posit32E3(Posit32E3.MaxValueBitMask, fromBitMask: true);
            var half = new Posit32E3((uint)(Posit32E3.FirstRegimeBitBitMask -
                (1 << (32 - 3 - 3))), fromBitMask: true);
            Xunit.Assert.Equal(zero, Posit32E3.NearestInt(half));
            Xunit.Assert.Equal(zero, Posit32E3.NearestInt(-half));
            Xunit.Assert.Equal(one, Posit32E3.Ceiling(half));
            Xunit.Assert.Equal(-one, Posit32E3.Floor(-half));
            Xunit.Assert.Equal(maximum, Posit32E3.Floor(maximum));
            Xunit.Assert.Equal(maximum, Posit32E3.Ceiling(maximum));
            Xunit.Assert.Equal(maximum, Posit32E3.NearestInt(maximum));
            Xunit.Assert.Equal(one, Posit32E3.Sign(maximum));
            Xunit.Assert.Equal(-one, Posit32E3.Sign(-maximum));
            Xunit.Assert.Equal(nar, Posit32E3.Sign(nar));
            Xunit.Assert.Equal(nar, Posit32E3.Next(maximum));
            Xunit.Assert.Equal(maximum, Posit32E3.Prior(nar));
            Xunit.Assert.Equal(nar, Posit32E3.Negate(nar));
            Xunit.Assert.Equal(maximum, Posit32E3.Abs(-maximum));
        }

        [Fact]
        public void Posit32E3_IntConversionIsCorrect()
        {
            Assert.AreEqual(new Posit32E3(0).PositBits, 0);
            Assert.AreEqual((int)new Posit32E3(1), 1);
            Assert.AreEqual((int)new Posit32E3(-1), -1);
            Assert.AreEqual((int)new Posit32E3(3), 3);
            Assert.AreEqual((int)new Posit32E3(-3), -3);
            Assert.AreEqual((int)new Posit32E3(8), 8);
            Assert.AreEqual((int)new Posit32E3(-16), -16);
            Assert.AreEqual((int)new Posit32E3(1024), 1024);
            
            Assert.AreEqual((int)new Posit32E3(-1024), -1024);

            Assert.AreEqual((int)new Posit32E3(int.MaxValue), 2147483647);
            Assert.AreEqual((int)new Posit32E3(int.MinValue), -2147483648);
            Assert.AreEqual((int)new Posit32E3(100), 100);						
        }

        [Fact]
        public void Posit32E3_FloatConversionIsCorrect()
        {
            Xunit.Assert.True(new Posit32E3(float.NegativeInfinity).IsNaR());
            Xunit.Assert.True(new Posit32E3(-0.0F).IsZero());
            Assert.AreEqual(new Posit32E3((float)0.0).PositBits, 0);
            
            Assert.AreEqual((float)new Posit32E3((float)1.0), 1);
            Assert.AreEqual((float)new Posit32E3((float)2.0), 2);
            Assert.AreEqual((float)new Posit32E3((float)0.5), 0.5);
            Assert.AreEqual((float)new Posit32E3((float)0.0625), 0.0625);

            Assert.AreEqual((float)new Posit32E3((float)0.09375), 0.09375);
            Assert.AreEqual((float)new Posit32E3((float)1.5), 1.5);
            Assert.AreEqual((float)new Posit32E3((float)-0.09375),- 0.09375);
            Assert.AreEqual((float)new Posit32E3((float)-1.5), -1.5);
            Assert.AreEqual((float)new Posit32E3((float)6), 6);
            Assert.AreEqual((float)new Posit32E3((float)-6), -6);
            Assert.AreEqual((float)new Posit32E3((float) 1.76684706477838E+72),float.NaN);
            Assert.AreEqual((float)new Posit32E3((float) -1.76684706477838E+72),float.NaN);
               			
            }

        [Fact]
        public void Posit32E3_DoubleConversionIsCorrect()
        {
            Xunit.Assert.True(new Posit32E3(double.NaN).IsNaR());
            Xunit.Assert.True(new Posit32E3(-0.0).IsZero());
            Assert.AreEqual((double)new Posit32E3(0.0).PositBits, 0);
            
            Assert.AreEqual(new Posit32E3(double.Epsilon), new Posit32E3(Posit32E3.MinPositiveValueBitMask, true));

            Assert.AreEqual((double)new Posit32E3(1.0), 1.0);
            Assert.AreEqual((double)new Posit32E3(2.0), 2);
            Assert.AreEqual((double)new Posit32E3(0.5), 0.5);
            Assert.AreEqual((double)new Posit32E3(0.0625), 0.0625);

            Assert.AreEqual((double)new Posit32E3(0.09375), 0.09375);
            Assert.AreEqual((double)new Posit32E3(1.5), 1.5);
            Assert.AreEqual((double)new Posit32E3(-0.09375),-0.09375);
            Assert.AreEqual((double)new Posit32E3(-1.5), -1.5);
            Assert.AreEqual((double)new Posit32E3(6), 6);
            Assert.AreEqual((double)new Posit32E3(-6), -6);
            Assert.AreEqual((float)(double)new Posit32E3( 1.76684706477838E+72),(float)1.76684706477838E+72);
            Assert.AreEqual((float)(double)new Posit32E3( -1.76684706477838E+72),(float)-1.76684706477838E+72);			
        }
        
        [Fact]
        public void Posit32E3_AdditionIsCorrectForPositives()
        {
            var posit1 = new Posit32E3(1);

            for (var i = 1; i < 1000; i++)
            {
                posit1 += 1;
            }
            Assert.AreEqual(((uint)posit1), (uint)new Posit32E3(1000));
        }

        [Fact]
        public void Posit32E3_AdditionIsCorrectForNegatives()
        {
            var posit1 = new Posit32E3(-500);

            for (var i = 1; i < 1000; i++)
            {
                posit1 += 1;
            }
            Assert.AreEqual(((uint)posit1), (uint)new Posit32E3(499));
        }

        [Fact]
        public void Posit32E3_AdditionIsCorrectForReals()
        {
            var posit1 = new Posit32E3(0.015625);
            var posit2 = posit1 + posit1;
            Assert.AreEqual(posit2, new Posit32E3(0.03125));
            Assert.AreEqual((posit1-posit2), new Posit32E3(-0.015625));
            Assert.AreEqual((new Posit32E3(1) - new Posit32E3(0.1)), new Posit32E3(0.9));
            
            Assert.AreEqual((new Posit32E3(10.015625) - new Posit32E3(0.015625)), new Posit32E3(10));
            Assert.AreEqual((new Posit32E3(127.5) + new Posit32E3(127.5)), new Posit32E3(255));
            Assert.AreEqual((new Posit32E3(-16.625) + new Posit32E3(21.875)), new Posit32E3(-16.625 + 21.875));
            Assert.AreEqual((new Posit32E3(0.00001) + new Posit32E3(100)), new Posit32E3(100.00001));  					
        }	

        [Fact]
        public void Posit32E3_MultiplicationIsCorrect()
        {
             var posit1 = new Posit32E3(1);
             Assert.AreEqual((posit1 * new Posit32E3(0.015625)), new Posit32E3(0.015625));
             Assert.AreEqual((posit1 * new Posit32E3(256)), new Posit32E3(256));
             Assert.AreEqual((-posit1 * new Posit32E3(3)), new Posit32E3(-3));
             Assert.AreEqual((new Posit32E3(2) * new Posit32E3(0.015625)), new Posit32E3(0.03125));
             Assert.AreEqual((new Posit32E3(4) * new Posit32E3(16)), new Posit32E3(64));
             Assert.AreEqual((new Posit32E3(-3) * new Posit32E3(-4)), new Posit32E3(12));
            
        	 Assert.AreEqual((new Posit32E3(127.5) * new Posit32E3(2)), new Posit32E3(255));
             Assert.AreEqual((new Posit32E3(-16.625) * new Posit32E3(-4)), new Posit32E3(66.5));        Assert.AreEqual((new Posit32E3(100) * new Posit32E3(0.9)), new Posit32E3(90));
             Assert.AreEqual((new Posit32E3(-0.95) * new Posit32E3(-10000)), new Posit32E3(9500));
             Assert.AreEqual((new Posit32E3(-0.995) * new Posit32E3(100000)), new Posit32E3(-99500));  					
        }	

        [Fact]
        public void Posit32E3_DivisionIsCorrect()
        {
             var posit1 = new Posit32E3(1);
             Assert.AreEqual((posit1 / new Posit32E3(0)), new Posit32E3(Posit32E3.NaNBitMask, true));
             Assert.AreEqual((new Posit32E3(0.015625) / posit1), new Posit32E3(0.015625));
             Assert.AreEqual((new Posit32E3(256) / posit1), new Posit32E3(256));
             Assert.AreEqual((new Posit32E3(3) / -posit1), new Posit32E3(-3));
             Assert.AreEqual((new Posit32E3(0.03125) / new Posit32E3(2)), new Posit32E3(0.015625));
             Assert.AreEqual((new Posit32E3(64) / new Posit32E3(16)), new Posit32E3(4));
             Assert.AreEqual((new Posit32E3(12) / new Posit32E3(-4)), new Posit32E3(-3));
            
             Assert.AreEqual((new Posit32E3(252) / new Posit32E3(2)), new Posit32E3(126));
             Assert.AreEqual((new Posit32E3(66.5) / new Posit32E3(-4)), new Posit32E3(-16.625));
             Assert.AreEqual((new Posit32E3(90) / new Posit32E3(0.9)), new Posit32E3(100));
             Assert.AreEqual((new Posit32E3(9200)  / new Posit32E3(-10000)), new Posit32E3(-0.92));
             Assert.AreEqual((new Posit32E3(-80800) / new Posit32E3(1000)), new Posit32E3(-80.80));  
         }	

        [Fact]
        public void Posit32E3_SqrtIsCorrect()
        {
             var posit1 = new Posit32E3(1);
             Assert.AreEqual(Posit32E3.Sqrt(posit1), posit1);
             Assert.AreEqual(Posit32E3.Sqrt(-posit1), new Posit32E3(Posit32E3.NaNBitMask, true));
     
             Assert.AreEqual((Posit32E3.Sqrt(new Posit32E3(4))), new Posit32E3(2));
             Assert.AreEqual((Posit32E3.Sqrt(new Posit32E3(64))), new Posit32E3(8));
             Assert.AreEqual((Posit32E3.Sqrt(new Posit32E3(0.25))), new Posit32E3(0.5));
             
             Assert.AreEqual((Posit32E3.Sqrt(new Posit32E3(100))), new Posit32E3(10));
             Assert.AreEqual((Posit32E3.Sqrt(new Posit32E3(144))), new Posit32E3(12));
             Assert.AreEqual((Posit32E3.Sqrt(new Posit32E3(896))), new Posit32E3(29.9332590942));
                         
             Assert.AreEqual((Posit32E3.Sqrt(new Posit32E3(10000))), new Posit32E3(100));			
             Assert.AreEqual((Posit32E3.Sqrt(new Posit32E3(999936))), new Posit32E3(999.967999));
                     }
        
        [Fact]
        public void Posit32E3_FusedSumIsCorrect()
        {
            //System.Console.WriteLine("Posit32E3 " +  Posit32E3.QuireSize + " fs: "+  Posit32E3.QuireFractionSize);
            var positArray = new Posit32E3[257];
            positArray[0] = new Posit32E3(-64);
            for(var i=1; i <= 256; i++) positArray[i] = new Posit32E3(0.5);          
            
            Assert.AreEqual(Posit32E3.FusedSum(positArray).PositBits, new Posit32E3(64).PositBits);

            positArray[2] = new Posit32E3(Posit32E3.NaNBitMask, true);
            Assert.AreEqual(Posit32E3.FusedSum(positArray).PositBits, positArray[2].PositBits);

            var positArray2 = new Posit32E3[1281];
            positArray2[0] = new Posit32E3(0);
            for(var i=1; i <= 1280; i++) positArray2[i] = new Posit32E3(0.1);
            Assert.AreEqual(Posit32E3.FusedSum(positArray2).PositBits, new Posit32E3(128).PositBits);
        }

        [Fact]
        public void Posit32E3_FusedDotProductIsCorrect()
        {
            var positArray1 = new Posit32E3[3];
            var positArray2 = new Posit32E3[3];
            positArray1[0] = new Posit32E3(1);
            positArray1[1] = new Posit32E3(2);
            positArray1[2] = new Posit32E3(3);

            positArray2[0] = new Posit32E3(1);
            positArray2[1] = new Posit32E3(2);
            positArray2[2] = new Posit32E3(4);
            Assert.AreEqual(Posit32E3.FusedDotProduct(positArray1, positArray2).PositBits, new Posit32E3(17).PositBits);

            var positArray3 = new Posit32E3[3];
            positArray3[0] = new Posit32E3(-1);
            positArray3[1] = new Posit32E3(2);
            positArray3[2] = new Posit32E3(-100);
            Assert.AreEqual(Posit32E3.FusedDotProduct(positArray1, positArray3), new Posit32E3(-297));

             var positArray4 = new Posit32E3[3];
            positArray4[0] = new Posit32E3(-1);
            positArray4[1] = new Posit32E3(2);
            positArray4[2] = new Posit32E3(Posit32E3.MaxValueBitMask, true);
            Assert.AreEqual(Posit32E3.FusedDotProduct(positArray1, positArray4), new Posit32E3(Posit32E3.MaxValueBitMask, true));
        }

        [Fact]
        public void Posit32E3_ConversionToOtherEnvsIsCorrect()
        {

            Assert.AreEqual((Posit8E0)new Posit32E3(Posit32E3.NaNBitMask, true), new Posit8E0( Posit8E0.NaNBitMask, true));	
            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit8E0 : " + 0.01*i*i*i*1 + " i: " + i );
                Assert.AreEqual(((Posit8E0)new Posit32E3(0.01*i*i*i*1 )), new Posit8E0((double) new Posit32E3(0.01*i*i*i*1)), "Converting value " + (0.01*i*i*i*1) + "to Posit8E0 has failed. ");	
            }

            for(var i = 0; i < 800; i++){
                //System.Console.WriteLine("Posit8E0 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit8E0)new Posit32E3(1.0-(1.0/(i+1))), new Posit8E0((double) new Posit32E3( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit8E0 has failed. ");	
            }
    
            Assert.AreEqual((Posit8E1)new Posit32E3(Posit32E3.NaNBitMask, true), new Posit8E1( Posit8E1.NaNBitMask, true));	
            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit8E1 : " + 0.01*i*i*i*2 + " i: " + i );
                Assert.AreEqual(((Posit8E1)new Posit32E3(0.01*i*i*i*2 )), new Posit8E1((double) new Posit32E3(0.01*i*i*i*2)), "Converting value " + (0.01*i*i*i*2) + "to Posit8E1 has failed. ");	
            }

            for(var i = 0; i < 800; i++){
                //System.Console.WriteLine("Posit8E1 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit8E1)new Posit32E3(1.0-(1.0/(i+1))), new Posit8E1((double) new Posit32E3( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit8E1 has failed. ");	
            }
    
            Assert.AreEqual((Posit8E2)new Posit32E3(Posit32E3.NaNBitMask, true), new Posit8E2( Posit8E2.NaNBitMask, true));	
            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit8E2 : " + 0.01*i*i*i*3 + " i: " + i );
                Assert.AreEqual(((Posit8E2)new Posit32E3(0.01*i*i*i*3 )), new Posit8E2((double) new Posit32E3(0.01*i*i*i*3)), "Converting value " + (0.01*i*i*i*3) + "to Posit8E2 has failed. ");	
            }

            for(var i = 0; i < 800; i++){
                //System.Console.WriteLine("Posit8E2 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit8E2)new Posit32E3(1.0-(1.0/(i+1))), new Posit8E2((double) new Posit32E3( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit8E2 has failed. ");	
            }
    
            Assert.AreEqual((Posit8E3)new Posit32E3(Posit32E3.NaNBitMask, true), new Posit8E3( Posit8E3.NaNBitMask, true));	
            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit8E3 : " + 0.01*i*i*i*4 + " i: " + i );
                Assert.AreEqual(((Posit8E3)new Posit32E3(0.01*i*i*i*4 )), new Posit8E3((double) new Posit32E3(0.01*i*i*i*4)), "Converting value " + (0.01*i*i*i*4) + "to Posit8E3 has failed. ");	
            }

            for(var i = 0; i < 800; i++){
                //System.Console.WriteLine("Posit8E3 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit8E3)new Posit32E3(1.0-(1.0/(i+1))), new Posit8E3((double) new Posit32E3( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit8E3 has failed. ");	
            }
    
            Assert.AreEqual((Posit8E4)new Posit32E3(Posit32E3.NaNBitMask, true), new Posit8E4( Posit8E4.NaNBitMask, true));	
            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit8E4 : " + 0.01*i*i*i*5 + " i: " + i );
                Assert.AreEqual(((Posit8E4)new Posit32E3(0.01*i*i*i*5 )), new Posit8E4((double) new Posit32E3(0.01*i*i*i*5)), "Converting value " + (0.01*i*i*i*5) + "to Posit8E4 has failed. ");	
            }

            for(var i = 0; i < 800; i++){
                //System.Console.WriteLine("Posit8E4 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit8E4)new Posit32E3(1.0-(1.0/(i+1))), new Posit8E4((double) new Posit32E3( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit8E4 has failed. ");	
            }
    
            Assert.AreEqual((Posit16E0)new Posit32E3(Posit32E3.NaNBitMask, true), new Posit16E0( Posit16E0.NaNBitMask, true));	
            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit16E0 : " + 0.01*i*i*i*1 + " i: " + i );
                Assert.AreEqual(((Posit16E0)new Posit32E3(0.01*i*i*i*1 )), new Posit16E0((double) new Posit32E3(0.01*i*i*i*1)), "Converting value " + (0.01*i*i*i*1) + "to Posit16E0 has failed. ");	
            }

            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit16E0 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit16E0)new Posit32E3(1.0-(1.0/(i+1))), new Posit16E0((double) new Posit32E3( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit16E0 has failed. ");	
            }
    
            Assert.AreEqual((Posit16E1)new Posit32E3(Posit32E3.NaNBitMask, true), new Posit16E1( Posit16E1.NaNBitMask, true));	
            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit16E1 : " + 0.01*i*i*i*2 + " i: " + i );
                Assert.AreEqual(((Posit16E1)new Posit32E3(0.01*i*i*i*2 )), new Posit16E1((double) new Posit32E3(0.01*i*i*i*2)), "Converting value " + (0.01*i*i*i*2) + "to Posit16E1 has failed. ");	
            }

            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit16E1 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit16E1)new Posit32E3(1.0-(1.0/(i+1))), new Posit16E1((double) new Posit32E3( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit16E1 has failed. ");	
            }
    
            Assert.AreEqual((Posit16E2)new Posit32E3(Posit32E3.NaNBitMask, true), new Posit16E2( Posit16E2.NaNBitMask, true));	
            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit16E2 : " + 0.01*i*i*i*3 + " i: " + i );
                Assert.AreEqual(((Posit16E2)new Posit32E3(0.01*i*i*i*3 )), new Posit16E2((double) new Posit32E3(0.01*i*i*i*3)), "Converting value " + (0.01*i*i*i*3) + "to Posit16E2 has failed. ");	
            }

            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit16E2 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit16E2)new Posit32E3(1.0-(1.0/(i+1))), new Posit16E2((double) new Posit32E3( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit16E2 has failed. ");	
            }
    
            Assert.AreEqual((Posit16E3)new Posit32E3(Posit32E3.NaNBitMask, true), new Posit16E3( Posit16E3.NaNBitMask, true));	
            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit16E3 : " + 0.01*i*i*i*4 + " i: " + i );
                Assert.AreEqual(((Posit16E3)new Posit32E3(0.01*i*i*i*4 )), new Posit16E3((double) new Posit32E3(0.01*i*i*i*4)), "Converting value " + (0.01*i*i*i*4) + "to Posit16E3 has failed. ");	
            }

            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit16E3 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit16E3)new Posit32E3(1.0-(1.0/(i+1))), new Posit16E3((double) new Posit32E3( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit16E3 has failed. ");	
            }
    
            Assert.AreEqual((Posit16E4)new Posit32E3(Posit32E3.NaNBitMask, true), new Posit16E4( Posit16E4.NaNBitMask, true));	
            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit16E4 : " + 0.01*i*i*i*5 + " i: " + i );
                Assert.AreEqual(((Posit16E4)new Posit32E3(0.01*i*i*i*5 )), new Posit16E4((double) new Posit32E3(0.01*i*i*i*5)), "Converting value " + (0.01*i*i*i*5) + "to Posit16E4 has failed. ");	
            }

            for(var i = 0; i < 1600; i++){
                //System.Console.WriteLine("Posit16E4 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit16E4)new Posit32E3(1.0-(1.0/(i+1))), new Posit16E4((double) new Posit32E3( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit16E4 has failed. ");	
            }
    
            Assert.AreEqual((Posit32E0)new Posit32E3(Posit32E3.NaNBitMask, true), new Posit32E0( Posit32E0.NaNBitMask, true));	
            for(var i = 0; i < 6400; i++){
                //System.Console.WriteLine("Posit32E0 : " + 0.01*i*i*i*1 + " i: " + i );
                Assert.AreEqual(((Posit32E0)new Posit32E3(0.01*i*i*i*1 )), new Posit32E0((double) new Posit32E3(0.01*i*i*i*1)), "Converting value " + (0.01*i*i*i*1) + "to Posit32E0 has failed. ");	
            }

            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit32E0 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit32E0)new Posit32E3(1.0-(1.0/(i+1))), new Posit32E0((double) new Posit32E3( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit32E0 has failed. ");	
            }
    
            Assert.AreEqual((Posit32E1)new Posit32E3(Posit32E3.NaNBitMask, true), new Posit32E1( Posit32E1.NaNBitMask, true));	
            for(var i = 0; i < 6400; i++){
                //System.Console.WriteLine("Posit32E1 : " + 0.01*i*i*i*2 + " i: " + i );
                Assert.AreEqual(((Posit32E1)new Posit32E3(0.01*i*i*i*2 )), new Posit32E1((double) new Posit32E3(0.01*i*i*i*2)), "Converting value " + (0.01*i*i*i*2) + "to Posit32E1 has failed. ");	
            }

            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit32E1 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit32E1)new Posit32E3(1.0-(1.0/(i+1))), new Posit32E1((double) new Posit32E3( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit32E1 has failed. ");	
            }
    
            Assert.AreEqual((Posit32E2)new Posit32E3(Posit32E3.NaNBitMask, true), new Posit32E2( Posit32E2.NaNBitMask, true));	
            for(var i = 0; i < 6400; i++){
                //System.Console.WriteLine("Posit32E2 : " + 0.01*i*i*i*3 + " i: " + i );
                Assert.AreEqual(((Posit32E2)new Posit32E3(0.01*i*i*i*3 )), new Posit32E2((double) new Posit32E3(0.01*i*i*i*3)), "Converting value " + (0.01*i*i*i*3) + "to Posit32E2 has failed. ");	
            }

            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit32E2 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit32E2)new Posit32E3(1.0-(1.0/(i+1))), new Posit32E2((double) new Posit32E3( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit32E2 has failed. ");	
            }
    
            Assert.AreEqual((Posit32E4)new Posit32E3(Posit32E3.NaNBitMask, true), new Posit32E4( Posit32E4.NaNBitMask, true));	
            for(var i = 0; i < 6400; i++){
                //System.Console.WriteLine("Posit32E4 : " + 0.01*i*i*i*5 + " i: " + i );
                Assert.AreEqual(((Posit32E4)new Posit32E3(0.01*i*i*i*5 )), new Posit32E4((double) new Posit32E3(0.01*i*i*i*5)), "Converting value " + (0.01*i*i*i*5) + "to Posit32E4 has failed. ");	
            }

            for(var i = 0; i < 3200; i++){
                //System.Console.WriteLine("Posit32E4 : " + (1.0-(1.0/(i+1))) + " i: " + i );
                Assert.AreEqual((Posit32E4)new Posit32E3(1.0-(1.0/(i+1))), new Posit32E4((double) new Posit32E3( 1.0-(1.0/(i+1))) ), "Converting value " + (1.0-(1.0/(i+1))) + " to Posit32E4 has failed. ");	
            }
            }
    }
}
