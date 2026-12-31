# 19: Implement exp2Minus1

**What to build:** Correctly rounded 2^x - 1 under section 5.5, evaluated as one mathematical expression.

**Blocked by:** 18: Deliver certified bounded exp2 for posit16 and posit32.

**Status:** done

- [x] Cover E2 8/16/32 and Posit32; NaR propagates, zero is exact, and finite range handling follows section 4.1.
- [x] Preserve cancellation-sensitive tiny inputs and limiting behavior for large negative inputs; do not subtract one from rounded exp2 output.
- [x] Supply full-domain certified bounds, finite hardware termination, and exact/hard-rounding resolution without approximate fallback.
- [x] Independently verify all posit8/16 inputs and posit32 zero-neighborhood, range-boundary, hard-rounding, and seeded vectors.
- [ ] Synthesize all precision kernels and compare simulated/device raw outputs with independent vectors (deferred to ticket 56).
- [x] Update authoritative generation, public documentation, and coverage matrix; retain extensions and Posit32 compatibility.

## Comments

**Pre-implementation contract.** Read the original [Posit Standard (2022)](https://posithub.org/docs/posit_standard-2.pdf),
sections 3.1-3.3 (pp. 6-7), 4.1-4.3 (p. 8), 5.1 (p. 9), 5.5 (p. 10) and 5.9 (p. 11), including the rendered
signed field equation, rounding algorithm and function definition. For E2 8/16/32 and `Posit32`, `Exp2Minus1`
returns the same-precision rounding of mathematical 2^x - 1, never the difference after rounding 2^x.
NaR propagates; only zero maps to zero. Preserve sign even for underflow to minPos. At x >= 4(n-2) the result
rounds to maxPos; at x <= -(n-3) the result rounds to -1 (equality is the even `U1` tie). Elsewhere preserve
exact encodings and use the section 4.1 extended representation and even-LSB rule, including truncated exponents.

Independently decode inputs, subtract one exactly from dyadic powers or both endpoints of outward power
enclosures and require identical section 4.1 results. Exercise both public and CPU hardware entries on all
8/16-bit encodings and both 32-bit types on near-zero, tie, saturation, hard-rounding and seeded inputs.
Verify bounded transformation separately from numerical execution.

**Reduction.** `GenerateExp2Minus1Member` uses the common E2 decoder (at most n-1 regime shifts) and section 4.1
rounder. Handle zero and NaR first and saturate at magnitude 128. Otherwise write `abs(x) = a + t`, with integer
`0 <= a < 128`, `0 <= t < 1`. For subunit inputs let `e = -floor(log2(t))`; otherwise e = 0. The decoder gives
`q = 2^e t = m / 2^30` exactly: at most 27 fraction bits, m below 2^31, and at most six left shifts to split off a.
Keep e outside the leading factor, even at minPos. With `D = 2^e abs(2^(+/-t) - 1)` for the input sign:

| Input | Magnitude before normalization | Binary scale |
| --- | --- | --- |
| Positive | `1 - 2^-a + D` | `a - e` |
| Negative | `1 - 2^-a + D / 2^a` | `-e` |

For a = 0 the magnitude lies between 1/2 and 2: on [0,1], `t/2 <= 1 - 2^-t <= 2^t - 1 <= t` by
concavity/convexity. For a > 0 the same bounds follow directly from the table. At most one left shift is needed.

**Series and widths.** With S = 2^63 and L = ln(2), `PositHelper.Exp2Minus1Fraction` uses 18 Horner steps with
`C[k] = floor(S L^k / k!)`. To reproduce the constants using rational arithmetic, bound L below by
`sum(2 / ((2j+1) 3^(2j+1)), j=0..31)` (twice the atanh series at 1/3), and above by adding
`9 / (4 * 65 * 3^65)` (geometric tail). Both give the same 18 floors. The omitted series after factoring out
t is bounded in S units by `S L^19 / (19! (1 - L/20)) < 0.075`.

Starting at zero, each step stores `floor(q (C[k] +/- floor(previous / 2^e)))`. The inner floor equals
`floor(t * previousSum)` since the divisor is integral. Previous sums are below S by comparison with the
positive coefficient sum (the infinite sum is S). For subtraction, the next coefficient is strictly smaller
and t < 1, so no underflow. Splitting the sum at bit 32 gives two products below 2^63; the high contribution
after division by 2^30 is an exact multiple of four. Their combined scaled value is below 2S. Before the
last step it is below `2 S (1 - L) < S`, so capping e at 63 inside the loop still shifts to zero for e >= 63.
Each of 18 coefficient floors and 17 inner floors contributes less than one unit before the final multiply
(error propagation factor t < 1). Thus the absolute error in S units is below `2 (18 + 17 + 0.075) + 1 < 72`.

Recombination costs less than two further units, including capping a at 63 in the shifts. The cap retains a
nonzero subtraction even for an exact power at a truncated-exponent boundary. For positive x the computed D
never exceeds the true D, so addition fits. For negative x with a > 0 the computed D is below S (true D < 1/2),
so the result stays below one. For a >= 29 this result is at least `1 - 2^-29`, hence rounds to one in
magnitude. For positive a >= 120 even the minimum `1 - 2^-63` at scale 120 exceeds the last posit32 `U1`.
Integral cases through a = 63 are exact before rounding. Beyond that the retained run of 63 ones makes the
same rounding decision as the full run, including immediately below `2^118`. Nonintegral dyadic x gives
irrational 2^x (a rational power would have a nonintegral valuation at 2), so cannot tie.

**Finite certificate.** `PositExp2Minus1Tests.EveryNonintegralRoundingDecisionIsResolved` checks the following
posit32 grids using .NET 10 integer operations. Exhaustive public checks cover the two smaller formats separately.

- For e = 1..112 take both signs and all `27 - floor((e-1)/4)` suffix bits following the hidden one
  (2,147,483,640 inputs). The remaining subunit magnitudes are exactly `2^-114`, `2^-116` and `2^-120`;
  the public power-of-two vectors check all six signed cases directly.
- For a = 1..119 positive or 1..28 negative let `s = floor(log2(a))`. Take every nonzero fraction on
  `27 - floor(s/4) - s` bits (729,808,777 positive and 591,396,836 negative inputs).

Split t into prefix u and suffix v. Independently compute the floors A and B of S times the scaled differences
at u and v. `ScaledDelta` requires both outward bounds from `PositExp2Reference.EncloseFraction` to agree,
using `(p-1)/p` for the negative sign at power p. Ticket 18's test-only root enclosures now use 256 instead of
128 fractional bits to survive cancellation. Neither production coefficients nor production rounding enter
this screen. Combine as `A + B +/- floor(A B / (S 2^e))` with the exact high/low product. The two floors
cost less than four units together (each partial derivative is a power between 1/2 and 2), and the product
floor costs less than one. For e > 64 the cross term floors to zero since both operands are below 2S.
Recombination adds at most one unit, so the screen and kernel differ by less than 80 units including both
errors relative to the exact result.

On the unnormalized scale every `U1` lies on the 2^-29 grid (27 fraction bits, one boundary bit, at most
one normalization shift). Screen conservatively within 96 units of **any** multiple of 2^34 in Q63. The test
reproduces exactly 35 candidates. For each, subtract one from both independent bounds before applying
`PositRoundingReference.Round`; the endpoints agree and both public results match. No correction table,
unbounded loop or approximate fallback is needed. The certificate depends on this series, grid and operation.

**Evidence.** `PositExp2Reference.Inputs` adds the 35 candidates and their neighbors to `PositUnaryReference`
(including 8,192 seeded inputs, seed 20220504). Public and two-cell `PositExp2Minus1Calculator` CPU checks
include all 8/16-bit encodings. In the new Catapult approval, all four kernels inline the series; tracing the
degree comparisons and state targets recovered the 18 certified coefficients in each. The two 32-bit
processes agree after normalizing type and local names. Existing approvals are unchanged.
With SDK 10.0.405, two forced regeneration passes matched on all 34 outputs. SDK Debug rebuild and NuGet
Release build passed with analyzers and zero warnings; Arithmetics 475/475, VHDL 105/105 and NuGetTest
Debug 1/1 passed. See the [coverage matrix](../coverage-matrix.md).

**Deferred to ticket 56:** FPGA synthesis, latency and resource measurements, numerical HDL simulation and device
execution against independent raw vectors. CPU execution and static inspection of VHDL do not establish these.
