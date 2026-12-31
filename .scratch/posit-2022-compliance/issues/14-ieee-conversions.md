# 14: Complete IEEE binary conversions

**What to build:** Bidirectional IEEE binary16/32/64 conversions for Half, float, and double under section 6.5.

**Blocked by:** 03: Correct rounding and standard precision conversions.

**Status:** done

- [x] Cover E2 8/16/32 and Posit32 with raw-bit hardware adapters for every source/target format.
- [x] Implement corrected 32-bit IEEE conversion algorithms once for Posit32 and Posit32E2; retain format-specific public constructors/operators only as adapters to shared logic.
- [x] Map every IEEE NaN/infinity to NaR, both IEEE zeros to posit zero, posit zero to positive IEEE zero, and NaR to a quiet NaN.
- [x] Correctly round finite values including subnormals, representable ties, overflow, and underflow; document nearest-even as the normal environment mode and match any other exposed modes.
- [x] Exhaust binary16 input encodings and small posit outputs; independently check binary32/64 boundaries and seeded raw encodings without production float-conversion helpers.
- [ ] Synthesize all conversion kernels and compare actual simulated/device raw encodings against independent expectations (deferred to ticket 56).
- [x] Update generation, public conversion documentation, extension regressions, and coverage matrix.

## Comments

- Ticket 02's independent oracle found that raw `0xFFFFFFFF` (-minPos) converts to twice the expected magnitude
  (`-2^-120`) in both `Posit32` and `Posit32E2`; correct this IEEE conversion boundary here, not in ticket 02.
- **Pre-implementation contract:** Read the original [Posit Standard (2022)](https://posithub.org/docs/posit_standard-2.pdf),
  definitions (p. 5), sections 3-4 (pp. 6-8), 5.1-5.2 (p. 9) and 6.5 (p. 12). For E2 posit8/16/32 and Posit32,
  convert binary16/32/64 directly. Both zeros become posit zero; either infinity and every NaN become NaR.
  Round each finite nonzero dyadic once per 4.1: preserve exact values, clamp to signed minPos/maxPos beyond
  the range, otherwise use the appended-one U1 threshold and even encoding on equality. In reverse, zero becomes
  positive zero, NaR a quiet NaN. Round finite values to nearest, ties to even (the only mode exposed), including
  gradual underflow, signed rounded zero and overflow to signed infinity. Check raw bits against independent
  exact dyadics with the section 4.1 oracle and IEEE nearest-even expectations; exhaust binary16 and posit8/16
  inputs, probe both signs around ties, range and regime transitions, -minPos, exceptions and seeded wide inputs.
- **Implementation and bounds:** `GenerateIeeeMembers` emits one `FromIeeeBits`/`ToIeeeBits` pair per type.
  `BitConverter` only reinterprets bits in the host adapters. Removing the fraction leaves at most 12 sign/exponent
  bits. Nonzero subnormals normalize in at most 52 shifts; the full significand fits in 53 bits. After clamping,
  `AppendE2Rounding` drops at most 1 + 31 bits of the top-aligned word while packing. U1 lies at bit 32 or
  higher, so OR-ing the original low half into sticky cannot change a tie. Negation reflects adjacent encodings
  and the extended U1 threshold, preserving parity.
- `AppendE2OperandDecoding` needs at most n-1 shifts on a nonzero magnitude. Align the hidden bit at 62.
  For f IEEE fraction bits and biased exponent e, discard `62 - f + max(0, 1 - e)` bits, retaining the exact
  remainder. This is 10-63 bits: e below -f is strictly below half the smallest subnormal and returns signed
  zero first. Count the hidden bit as one exponent unit so a carry promotes a subnormal to normal or the largest
  binade to infinity. NaR uses the .NET negative quiet NaN with only the quiet fraction bit set.
- **Evidence:** `PositIeeeReference` uses exact IEEE field dyadics and `PositRoundingReference.Round` on input,
  signed-field posit decoding and `PositUnaryReference.RoundToIntegers` in units of target spacing on output.
  Host and raw-memory tests exhaust binary16 and posit8/16, with signed wide exponent and U1 neighborhoods,
  seed 20220605 (4096 raw words), unary vectors and neighbors of exact IEEE ties. This fixes `0xFFFFFFFF`
  to `0x83800000` and `0xB870000000000000` in binary32/64. Preserving low binary64 bits changes the
  `0.999` constructor regression to the nearer posit `268167021 / 2^28`, not its predecessor.
- **Hardware:** Four ten-cell Catapult entry points share a kernel pair per type across three IEEE formats.
  All 24 format calls were checked in the approval. The 32-bit kernel bodies are identical in generated C#
  and match in VHDL modulo the type and bijective local renames. No existing approval changed.
  Vendor synthesis, simulation, device comparisons, resource costs and hardware-dependent dynamic tests
  are deferred to ticket 56. CPU checks and generated VHDL are not numerical hardware evidence.
- **Integrated verification after tickets 31 and 15:** SDK 10.0.405, two forced implementation and test T4
  passes (34 identical SHA-256 hashes), Arithmetics 437/437, VHDL 79/79 and NuGet Debug 1/1. The SDK Debug
  rebuild and NuGet Release build passed with analyzers enabled and zero warnings or errors.
