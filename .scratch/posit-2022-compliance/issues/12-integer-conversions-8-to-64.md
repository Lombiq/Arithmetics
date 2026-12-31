# 12: Complete 8-64-bit integer conversions

**What to build:** Bidirectional conversions between standard posits and signed/unsigned 8-, 16-, 32-, and 64-bit integers under section 6.4.

**Blocked by:** 03: Correct rounding and standard precision conversions.

**Status:** done

- [x] Cover E2 8/16/32 and Posit32 without narrowing wide inputs through smaller intermediates.
- [x] Implement corrected 32-bit integer conversion algorithms once for Posit32 and Posit32E2; retain constructor/operator signature differences only as explicit adapters to the shared numerical logic.
- [x] Record and justify the integer rounding interpretation against the standard before implementation; flag unresolved ambiguity instead of guessing.
- [x] Every integer MSB-only input maps to NaR, including unsigned input; NaR or out-of-range posit output maps to the target MSB-only sentinel after rounding/range checking.
- [x] Check exact independent expectations for all 8-bit integer inputs, posit8/16 conversion inputs, signed/unsigned extrema, ties, and range transitions.
- [x] Supply bounded raw-integer hardware entry points, independent CPU numerical checks and Hastlayer transformation for every width/direction.
- [ ] Supply synthesis evidence and independent simulated/device numerical checks for every width/direction (deferred to ticket 56).
- [x] Document intentional differences from historical truncation/saturation and update generation, compatibility tests, and coverage mapping.

## Comments

- **Pre-implementation contract:** Read the original [Posit Standard (2022)](https://posithub.org/docs/posit_standard-2.pdf),
  definitions (p. 5) and rendered sections 3.1-3.3 (pp. 6-7), 4 (p. 8), 5.1-5.4 (p. 9) and 6.4 (p. 12).
  For E2 posit8/16/32 and Posit32, test the original signed or unsigned 8/16/32/64-bit integer representation
  before widening: MSB alone means NaR. Otherwise round the exact integer once per 4.1 (preserve zero and exact
  values, clamp finite overflow to signed maxPos, use the appended-one threshold and even encoding on ties).
  Mixed `int` operators still convert first, then perform one separately rounded operation (4.3).
- **Integer rounding interpretation:** Section 6.4 says "after rounding" without naming a mode for integer output.
  Section 4.1 defines rounding *to a posit*, not selection of an integer. Use 5.2 `nearestInt`, the standard's
  nearest-integer operation (ties to even integer, not even posit encoding). This is exact: by 3.2-3.3 nonintegral
  posits have spacing at most one half and both bounding integers are representable; already integral inputs do
  not change. Then test the target range. NaR or a rounded result outside it returns the target MSB alone;
  e.g. -0.5 converts to unsigned zero, -0.75 to the sentinel. An in-range result can itself have sentinel bits.
- Independent checks will use exact signed-field dyadics with integer quotient/remainder and the section 4.1
  rational oracle, exhausting 8-bit integer and posit8/16 inputs and probing both sides of ties, sentinels,
  regime and range transitions, wide extrema and seeded cases, including raw-memory entry points.
- **Implementation and bounds:** `PositTemplate.tt` emits identical `FromIntegerBits` and `ToIntegerBits` bodies
  for both 32-bit types. The adapters use the original width's unsigned bits and sign mask. After zero and
  sentinel checks the magnitude is nonzero, so normalization takes at most 63 shifts. `AppendE2Rounding` packs
  the exact leading 64 bits with scale 0-63; shifting the fraction by one plus at most 17 regime bits can
  discard only bits below the U1 bit (position 32 or higher). The low-half sticky test retains their OR.
  Rounding the magnitude then negating is symmetric: two's complement reverses adjacent encodings, preserves
  parity and maps the extended U1 boundary to the reflected boundary.
- `AppendE2OperandDecoding` needs at most n-1 regime shifts. Negative scales compare with half; scales >= 64
  are necessarily out of range. Otherwise top alignment yields the integer and an exact 63-bit fractional
  remainder. Rounding cannot overflow the word: at scale 63 the at-most-27 fraction bits are already integral.
  The signed minimum and the negative out-of-range sentinel have identical bits. Width-specific casts and
  `IConvertible` methods agree. The original `int` arithmetic adapters are unchanged; tests compare all four
  operators to the separately rounded integer followed by the independent binary oracle.
- **Evidence:** `PositIntegerReference` uses `PositRoundingReference.Round` and the exact `BigInteger.DivRem`
  calculation shared with `PositUnaryReference`. Cases include both signs around powers and extended U1 ties,
  the 64-bit low sticky bit, all 8-bit patterns, all posit8/16 patterns and 32-bit half-integer and range
  boundaries. `PositIntegerConversionCalculator` transforms four 21-cell entry points with inlining disabled
  to share one pair of machines per type across the eight formats. CPU outputs are checked against the same
  independent vectors. Vendor synthesis, HDL simulation, device comparisons and hardware-dependent dynamic
  tests remain open for ticket 56; CPU and generated HDL are not numerical hardware evidence.
- **Approval audit after integrating ticket 30:** The new Catapult sample contains all 32 typed constructors,
  32 explicit casts and four kernel pairs. Both 32-bit kernel bodies match exactly after type and local
  identifier substitution, in generated C# (no substitution needed) and VHDL. The existing Posit32 sample
  inlines the kernels when enabled. Its state-machine count drops from 48 to 33, or 115 to 58 without
  inlining, as the old unsigned constructor and field/assembly helpers leave the call graph. Fused drops
  from 51 to 50 across its two transforms. Of the retained machines only the `int` constructor and cast
  bodies change beyond renaming (constructor alone in Fused). This holds on Catapult and both Xilinx targets.
  The numeric arm of the `(bits, fromBitMask)` constructor also changes which methods the transformer sees
  before pruning. Ten other snapshots (addition, comparison, division, multiplication, precision, sqrt, unary
  and three advanced) match their entire prior text under bijective local identifier renaming; no changed
  arithmetic or control flow there. The sequential identifiers come from `VerificationTestHashProvider`.
- **Integrated verification:** SDK 10.0.405, two forced implementation/test T4 passes (34/34 SHA-256 hashes
  identical), Arithmetics 406/406, VHDL 69/69, NuGet Debug 1/1. The SDK Debug rebuild and NuGet Release
  build both passed with analyzers enabled and zero warnings or errors.
