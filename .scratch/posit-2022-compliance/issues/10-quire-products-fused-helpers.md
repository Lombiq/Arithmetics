# 10: Complete quire products and existing fused conveniences

**What to build:** Exact qMulAdd/qMulSub and compatible once-rounded sums, dot products, multiply-add, add-multiply, and four-argument product-difference conveniences.

**Blocked by:** 09: Complete quire unary and additive arithmetic.

**Status:** done

- [x] Cover E2 8/16/32 and Posit32 under sections 4.2 and 5.11; multiply inputs exactly inside the accumulator, rounding only at requested posit output.
- [x] Make each corrected 32-bit product/fused kernel authoritative for Posit32 and Posit32E2; public helper names and overloads may adapt to the existing surfaces but must not retain duplicate numerical algorithms.
- [x] Preserve NaR, overflow-to-NaR, precision checking, empty sums, exact cancellation, and explicit input-shape error contracts.
- [x] Prove the standard dot-product and sum capacity guarantees analytically; exercise constructed range boundaries without billions of iterations.
- [x] Compare independent exact results for product extrema, minPos-squared, chunked/streamed accumulation, ordering, and examples distinguishing fused from ordinary arithmetic.
- [x] Provide hardware entry points, static storage configuration, CPU checks and VHDL approvals for every helper. FPGA-tool evidence deferred below.
- [x] Update consumer fusion contracts, generation, coverage matrix, and existing Hastlayer sample regressions.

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
- `GenerateQuireProduct` decodes nonzero finite magnitudes in at most n-1 regime steps. The hidden bits
  sit at n-2; their full product is below `2^(2n-2)` (at most 62 bits). Move it by the sum of scales
  plus `8n-16 - 2(n-2)` bits. Negative shifts remove only padding because each factor is a multiple
  of minPos. The largest shift plus the product width is at most `16n-30`, so at most two in-bounds
  limbs suffice. Apply exact quire negation for opposite signs. `WriteFusedMembers` builds on this
  product and ticket 09's checked adder; distribute `(a+b)*c` before accumulation. No intermediate
  posit conversion. Partial declarations retain Posit32 metadata order; fMM and non-E2 outputs unchanged.
- `PositQuireReference.FusedInputs` covers all posit8 pairs, wider core pairs, 6,144 seeded quadruples
  per width, special combinations, U1 ties and adjacent units, and capacities by seeding one or two terms
  below overflow. `FusedResults` multiplies independently decoded fixed-point integers and removes one
  scale factor. Generated tests also check permutations, chunking, minPos-squared residuals, clamps,
  input preservation, mismatches and sticky overflow. The SDK checks the same oracle via SimpleMemory.
- `PositQuireProductCalculator` uses fixed two-term vectors (zero-padded) and one quire precision per
  transformation. Both limb array settings are n/4; inlining is disabled to share the adder. Oversize
  first lengths yield NaR for both sums and dot, mismatched lengths for dot only. Scalar outputs ignore
  lengths. The exact outputs allow streaming. Inspected shape guards, product widths, shifts, sign,
  limb and output addressing. With type names normalized the two 32-bit product and fused processes
  agree up to bijective local renames. Hastlayer writes class arguments back: the first sum term
  creates independent storage, avoiding both parameter reassignment and a non-rebindable class alias.
- Existing Posit32Fused: the CPU sample retains a minPos residual across three chunks. The 160-term
  HDL loop now handles the first term separately; exact pToQ and addition already propagate NaR.
  Each Catapult and Xilinx approval drops the redundant NaR mask constructor, equality, left shift
  and array-constructor proxy, plus IsNaN without inlining. Excluding the changed FusedSum, all
  remaining processes were checked token-for-token: 13 identical and two bijective local-only renames
  without inlining; five identical and five bijective renames with inlining.
- Before integrating ticket 16: SDK 10.0.405; two forced passes matched all 34 outputs. Main Debug
  analyzer rebuild and NuGet Release build: zero warnings/errors. Arithmetics 473/473, full VHDL
  109/109, NuGet Debug 1/1.
- **After integrating ticket 16** (SDK `187cdc62`, Arithmetics `adb6d13`): both forced passes matched
  all 34 outputs and the merged files. Both analyzer builds remained clean; Arithmetics 476/476,
  full VHDL 111/111, NuGet Debug 1/1. The six ticket 10 approvals did not change during integration.
- **After integrating ticket 19** (SDK `355cb0e9`, Arithmetics `ac113d9`): two forced generations
  matched all 34 outputs and the merge index. Both analyzer builds had zero warnings/errors;
  Arithmetics 490/490, full VHDL 115/115, NuGet Debug 1/1. All six ticket 10 approval blobs
  are identical to SDK `f19ad663`.
- [ ] Ticket 56: synthesize each helper and precision, measure resources, simulate against independent
  expectations and run device checks. CPU and VHDL approvals are not numerical FPGA evidence.
