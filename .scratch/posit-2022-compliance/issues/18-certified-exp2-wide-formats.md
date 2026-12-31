# 18: Deliver certified bounded exp2 for posit16 and posit32

**What to build:** Complete section 5.5 exp2 across standard precisions and establish reusable bounded evaluation/reference machinery for subsequent elementary functions.

**Blocked by:** 17: Deliver certified bounded exp2 for posit8 E2.

**Status:** done

- [x] Implement Posit16E2, Posit32E2, and Posit32 with identical standard semantics; retain certified posit8 behavior.
- [x] Justify full-domain range reduction, internal precision, certified error bounds, finite refinement/termination, and exact-boundary or hard-case resolution for each wide format.
- [x] No host math/native multiprecision calls or approximate fallback may resolve production hard cases. An unresolved finite hardware strategy blocks this ticket and its dependents.
- [x] Exhaust all posit16 inputs and independently verify posit32 exact powers, saturation boundaries, difficult rounding inputs, and seeded samples.
- [x] Transform all wide-format kernels and approve Catapult VHDL.
- [ ] Synthesize wide-format kernels and compare independent numerical vectors in simulation/device execution; report actual evidence and resource costs (deferred to ticket 56).
- [x] Expose reusable internal machinery only where justified, retain public compatibility and parameterized generation, and update correctness documentation and coverage matrix.

## Comments

**Pre-implementation contract.** Read the original [Posit Standard (2022)](https://posithub.org/docs/posit_standard-2.pdf),
sections 3.1-3.3 (pp. 6-7), 4.1-4.3 (p. 8), 5.1 (p. 9), 5.5 (p. 10) and 5.9 (p. 11).
For `Posit16E2` and both `Posit32E2` and `Posit32`, return the same-precision rounding of mathematical 2^x,
without intermediate posit rounding. Retain ticket 17's `Posit8E2`.

| Input | Result (B = 56 or 120 respectively) |
| --- | --- |
| NaR | NaR |
| x <= -B | minPos, exact at -B; no real result rounds to zero |
| x >= B | maxPos, exact at B |
| -B < x < B | Exact when representable (including one at zero); otherwise compare with the extended `U1` encoding, choosing the even encoding on equality |

Independently decode and round exact integral powers (including truncated-exponent ties), and require outward
dyadic enclosures to agree at both ends for nonintegral powers. Check every posit16 input and posit32 powers,
neighbors of saturation and rounding transitions, hard cases and deterministic samples on the public and CPU
hardware-entry surfaces. VHDL approval is transformation evidence only.

**Reduction and termination.** `GenerateExp2Member` shares the existing E2 decoder and section 4.1 rounder.
Handle NaR and zero first. For nonzero magnitudes the regime scan takes at most n - 1 shifts. At |x| >= 128
both formats saturate. For 0 < t = |x| < 2^-29, convexity gives `1 - 2^-t < 2^t - 1 < t`. The closer `U1`
around one is 1 - 2^-29 for posit32 (1 - 2^-13 for posit16), so either sign returns one.

In the remaining range the decoded scale is -29 through 6. In `[2^-e, 2^(1-e))`, e = 1 through 29, a posit32
has `m = 27 - floor((e-1)/4)` fraction bits; hence at most `e+m = 49` bits after the binary point. Posit16 is
a subset by zero extension. At |x| >= 1 at most 27 bits follow the point. Align the hidden bit at bit 63,
shift right by 14 minus the scale, then apply the sign: this is exactly x times 2^49, magnitude below 2^56.
Arithmetic shift recovers `a = floor(x)`; the low 49 bits encode `f = x-a` in [0,1). Top-align these bits and
shift one per step until empty (at most 49 iterations). The final scale a never enters the root computation.

**Product and error.** With S = 2^63, `PositHelper.Exp2Fraction` starts at S and for each set bit i in f,
most significant first (i = 1 first), multiplies by `floor(S * 2^(2^-i))`, then divides by S rounding down.
The exact normalized partial products are below 2, so all stored products fit 64 bits. Splitting both operands
into halves gives four exact 32-by-32 products. Combine the high half of low times low and both cross-term
low halves in `middle < 3 * 2^32`. Its top bits (`middle >> 31`) plus twice the sum of the remaining high terms
give the exact truncated product; all terms are nonnegative and the sum fits. Each root truncation and product
truncation loses less than 1/S relatively (each factor and partial product is at least one). Relative losses
compound to at most their sum. Thus for stored P, `0 <= S * 2^f - P < 2 * 2 * 49 = 196`.

**Finite certificate.** Run `PositExp2Tests.EveryWideFractionPreservesAllRoundingBits` in the normal .NET 10
suite. `PositExp2Reference` starts from exact 2 at scale 2^128, enclosing successive square roots using integer
Newton floors on the scaled lower endpoint and floors plus one on the scaled upper endpoint. Products of
selected bounds in reverse order use floor below and ceiling above. All factors are positive, so monotonicity
preserves containment. For each i = 1..49 both bounds give the same Q63 floor. These are the table constants;
for i = 33..49 their low parts equal `0x2C5C85FD >> (i-33)`. All 49 compiled constants were checked.

For each e above, enumerate m arbitrary suffix bits after the e-bit prefixes 1 and `2^e - 2` (leading zeros
included). These cover the positive binade and its reflection modulo one, using left-closed grids. The reflected
right endpoints are covered by the next binade except `1 - 2^-29`, checked separately. The e = 1 grids already
include every multiple of 2^-27, so no integral shift or narrower format adds fractions. The test shares prefix
products using `UInt128` only in the certificate. Of 2,132,803,584 grid visits plus the final endpoint, only
13 (11 distinct fractions) fall within 196 units below the next multiple of 2^35. For these, both 128-bit
endpoints independently give exactly `P >> 35` after scaling to 28 fraction bits. No unresolved input remains.

That prefix includes every possible `U1` bit, even with 27 explicit fraction bits. For nonzero f the true
power is irrational: a dyadic exponent in lowest terms with denominator greater than one would require a
nonintegral prime valuation of 2 in a rational result. Thus set sticky for f != 0. For f = 0 the product is
exactly S; use the scale bits and ordinary even tie rule, notably at +/-54 and +/-118 for the respective formats.
There is no runtime refinement or exception table. This certificate does **not** cover different inputs,
product order, rounding grids or a subsequent subtraction such as `exp2Minus1`.

**Evidence.** `PositExp2Reference` uses the independent signed decoder and section 4.1 rational rounder, checking
agreement after exact power-of-two scaling of the two bounds. `PositUnaryReference.Inputs` covers every byte
and ushort, integral and half-integral powers and neighbors through the saturation region, extreme regimes and
8,192 seeded 32-bit inputs (seed 20220504). Add both near-one transitions, the 13 refinement inputs and their
neighbors. Check public results and the four `PositExp2Calculator` methods on CPU. In Catapult VHDL the three
wide kernels inline the helper; a static trace of the emitted conditions, state targets and assignments recovered
all 49 root floors in each. The byte process matches under a bijective rename of 28 locals. See the
[coverage matrix](../coverage-matrix.md).

With tickets 31, 15 and 14 integrated on SDK 10.0.405, two forced T4 passes agreed on all 34 outputs. SDK Debug
rebuild and NuGet Release build passed with analyzers and zero warnings. Arithmetics passed 444/444, VHDL
81/81 and NuGetTest Debug 1/1. Only the Exp2 approval differs from the integrated base.

**Deferred to ticket 56:** FPGA synthesis, measured latency and resource costs, numerical HDL simulation and
device execution against the independent vectors. CPU checks and VHDL inspection do not establish these.
