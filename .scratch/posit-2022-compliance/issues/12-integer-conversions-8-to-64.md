# 12: Complete 8-64-bit integer conversions

**What to build:** Bidirectional conversions between standard posits and signed/unsigned 8-, 16-, 32-, and 64-bit integers under section 6.4.

**Blocked by:** 03: Correct rounding and standard precision conversions.

**Status:** ready-for-agent

- [ ] Cover E2 8/16/32 and Posit32 without narrowing wide inputs through smaller intermediates.
- [ ] Implement corrected 32-bit integer conversion algorithms once for Posit32 and Posit32E2; retain constructor/operator signature differences only as explicit adapters to the shared numerical logic.
- [ ] Record and justify the integer rounding interpretation against the standard before implementation; flag unresolved ambiguity instead of guessing.
- [ ] Every integer MSB-only input maps to NaR, including unsigned input; NaR or out-of-range posit output maps to the target MSB-only sentinel after rounding/range checking.
- [ ] Check exact independent expectations for all 8-bit integer inputs, posit8/16 conversion inputs, signed/unsigned extrema, ties, and range transitions.
- [ ] Supply bounded raw-integer hardware entry points, synthesis evidence, and independent numerical hardware checks for every width/direction.
- [ ] Document intentional differences from historical truncation/saturation and update generation, compatibility tests, and coverage mapping.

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
