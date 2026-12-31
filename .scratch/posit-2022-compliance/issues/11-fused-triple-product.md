# 11: Implement fused three-factor multiplication

**What to build:** Section 5.7 fMM, the exact product of three posit inputs rounded once, distinct from the existing four-input product-difference helper.

**Blocked by:** 06: Correct multiplication.

**Status:** done

- [x] Cover E2 8/16/32 and Posit32; no intermediate posit rounding.
- [x] Implement the corrected 32-bit fMM kernel once for Posit32 and Posit32E2 (and the E2 8/16-bit generated surfaces), with only explicit public API adapters and no duplicate standard algorithm.
- [x] Use enough signed range and product bits even when a standard two-product quire cannot represent the exact triple product.
- [x] Apply NaR precedence, zero handling, permutation symmetry, and final section 4.1 saturation.
- [x] Exhaust posit8 triples or use a documented symmetry reduction retaining complete coverage; test wide-format cancellation-free hard boundaries and seeded triples with an independent exact oracle.
- [x] Provide bounded hardware kernels, independent CPU entry-point checks and Hastlayer transformation.
- [ ] Provide synthesis evidence, resource costs and independent simulated/device result checks (deferred to ticket 56).
- [x] Update generation, API documentation, fusion mapping, and coverage matrix.

## Comments

- **Pre-implementation contract:** Read the original [Posit Standard (2022)](https://posithub.org/docs/posit_standard-2.pdf),
  sections 3.1-3.4 (pp. 6-7), 4.1-4.3 (p. 8, including note 4), 5.1 (p. 9) and 5.7 (p. 10, note 12).
  For E2 8/16/32 and `Posit32`, `FMM(a, b, c)` takes three same-precision inputs and returns
  their exact product rounded once at that precision, independent of permutation. Any NaR gives NaR even with zero;
  otherwise any zero gives zero. Finite nonzero products preserve sign, clamp to signed minPos or maxPos outside
  range and use the appended-one boundary with even encoding on ties inside it. Neither an intermediate posit
  nor a quire with unit minPos squared suffices. Ordinary `*` and four-argument product difference are unchanged.
  Check raw results against independently decoded signed dyadics multiplied exactly and rounded by the section 4.1
  reference, covering all posit8 triples, exceptional combinations, signs, ties and neighbors, extreme scales,
  double-rounding counterexamples and seeded wider inputs.
- **Bounds:** `GenerateFmmMember` in `PositTemplate.tt` reuses the E2 magnitude, decoding and rounding emitters.
  Excluding NaR and zero bounds each regime scan by n - 1 iterations. Each significand has n - 5 fraction bits
  after removing three padding zeros. The exact product thus needs at most 12, 36 or 84 bits, and its leading bit
  advances by 0, 1 or 2 because the normalized factors are in [1, 2). The signed scale of the product is within
  +/-72, +/-168 or +/-360, including the carry. Only the final result is clamped.
  - For n = 8 or 16, the 32- or 64-bit word holds the full normalized product even after the rounder's right
    shift by at most n (one plus the unclamped regime length).
  - For n = 32, multiplying the low and high limbs of the 56-bit pair by the third factor takes at most 60
    and 52 bits. Adding the low product's carry gives the exact high 52 bits; the remaining low 32 bits
    contribute to sticky. U1 needs at most 28 fraction bits, so the top 32 normalized bits suffice through
    the boundary; all lower bits are included in sticky before the regime shift. Rounding the magnitude and
    restoring the XOR sign respects section 4.1 by the negation symmetry described in ticket 06.
- **Evidence:** `PositMultiplicationReference.FusedProduct` multiplies the three independently decoded signed
  coefficients with `BigInteger`, adds exponents and calls `PositRoundingReference.Round` once. `PositFmmTests`
  evaluates every sorted raw posit8 triple against that oracle and checks all six permutations, covering all
  2^24 ordered triples. Both wider precisions use all triples of special operands, section 4.1 ties with a third
  factor at and around 1, and 10,000 scale-uniform plus 10,000 raw-uniform triples (seed 20220507 + n), also
  permuted. At D = 2^27, the product 512 * (1 - 3/D + 4/D^3) rounds up only because the low limb breaks a tie.
  The two generated 32-bit bodies match after type substitution. The four `PositFmmCalculator` entry points
  use the same hard and seeded vectors on CPU, including posit8, and verify all four memory cells.
- **Hardware:** The new Catapult snapshot inlines `FMM` into all four entry points. Checked the limb products,
  carry, sign, clamps and sticky logic; the two 32-bit state machines match up to type names and a bijection of
  local identifiers. No prior approval changed. Vendor synthesis, resource costs, simulation and numerical
  device checks remain deferred to ticket 56; CPU and transformation evidence do not certify hardware execution.
- **Verification:** SDK 10.0.405; two forced implementation and test T4 passes with byte-identical outputs.
  Debug solution analyzer rebuild and Release NuGetTest analyzer build: zero warnings/errors. Debug tests:
  Arithmetics 456/456, full VHDL 94/94 and NuGetTest 1/1.
