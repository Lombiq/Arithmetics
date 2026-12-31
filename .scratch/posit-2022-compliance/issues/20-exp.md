# 20: Implement exp

**What to build:** Correctly rounded natural exponential under section 5.5.

**Blocked by:** 18: Deliver certified bounded exp2 for posit16 and posit32.

**Status:** done

- [x] Cover E2 8/16/32 and Posit32, with exp(0) exact, NaR propagation, and section 4.1 finite saturation.
- [x] Evaluate mathematical e^x directly or with certified internal transformations; rounded posit constants/base changes are not valid substitutes.
- [x] Justify reduction constants, approximation bounds, internal widths, finite hardware termination, and resolution of every rounding case.
- [x] Independently check all posit8/16 inputs plus posit32 hard cases, near-zero inputs, saturation transitions, and seeded vectors.
- [x] Supply hardware entry points and approve transformed VHDL for every precision.
- [ ] Supply actual synthesis evidence and simulated/device numerical comparisons for every precision (deferred to ticket 56).
- [x] Update generation, API documentation, certified machinery provenance, and compliance matrix; retain extension regressions.

## Comments

**Pre-implementation contract.** Read the original [Posit Standard (2022)](https://posithub.org/docs/posit_standard-2.pdf),
sections 3.1-3.3 (pp. 6-7), 4.1-4.3 (p. 8), 5.1 (p. 9), 5.5 (p. 10) and 5.9 (p. 11), including the
typeset signed field equation, extended `U1` rule and exponential. `Exp` on `Posit8E2`, `Posit16E2`,
`Posit32E2` and `Posit32` returns mathematical e^x rounded once at the input precision. NaR propagates.
Zero gives exactly one. For any other real input (a nonzero dyadic), Lindemann-Weierstrass implies e^x is
transcendental: neither exact representation nor a `U1` tie is possible. Clamp positive underflow to minPos
(never zero) and overflow to maxPos. In range, compare against `U1`, not an arithmetic midpoint.

Independently decode and enclose e^x and require the section 4.1 roundings of both endpoints to agree.
Exercise public and CPU hardware entries for every 8/16-bit input and both 32-bit surfaces near one, at
reduction and saturation transitions, on all hard cases and on deterministic samples. Certify the entire
remaining rounding domain separately. VHDL transformation does not establish numerical hardware execution.

**Reduction and termination.** `GenerateExpMember` shares the E2 decoder and section 4.1 rounder on all four
surfaces. After zero and NaR, the regime scan takes at most n - 1 shifts. For `t = abs(x) < 2^-30`, both
deviations from one are bounded by `exp(t) - 1 < 2t` (geometric majorant); the closest `U1` is 1 - 2^-29
at 32 bits. At t >= 128 saturate by sign since e > 2 and maxPos <= 2^120.

Otherwise `t = m * 2^(s-30)`, `2^30 <= m < 2^31`, `-30 <= s <= 6`. With S = 2^63 use
`C = floor(S / ln(2)) = 0xB8AA3B295C17F0BB`. `BaseConversionAndCorrectionMeetCertifiedBounds` sums the 40 terms
`2/(k * 3^k)` for odd k = 1..79 (twice atanh at 1/3), flooring each at scale 2^128. The next term times
9/8 bounds the remaining tail by less than one unit. Adding 41 units covers that and all floors. Both
reciprocal endpoints give C, checked against the compiled constant.

Splitting C at bit 32 gives two products below 2^63. Add the carry from the low product to the high one:
`high = floor(m C / 2^32) < 2^63`. The remaining low 32 bits and high form the complete 95-bit product.
The binary point is `61 - s` places from the bottom of high. For s <= -3 the whole part is zero; shift high
right by `-3 - s` for the top 64 fraction bits. Otherwise extract the whole part by shifting right by
55..63 and append the top `3 + s` low bits to high shifted left by that count. For negative x, complement
the fraction and replace the whole part a by `-1 - a`. This negates the truncated exponent minus one Q64
unit. In either sign, the resulting exponent y differs from `x / ln(2)` by less than `(128 + 1/2)/S`,
including truncation of C. The signed scale fits in [-185, 184]. Thus `abs(2^y / exp(x) - 1) < 90/S`
by `exp(z) <= 1/(1-z)` at `z = 129 ln(2)/S`.

**Product.** `PositHelper.Exp2Fraction` consumes one bit per shift, at most 64. As in
[ticket 18](18-certified-exp2-wide-formats.md#comments), each selected Q63 root floor and exact split-product
floor loses less than 1/S relatively. The one-sided relative error is therefore below 128/S.
`PositExp10Tests.CompiledConstantsMatchCertifiedFloors` checks the shared compiled single-bit products
for **all 64** positions against independent integer square-root enclosures
from `PositExp2Reference`, including the shifted tail at positions 33..64.

To offset the downward bias, add `floor(P / 2^58)` to the stored product P. This is a relative adjustment
of at most 32/S (one unit per set bit for a half-populated word); it does not increase the 128/S error
bound. Each selected root is at least one, and multiplication and flooring are monotone. Thus the all-ones
fraction maximizes P, giving `2^64 - 110`, with room for the adjustment of at most 63 (also tested).
Without the adjustment, `10CB9AC1`, `2644A1BD` and `FF900000` hex each round one encoding too low.
The adjustment is certified by the finite check below, not by an average-case assumption. Combining the
conversion and product errors gives relative error below `219/S` before the one posit rounding.

**Independent enclosure.** `PositExpReference` uses the signed section 3.3 decoder and .NET 10 `BigInteger`.
For t <= 128, sum terms 0..32 of the positive exponential series at t/256, at scale 2^384. The recurrence
multiplies by the exact dyadic and divides by the degree, flooring. Each term loses less than two units
because the propagation factor is at most 1/2. The remaining tail is below `2 * 2^-33 / 33!`. Adding
2^-150 covers both sources of loss. Square the endpoints eight times, flooring below and taking ceilings
above; for negative x invert and swap bounds outwards. `PositRoundingReference.Round` must agree on both
ends or the oracle fails. The two smaller formats are checked exhaustively.

**Finite posit32 certificate.** `PositExpTests.EveryRoundingDecisionIsResolved` visits both signs and
every scale s from -30 through 6. Let `b = 27 - floor(s/4)` for nonnegative s, or
`27 - floor((-1-s)/4)` otherwise. For `N = 2^b`, the consecutive numerators starting at N and `1 - 2N`,
N each, times `2^(s-b)` give exactly the two signed grids (3,611,295,744 inputs total).

Split each grid into blocks of `2^floor(b/2)` consecutive inputs `x = u + v` with u the first input
in its block, `0 <= v < 2^-7`. With `k = floor(log2(exp(u)))`, obtain the Q63 floors of
`A = exp(u) / 2^k` and `B = exp(v)` independently by requiring both enclosure ends to agree. Taking the high
64 bits of the product of those floors gives R, a Q62 estimate of `exp(x) / 2^k = A B` in [1, 2.02).
The two input floors together cost less than two Q62 units since A and B are below 2; the product floor
costs less than one. Including the kernel error gives `3 + 2.02 * 219 / 2 < 256` units.

Every `U1` on this scale at or above one lies on the 2^-28 grid (27 explicit bits plus the boundary bit
at most). Immediately below one the next possible boundary is at least 2^-29 away, outside the error band.
Screen within 256 units of any multiple of 2^34 in Q62. Discard hits only if `R - 256` and `R + 256`,
rescaled by `2^(k-62)`, round identically. This strictly contains both exact and computed results, so even
a computed boundary with a sticky bit cannot invalidate the screen. The remaining **48** raw inputs are
reproduced in the test and checked individually against the direct enclosure on both 32-bit types.
No runtime refinement, correction table or fallback is needed. This certificate applies only to `Exp`,
not to subsequent subtraction or other functions.

**Evidence.** `PositExpReference.Inputs` extends `PositUnaryReference` (including 8,192 seed-20220504
inputs) with the 48 candidates and neighbors and the encodings bracketing both signs of `k ln(2)` for
k = 1, 2, 3, 16, 64, 118 and 120. The outer `U1` boundaries are 2^118 and 2^-118. Public and two-cell
`PositExpCalculator` CPU tests use these and all 8/16-bit encodings. The Catapult approval inlines `Exp`
and `Exp2Fraction`; a static trace of the emitted branches and assignments recovered all 64 root floors
in each kernel. Both conversion limbs and the correction are present. The 32-bit processes match after
normalizing type and local names. All existing approvals are unchanged.

After integrating tickets 22 and 24 on SDK 10.0.405, two forced T4 passes matched on all 34 outputs.
SDK Debug rebuild and NuGet Release build passed with analyzers and zero warnings; Arithmetics 530/530,
VHDL 127/127 and NuGetTest Debug 1/1 passed. See the [coverage matrix](../coverage-matrix.md).

**Deferred to ticket 56:** FPGA synthesis, latency and resource measurements, numerical HDL simulation
and device execution against the independent vectors. CPU and static VHDL checks do not establish these.
