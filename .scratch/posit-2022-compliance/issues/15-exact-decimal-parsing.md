# 15: Implement exact decimal parsing

**What to build:** Decimal-to-posit interchange under section 6.3, including numerical parsing in generated hardware rather than host-side precomputation.

**Blocked by:** 03: Correct rounding and standard precision conversions.

**Status:** done

- [x] Cover E2 8/16/32 and Posit32; define canonical invariant grammar, NaR token, exponent/sign handling, input bounds, and malformed/capacity error contracts.
- [x] Share the 32-bit numerical decimal parser between Posit32 and Posit32E2; static/instance Parse and TryParse entry points may remain explicit wrappers, but must not independently convert through floating point.
- [x] Round the mathematical decimal value directly using section 4.1, avoiding intermediate double conversion and double rounding.
- [x] Provide bounded digit/character buffers and explicit lengths for hardware; string/culture wrappers may adapt transport but not replace numerical evaluation.
- [x] Independently check ties and near-ties, huge/tiny exponents, signed zeros, invalid strings, buffer limits, and equivalent decimal spellings.
- [ ] Synthesize the complete numeric parsing kernel and compare hardware outputs/error indicators with independent decimal-rational expectations.
- [x] Document supported textual forms, buffer capacities, and wrappers; update generation and coverage matrix.

## Comments

- **Pre-implementation contract:** Read the original Posit Standard (2022), sections 2 and 3.1-3.3 (pp. 5-7),
  4.1 (p. 8), 5.1 (p. 9) and 6.3/Table 2 (p. 12). For E2 8/16/32 and Posit32 parse the exact signed integer
  significand times ten to the signed exponent minus the fractional digit count. Preserve exact values, including
  a single zero for either sign. Clamp finite overflow and nonzero underflow to signed maxPos and minPos; otherwise
  compare with the appended-one posit U1, choosing the even encoding at equality. Never round through an IEEE value.
- Section 6.3 gives significant-digit budgets (2/5/10), not a syntax. For ticket 16 use ASCII `NaR` (unsigned,
  case-sensitive) or `[+-]?([0-9]+(\.[0-9]*)?|\.[0-9]+)([eE][+-]?[0-9]+)?`. Accept leading/trailing zeros and
  exponents of any magnitude within 128 characters, including signs and punctuation. This fits scientific notation
  and even exact fixed-point posit32 values (at most 120 fractional places). Require a character-code buffer and an
  explicit length; ignore only the unused suffix. Report status 0 success (including NaR), 1 malformed (including
  empty), 2 capacity (negative length, beyond buffer or over 128); errors yield zero bits, never a successful zero.
- Keep static Posit32 and instance E2 string signatures. `Parse` throws `ArgumentNullException` for null,
  `FormatException` for syntax and `OverflowException` for capacity. `TryParse` returns false and zero on failure.
  Both default to invariant syntax; explicit provider adapts decimal separator and signs. Unlike legacy double
  parsing, do not use ambient culture in TryParse or accept whitespace, grouping, NaN or infinity. Non-E2 unchanged.
- Check string adapters and hardware entry points against exact `BigInteger` decimal rationals and ticket 03's
  independent `PositRoundingReference`, including signed U1 ties and neighbors, extreme exponents, equivalent forms,
  signed zeros, NaR, malformed syntax and capacity boundaries. Formatting is ticket 16.
- **Implementation:** `PositDecimal.Read` validates all characters and handles zero before saturation. Once the
  exponent magnitude reaches 165, even 128 places of compensation cannot change the clamped result. For magnitudes
  in `[10^-37, 10^37)`, 36 leading zeros, 128 input digits and at most 123 exact halvings fit a 287-byte array.
  Each halving appends the remainder times five. Doubling the fractional part emits its leading one within 123
  steps, then 31 further bits; any nonzero residual sets the low bit. Even the widest U1 needs only 29 significant
  bits. `GenerateDecimalMembers` feeds that exact prefix and sticky information into `AppendE2Rounding` on all
  four surfaces. See [consumer contract](../../../Readme.md#decimal-input-2022-standard) and [matrix](../coverage-matrix.md).
- **Evidence:** `PositDecimalReference` generates all posit8 interior U1 ties, regime transitions and 256 seeded
  boundaries per wider width, both signs and decimal perturbations on both sides. String and CPU `SimpleMemory`
  tests check results, syntax and capacity, including a last-place perturbation in a full 128-character input.
  The four `PositDecimalParsingCalculator` entry points transform to one new Catapult approval. Existing approvals
  are unchanged. Keep array reads inside the length guard: Hastlayer evaluates both sides of `&&`. Inspected
  generated guards, sign/status outputs, zero initialization, carry, sticky and rounding. Two forced T4 passes
  matched all 34 outputs after integrating ticket 31. SDK Debug analyzer rebuild and NuGet Release build: zero
  warnings/errors. Arithmetics 432/432, VHDL 77/77, NuGetTest Debug 1/1.
- **Deferred to ticket 56:** FPGA synthesis, latency/resource costs, HDL simulation and device comparison of
  result bits and statuses against the independent vectors. CPU checks and generated VHDL are not device evidence.
