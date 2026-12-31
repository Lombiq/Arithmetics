# 30: Certify sqrt

**What to build:** Independently certified square root under sections 4 and 5.5, correcting the existing implementation as required.

**Blocked by:** 03: Correct rounding and standard precision conversions.

**Status:** done

- [x] Cover E2 8/16/32 and Posit32, with sqrt(0)=0, NaR propagation, and invalid negative inputs returning NaR.
- [x] Replace the divergent legacy 32-bit sqrt kernels with one authoritative corrected algorithm/generation source used by Posit32 and Posit32E2; neither existing implementation is the compliance oracle.
- [x] Round mathematical sqrt directly using sufficient root/remainder information; preserve exact squares and section 4.1 boundaries.
- [x] Use independent integer/rational boundary comparisons or certified enclosures, not the production root algorithm, to establish expectations.
- [x] Exhaust posit8/16 and test posit32 square neighbors, minPos/maxPos, difficult rounding, and seeded inputs.
- [x] Document finite hardware resources/termination; supply hardware entry points, CPU numerical checks and VHDL approvals.
- [ ] Synthesize the entry points and compare simulated/device outputs with independent expectations (deferred to ticket 56).
- [x] Update generation, compatibility notes, root contracts, and coverage matrix.

## Comments

- **Pre-implementation contract:** Read the original [Posit Standard (2022)](https://posithub.org/docs/posit_standard-2.pdf),
  sections 3.1-3.3 (pp. 6-7), 4 (p. 8), 5.1 including footnote 6 (p. 9), and 5.5 (p. 10); checked the rendered
  encoding, rounding and square-root formulas. For E2 posit8/16/32 and Posit32, `Sqrt` returns NaR for NaR or a
  negative real (no real root), zero for zero, otherwise the nonnegative mathematical root rounded once at input
  precision. Positive roots stay within minPos and maxPos. Preserve representable roots; between neighbors compare
  with the extended `U1` value of section 4.1, choosing the even encoding on equality. Independently compare the
  input with exact dyadic squares of decoded `U1` boundaries. Exhaust 8/16-bit encodings; cover 32-bit exceptional
  values, extremes, squares and their neighbors, hard rounding boundaries and seeded raw inputs on both surfaces.
- **Kernel:** `GenerateSqrtMember` in `PositTemplate.tt` emits one digit-by-digit root algorithm for all four
  surfaces, including the `Posit32` partial at the former declaration. It reuses `AppendE2OperandDecoding` and
  `AppendE2Rounding`; the [width and termination argument](../../../Readme.md#posit-square-root-2022-standard)
  applies to both CPU and hardware. No legacy public helpers were removed: constructors still call the old packer.
  Tickets 31/35 must not use a rounded root as an intermediate. The exact remainder describes this normalized
  radicand only; a wider radicand needs its own accounting for any unconsumed bits.
- **Independent evidence:** `PositSqrtReference` searches output codes by comparing the decoded input with the
  exact square of each 9/17/33-bit `U1` value. It reuses `PositUnaryReference.Inputs` (all 8/16-bit encodings;
  32-bit extremes, powers and half-integers with neighbors, 8,192 random codes seeded 20220504) and adds the
  rounded squares of 1.5 scaled by powers of two from -60 through 60 and their adjacent `U1` targets, each with
  neighboring inputs. The old 8/16-bit kernels passed exhaustively. Hand-derived cases caught `Posit32E2` returning
  `0x7FFF86A1` instead of `0x7FFF8000` for maxPos and `Posit32` dropping the remainder for `0x49000001`.
  Both now pass, including the input just below the first boundary above 1.
- **Approval audit:** The new Catapult `PositSqrtCalculator` snapshot inlines the kernel in each two-cell entry,
  with 5/13/29/29 iterations and the remainder test intact. CPU entries use the same independent vectors.
  The three non-inlined Posit32Advanced snapshots (Catapult and byte-identical Alveo U50/Nexys4 DDR) replace
  `Sqrt` and drop its 16 former helper machines, declarations and proxies. Only `DivideBits` still calls
  `GetTwosComplement`, so its proxy becomes direct wiring. `SqrtOfPositsInArray`, `op_Division` and `DivideBits`
  differ only by `object`/`conditional` IDs decreasing by seven; all other retained blocks are unchanged.
- **Verification:** SDK 10.0.405; two forced `GenerateArithmeticSources` passes rewrote all 34 implementation
  and test outputs with identical SHA-256 hashes and CRLF. Debug SDK analyzer rebuild and Release NuGet analyzer
  build: zero warnings/errors. Arithmetics 397/397, full VHDL 67/67, Debug NuGet 1/1 passed.
- **Deferred to ticket 56:** Vendor synthesis, simulation and on-device numerical execution (including hardware-only
  dynamic tests) remain unchecked. CPU results and approved VHDL demonstrate software behavior and transformation,
  not numerical execution of the HDL.
