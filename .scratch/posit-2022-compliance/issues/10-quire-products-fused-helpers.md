# 10: Complete quire products and existing fused conveniences

**What to build:** Exact qMulAdd/qMulSub and compatible once-rounded sums, dot products, multiply-add, add-multiply, and four-argument product-difference conveniences.

**Blocked by:** 09: Complete quire unary and additive arithmetic.

**Status:** ready-for-agent

- [ ] Cover E2 8/16/32 and Posit32 under sections 4.2 and 5.11; multiply inputs exactly inside the accumulator, rounding only at requested posit output.
- [ ] Make each corrected 32-bit product/fused kernel authoritative for Posit32 and Posit32E2; public helper names and overloads may adapt to the existing surfaces but must not retain duplicate numerical algorithms.
- [ ] Preserve NaR, overflow-to-NaR, precision checking, empty sums, exact cancellation, and explicit input-shape error contracts.
- [ ] Prove the standard dot-product and sum capacity guarantees analytically; exercise constructed range boundaries without billions of iterations.
- [ ] Compare independent exact results for product extrema, minPos-squared, chunked/streamed accumulation, ordering, and examples distinguishing fused from ordinary arithmetic.
- [ ] Provide hardware entry points and static storage configuration, actual synthesis evidence, and independent simulated/device checks for every helper.
- [ ] Update consumer fusion contracts, generation, coverage matrix, and existing Hastlayer sample regressions.

## Comments

- **Pre-implementation contract:** Original Posit Standard (2022) PDF sections 2-3 (pp. 5-7), 4 (p. 8),
  5.1 (p. 9), 5.11 (p. 11) and 6.2 (p. 12). For E2 n = 8/16/32 including Posit32, compute `q +/- a*b`
  in signed 16n-bit units of minPos squared without rounding or input mutation. Reject wrong quire widths.
  Any NaR (even times zero) or result magnitude >= `2^(16n-1)` units yields sticky MSB-only NaR.
  Sum (including a starting quire), dot, `a*b+c`, `(a+b)*c` and `a*b-c*d` retain exact intermediates;
  only posit outputs round per 4.1. Empty reductions add zero; unequal vector lengths return NaR.
- In these units maxPos is `2^(12n-24)` and maxPos squared is `2^(16n-32)`. By the triangle inequality
  every ordering fits below `2^(4n+23)` terms or `2^31` products respectively. Equality can reach the
  excluded endpoint for either sign. Use section 2's first-overflow definition and the strict bound of
  4.2 and 5.11 footnote 13, not the impossible inclusive wording of 3.2. Check constructed boundaries,
  cancellation to zero and one unit, special values, chunking, permutations and separately rounded
  counterexamples against independently decoded BigInteger products and the section 4.1 rounding oracle.
