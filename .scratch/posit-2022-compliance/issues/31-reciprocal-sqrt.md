# 31: Implement rSqrt

**What to build:** Correctly rounded reciprocal square root under section 5.5.

**Blocked by:** 30: Certify sqrt.

**Status:** done

- [x] Cover E2 8/16/32 and Posit32; record domain/NaR behavior, including zero and negative inputs.
- [x] Reuse the authoritative 32-bit Posit32/Posit32E2 kernel/generation source established by the root tickets for the corrected reciprocal-root implementation; keep only required API adapters.
- [x] Evaluate 1/sqrt(x) with one final section 4.1 rounding; reciprocating a rounded public sqrt result is insufficient.
- [x] Use independent exact boundary reasoning or certified enclosures and document finite hardware widths/termination and hard-case resolution.
- [x] Exhaust posit8/16; test posit32 reciprocal-square identities, extremes, root-boundary neighbors, and seeded hard cases.
- [ ] Synthesize each precision and compare simulated/device outputs against independent raw expectations (deferred to ticket 56).
- [x] Update generation, public/domain documentation, correctness argument, and coverage matrix.

## Comments

- **Pre-implementation contract:** Read the original [Posit Standard (2022)](https://posithub.org/docs/posit_standard-2.pdf),
  sections 3.1-3.3 (pp. 6-7), 4 including footnote 4 (p. 8), 5.1 including footnote 6 (p. 9) and 5.5 (p. 10);
  checked the rendered encoding, rounding and reciprocal-root formulas. For E2 posit8/16/32 and `Posit32`, `RSqrt`
  propagates NaR and returns NaR for negative inputs (no real root) and zero (no finite limit). For positive x,
  return the positive 1/sqrt(x) at input precision. Its range lies within minPos and maxPos. Preserve exact values;
  otherwise round the complete expression once against the section 4.1 appended-one boundary, choosing the even
  encoding on equality. Independently compare 1 with x times each squared boundary using exact dyadics. Exhaust
  8/16-bit encodings; test both 32-bit surfaces on exceptions, extremes, reciprocal squares, boundary neighbors,
  cases distinguishing a rounded intermediate and deterministic seeded inputs.
- **Kernel:** `PositTemplate.tt` extends `GenerateSqrtMember` without changing existing `Sqrt` output or moving
  `Posit32` declarations. It scales the root trial and remainder by the exact denominator of the normalized
  reciprocal, requiring no division, multiplication or rounded intermediate. See the
  [invariant and width proof](../../../Readme.md#posit-reciprocal-square-root-2022-standard). For wider radicands
  (ticket 35), account separately for any unconsumed pairs; this remainder covers the entire rational input.
- **Evidence:** `PositSqrtReference` searches the output codes using exact dyadic products with decoded U1
  boundaries. In addition to `PositUnaryReference.Inputs`, the 32-bit tests bracket reciprocal squares of
  `1.5 * 2^s` (s = -60 through 60) and adjacent U1 values, plus 8,192 U1 targets in [1, 2) from seed 20220504.
  `0x40000001` distinguishes an intermediate rounded root; `0x3FFFFFFE` requires a nonzero remainder above
  an even boundary. Both public surfaces and the four two-cell CPU entry points match independent results.
- **Verification:** SDK 10.0.405, two forced T4 passes rewrote all 34 outputs with identical SHA-256 and CRLF.
  Debug SDK analyzer rebuild and Release NuGet analyzer build: zero warnings/errors. Arithmetics 429/429, full
  VHDL 75/75, Debug NuGet 1/1 passed. Only the new Catapult `PositRSqrtCalculator` snapshot was added; all
  four inlined loops retain the scaled trial, 5/13/29/29 steps and remainder test. No existing approval changed.
- **Deferred to ticket 56:** FPGA synthesis, resource and timing measurements, simulation and on-device numerical
  checks remain unchecked. CPU tests and approved VHDL verify software and transformation, not HDL execution.
