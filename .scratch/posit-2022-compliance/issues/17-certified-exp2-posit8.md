# 17: Deliver certified bounded exp2 for posit8 E2

**What to build:** A narrow end-to-end certified elementary-function realization: section 5.5 exp2 for Posit8E2 in software and actual synthesized hardware.

**Blocked by:** 03: Correct rounding and standard precision conversions.

**Status:** done

- [x] Establish independent elementary-function expectations using validated high-precision enclosures or another justified independent method; pin tooling and reproducible vector provenance.
- [x] Correctly evaluate 2^x for all 256 inputs, including NaR, exact powers, finite overflow, and nonzero underflow under section 4.1.
- [x] Document the algorithm/table strategy, error bounds, internal widths, finite termination, exact-boundary handling, and certified hard-case resolution. An empirical guard-bit count is insufficient.
- [x] Exhaustively compare public outputs with independent expectations; reference tooling cannot be called by production FPGA kernels.
- [x] Generate and approve the hardware realization in VHDL.
- [ ] Synthesize and numerically check the hardware realization; record latency/resources without inventing performance targets (deferred to ticket 56).
- [x] Preserve E0-E4 generation and update operation/API/evidence mapping. Explicitly identify what remains to be established for wide formats; a small table is not proof of wide-format feasibility.

## Comments

**Pre-implementation contract.** Read the original [Posit Standard (2022)](https://posithub.org/docs/posit_standard-2.pdf),
including the rendered field and rounding formulas (sections 3.1-3.3, pp. 6-7; 4.1-4.3, p. 8; 5.1, p. 9; 5.5,
p. 10; 5.9, p. 11). Only `Posit8E2.Exp2` is in scope. Evaluate the mathematical power once, with no intermediate
posit or IEEE rounding.

| Raw input interpreted per section 3.3 | Required raw result |
| --- | --- |
| NaR | NaR (`80` hex) |
| Real x <= -24 | minPos (`01`), exact at -24; no nonzero result rounds to zero |
| Real x >= 24 | maxPos (`7F`), exact at 24 |
| -24 < x < 24 | Exact 2^x if representable (including 1 for zero); otherwise compare with the 9-bit `U1` of the lower neighbor, choosing the even 8-bit encoding at equality |

Independently decode all 256 inputs. Round integer powers exactly, and enclose fractional powers by successive
outward-rounded square roots of exact powers of two. Require both endpoints to give the same section 4.1 result.
Check raw public results and the two-cell hardware entry point on the CPU, including both sides of saturation,
truncated-exponent ties and near-one transitions. VHDL approval checks transformation, not numerical execution.

**Certificate and reproduction.** The test-only `PositExp2Reference.Exp2` uses .NET 10 `BigInteger` (verified with
SDK 10.0.405), `PositEncodingReference.Decode` and `PositRoundingReference.Round`, not the production table.
Enumerate raw bytes 0 through 255, without random or external inputs. One is NaR. Of the 95 integral inputs, 58
clamp strictly outside [-24, 24]. The other 37 are 0 and both signs of 1 through 16, 20 and 24, all giving exact
powers even where exponent bits are truncated. Thus no integral input produces an actual `U1` tie.

For each of the 160 remaining inputs write `x = m / 2^k` in lowest terms: `m` is odd, `abs(m) <= 15`, `1 <= k <= 24`.
The result cannot be dyadic (its binary valuation would have to be `m / 2^k`), so neither an exact encoding nor
a `U1` tie is possible. Start `L = H = 2^(24+m)` at scale `S = 2^24`. Each of k steps replaces the bounds by
`floor(sqrt(L*S))` and `floor(sqrt(H*S)) + 1`. Monotonicity preserves containment after division by S, with at
most one unit of outward error per endpoint per step. Integer Newton iteration starts above the root, decreases
without passing its floor and stops there. The final interval width is at most `15/S` over this finite domain.
The certificate is not that width: each interval's two endpoints **must** round identically under section 4.1 or
the reference throws. All 160 resolved, including the transitions `23/24` and `E2/E3` (hex input pairs) around one.

**Kernel.** Reproduce each 64-bit word b by summing `Exp2(8*b + j) << (8*j)` from the reference using unsigned
64-bit shifts for j = 0 through 7. `PositTemplate.tt` folds identical blocks of the 256-byte mapping. The upper
five raw bits select the word by finite range comparisons; the lower three select a shift of 0 through 56. The
low byte is already correctly rounded. There is no approximation, loop, host call or fallback in production.

**Evidence.** `Posit8E2Tests` checks every encoding plus hand-derived anchors. `PositExp2Calculator.Exp2Posit8`
reads cell 0 and writes cell 1; `PositExp2Tests` checks all 256 on the CPU. The Catapult approval inlines `Exp2`.
A discarded switch version folded the shift operand to the last case literal; equality chains also decompiled to
unsupported switch expressions. With ranges, a static trace of the 23 emitted conditions, targets and assigned
words reproduced all 256 certified bytes. After integrating tickets 30 and 12, the complete Exp2 snapshot matched
under a one-to-one rename of 28 locals (424 occurrences). No other approval differs from the integrated base.
Two forced T4 passes matched on all 34 outputs. Arithmetics passed 417/417, VHDL 71/71 and NuGetTest 1/1;
SDK Debug rebuild and NuGet Release build passed with analyzers and zero warnings.
See the [coverage matrix](../coverage-matrix.md).

**Ticket 18.** Do not scale the table or materialize `2^m` for large numerators. Separate the integral scale
from the fractional bits. The latter can select products of successively square-rooted 2, enclosing every root
and product outwards before exact power-of-two scaling. Integer powers need separate exact `U1` handling.
Wide formats still require independent expectations, full-domain width and termination proofs, resolution of
every ambiguous interval and a bounded transformable kernel. The posit8 certificate does not establish those.

**Deferred to ticket 56:** FPGA synthesis, measured latency and resource use, numerical HDL simulation and device
execution against all 256 vectors. Neither CPU execution nor static VHDL inspection supplies that evidence.
