# 16: Implement round-trip decimal formatting

**What to build:** Canonical posit-to-decimal output and .NET wrappers with hardware numerical formatting under section 6.3.

**Blocked by:** 15: Implement exact decimal parsing.

**Status:** done

- [x] Cover E2 8/16/32 and Posit32, including zero, signs, extremes, and the agreed NaR token.
- [x] Share the 32-bit numerical decimal formatter between Posit32 and Posit32E2; retain distinct ToString overloads/providers only as explicit wrappers around the common representation conversion.
- [x] Produce canonical text that parses to the same raw value; justify digit budgets against Table 2. Shortest possible strings are not required.
- [x] Format into bounded hardware buffers with explicit output length and explicit capacity failures; host allocation/culture adaptation cannot precompute the digits.
- [x] Exhaust posit8/16 canonical round trips and independently verify emitted decimal values; test posit32 boundaries and seeded raw values.
- [ ] Synthesize formatting kernels and check hardware-generated characters and statuses, not merely host formatting of hardware numbers.
- [x] Update formatting contracts, buffer documentation, generation, compatibility tests, and coverage matrix.

## Comments

- **Pre-implementation contract:** Read the original Posit Standard (2022), sections 2, 3.1-3.3 (pp. 5-7),
  4.1-4.3 (p. 8), 5.1 (p. 9) and 6.3/Table 2 (p. 12). For E2 8/16/32 and Posit32 emit `NaR`, `0` or
  the exact signed dyadic value as invariant fixed-point ASCII. No plus, exponent, redundant leading integer
  zeros or trailing fractional zeros. Table 2's 2/5/10 significant digits are round-trip minima, not limits.
  Retaining the complete terminating expansion eliminates decimal rounding and guarantees section 4.1's exact
  case on reparse, including signed minPos and maxPos. Every value is a multiple of 2^(-24/-56/-120)
  respectively. Below one, even `-0.` plus 120 places fits ticket 15's 128 cells; at or above one there
  are at most 37 integer and 27 fractional digits.
- Use one bounded numerical formatter for hardware and string adapters. Report length and status (0 success,
  2 insufficient/invalid capacity with zero length); localize punctuation or apply explicit .NET presentation
  formats only after generating the digits. Compare with independent `BigInteger` dyadics as well as reparsing
  all posit8/16 encodings and both posit32 surfaces at extremes, transitions and seeded raw inputs. Check
  `SimpleMemory` characters, lengths and errors, including exact-fit and undersized buffers.
- **Implementation:** `GenerateFormattingMembers` uses `AppendE2OperandDecoding` to supply a top-aligned
  significand and binary scale to a single `PositDecimal.Write`. At most 121 decimal shift-add steps build
  the integer coefficient. For fractions, stopping at the lowest set bit leaves an odd coefficient; up to
  120 exact halvings each append a 5. The 37+120 digit workspace and 128-cell output are bounded separately.
  `ToString` uses the resulting characters; only non-interchange display formats use a subsequent .NET
  binary64 presentation adapter (all inputs exactly representable). See [output contract](../../../Readme.md#decimal-output-2022-standard)
  and [coverage matrix](../coverage-matrix.md).
- **Evidence:** `PositDecimalReference.Format` uses the signed-field oracle and `BigInteger` powers of five.
  `PositDecimalFormattingTests` compare all characters and round trips on `PositUnaryReference.Inputs`
  (exhaustive 8/16, boundaries and seed 20220504 on both 32-bit surfaces). CPU `SimpleMemory` checks the
  same vectors at exact capacity and one cell short, plus invalid counts. All four entry points transform
  to one new Catapult approval. Checked shared writer, shifts, capacity and returned characters/length;
  the two 32-bit adapter processes match after type and bijective local renaming. Existing approvals unchanged.
  Two forced T4 passes matched all 34 outputs. SDK Debug analyzer rebuild and NuGet Release build clean;
  Arithmetics 464/464, VHDL 103/103, NuGetTest Debug 1/1.
- **Deferred to ticket 56:** FPGA synthesis, resource/latency measurements, HDL simulation and device checks
  of emitted characters, lengths and statuses against the independent vectors. Generated HDL is not device evidence.
