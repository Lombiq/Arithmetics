# Posit Standard (2022) coverage matrix

The matrix inventories each required operation once; later tickets update only the rows they own. The API column names all required precision surfaces, with `Posit32` tracked as a compatibility adapter alongside `Posit32E2`. Evidence is deliberately split into compatibility preservation and normative conformance: a legacy result or a shared-kernel comparison is not a standard-correctness result.

Evidence values: `pending` means no ticket evidence recorded; `preserved` means a compatibility check passed; `verified` requires independent expected results against the PDF contract. Hardware evidence must distinguish transform/VHDL generation, vendor synthesis, and numerical simulation/device execution.

| PDF section | Operation | Public API inventory (`Posit8E2`, `Posit16E2`, `Posit32E2`, `Posit32`) | Preserved behavior | Independent standard software evidence | Hardware evidence |
|---|---|---|---|---|---|
| 3.2-3.3, 5.1 | raw encoding / NaR interpretation | Raw constructors, `NaRBitMask`, `IsNaR`, `IsNaN`, `IsNegative` on all four surfaces | Raw storage and NaN aliases preserved; IsPositive remains a raw polarity helper | Verified: independent signed-field dyadic decoder, hand-derived anchors, exhaustive posit8/16 raw inputs and posit32 boundary/seeded inputs (ticket 02) | Comparison entry-point CPU and VHDL evidence below; vendor numerical evidence deferred |
| 5.2 | negate | `Negate`, unary `-` on all four surfaces | Unary operator and shared two's-complement primitive unchanged | Verified: ticket 04 exact signed-dyadic expectations, exhaustive 8/16-bit and 32-bit boundaries/seeded inputs, NaR | Four bounded CPU entry points independently checked; Catapult VHDL approved with unary operations inlined; vendor synthesis/simulation/device deferred to 56 |
| 5.2 | abs | `Abs` on all four surfaces | Existing shared implementation unchanged | Verified: ticket 04 exact absolute values over the same exhaustive/boundary inputs, NaR | Same ticket 04 CPU/VHDL evidence; all previous approvals unchanged; vendor evidence deferred to 56 |
| 5.2 | sign | `Sign` on all four surfaces | Added posit-valued API; raw IsPositive unchanged | Verified: exact posit -1/0/1, NaR; exhaustive 8/16-bit and 32-bit boundaries/seeded inputs | Same ticket 04 CPU/VHDL evidence; vendor evidence deferred to 56 |
| 5.2 | nearestInt | `NearestInt` on all four surfaces | Added shared generated algorithm; E0-E4 regressions retained | Verified: independent BigInteger quotient/remainder and exact re-encoding, even-integer ties, exhaustive 8/16-bit and 32-bit boundaries/seeded inputs | Same ticket 04 CPU/VHDL evidence; no integer/IEEE conversion; vendor evidence deferred to 56 |
| 5.2 | ceil | `Ceiling` on all four surfaces | Added shared generated algorithm; E0-E4 regressions retained | Verified: independent exact ceiling, signed inputs/NaR and integral values beyond machine-integer range; same exhaustive/boundary inputs | Same ticket 04 CPU/VHDL evidence; vendor evidence deferred to 56 |
| 5.2 | floor | `Floor` on all four surfaces | Added shared generated algorithm; E0-E4 regressions retained | Verified: independent exact floor, signed inputs/NaR and integral values beyond machine-integer range; same exhaustive/boundary inputs | Same ticket 04 CPU/VHDL evidence; vendor evidence deferred to 56 |
| 5.2 | next | `Next` on all four surfaces | Added representation traversal API | Verified: modulo-width successor, wraparound through zero/NaR/extremes; same exhaustive/boundary inputs | Same ticket 04 CPU/VHDL evidence; vendor evidence deferred to 56 |
| 5.2 | prior | `Prior` on all four surfaces | Added representation traversal API | Verified: modulo-width predecessor, wraparound through zero/NaR/extremes; same exhaustive/boundary inputs | Same ticket 04 CPU/VHDL evidence; vendor evidence deferred to 56 |
| 5.3 | compareEqual | `==`, typed/object `Equals`, typed/object `CompareTo` on all four surfaces | Raw equality preserved; ordering corrected | Verified: ticket 02 exact-reference pair checks, including NaR self-equality | Four CPU entry points verified; Catapult VHDL approved; vendor synthesis/simulation/device deferred |
| 5.3 | compareNotEqual | `!=` on all four surfaces | Preserved raw inequality | Verified: ticket 02 exact-reference pair checks | Four CPU entry points verified; Catapult VHDL approved; vendor synthesis/simulation/device deferred |
| 5.3 | compareGreater | `>` on all four surfaces | Intentional equal/negative/NaR ordering corrections | Verified: ticket 02 exact-reference pair checks | Four CPU entry points verified; Catapult VHDL approved; six existing comparison-dependent snapshots reviewed; vendor evidence deferred |
| 5.3 | compareGreaterEqual | `>=` on all four surfaces | Added generated surface; Posit32 ordering corrected | Verified: ticket 02 exact-reference pair checks | Four CPU entry points verified; Catapult VHDL approved; vendor synthesis/simulation/device deferred |
| 5.3 | compareLess | `<` on all four surfaces | Intentional equal/cross-sign/NaR ordering corrections | Verified: ticket 02 exact-reference pair checks | Four CPU entry points verified; Catapult VHDL approved; vendor synthesis/simulation/device deferred |
| 5.3 | compareLessEqual | `<=` on all four surfaces | Added generated surface; Posit32 ordering corrected | Verified: ticket 02 exact-reference pair checks | Four CPU entry points verified; Catapult VHDL approved; vendor synthesis/simulation/device deferred |
| 5.4 | addition | `+` on all four surfaces | E2 8/16-bit results unchanged; legacy 32-bit results corrected; `Posit32`/`Posit32E2` share one generated kernel; E0/E1/E3/E4 legacy addition and regressions retained | Verified: ticket 05 exact BigInteger sums with the shared section 4.1 `PositRoundingReference.Round` oracle; all 65,536 posit8 pairs, 32,224 posit16 and 43,616 posit32 hard/seeded pairs (NaR/zero, cancellation, every scale gap, ties, clamping); `Posit32` bit-identical to `Posit32E2`; source-order expressions vs explicit fusion | Four bounded CPU entry points independently checked, including rounding-sensitive expressions; Catapult VHDL approved; six existing Posit32 sample snapshots audited; vendor synthesis/simulation/device deferred to 56 |
| 5.4 | subtraction | `-` on all four surfaces | Remains `a + (-b)` with exact negation; same compatibility as addition | Verified: ticket 05 exact differences over the same vectors; `a - a` returns zero and NaR precedes zero shortcuts | Same ticket 05 CPU/VHDL evidence; vendor synthesis/simulation/device deferred to 56 |
| 5.4 | multiplication | `*` on all four surfaces | E2 8/16-bit finite products unchanged and NaR propagation (including `0 * NaR`) corrected; legacy 32-bit products corrected; all four surfaces use one generated, constant-size `MultiplyBits` per width built on the shared E2 emitters (`Posit32` and `Posit32E2` bit-identical); `* int` and E0/E1/E3/E4 legacy products and regressions retained | Verified: ticket 06 exact BigInteger products rounded once by the shared section 4.1 `PositRoundingReference.Round` oracle; all 65,536 posit8 pairs, 145,924 posit16 and 59,536 posit32 core pairs (NaR/zero, signs, every exactly representable power of two, regime/exponent patterns, clamps) plus seeded, multiplier-sweep and exact-tie vectors; 17 of 17 non-equivalent kernel mutants killed (a further NaR mutant is caught by non-termination, two variants are proven equivalent); bit-identical to the pre-unification kernel over all 2^32 posit16 pairs and 4.2e9 structured and random posit32 pairs | Four bounded CPU entry points independently checked; Catapult VHDL approved with the kernel inlined into each `op_Multiply`; six existing Posit32 sample snapshots audited against the pre-ticket baseline and again after the shared-emitter unification; vendor synthesis/simulation/device deferred to 56 |
| 5.4 | division | `/` on all four surfaces | Intentional corrections: one generated E2 algorithm replaces both legacy 32-bit paths (0/NaR and Posit32 0/0 now NaR; exact remainder-decided rounding); non-E2 extensions and generated regressions retained | Verified: ticket 07 exact rational quotients rounded by the shared section 4.1 reference; all 65,536 posit8 pairs; 16/32-bit boundary, power-of-two, near-tie and seeded pairs; Posit32 equals Posit32E2 | Four bounded CPU entry points independently checked; new Catapult VHDL approved; three Posit32Advanced snapshots audited as intentional division changes; vendor synthesis/simulation/device deferred to 56 |
| 5.5 | sqrt | `Sqrt` on all four surfaces | [Ticket 30](issues/30-sqrt.md): one generated E2 kernel corrects both 32-bit paths; exhaustive 8/16-bit results unchanged; non-E2 implementations retained | Verified: `PositSqrtTests` compares raw roots with independently squared section 4.1 boundaries, exhaustive 8/16-bit and both 32-bit surfaces on square neighbors, hard rounding, extremes and seeded inputs | Four `PositSqrtCalculator` CPU entries independently checked; Catapult VHDL approved; three Posit32Advanced approvals audited; vendor synthesis/simulation/device deferred to 56 |
| 5.5 | rSqrt | `RSqrt` on all four surfaces | [Ticket 31](issues/31-reciprocal-sqrt.md): new generated rational-radicand variant of `Sqrt`; existing kernels unchanged | Verified: `PositSqrtTests` compares 1 with x times squared U1 boundaries; exhaustive 8/16-bit, both 32-bit surfaces on reciprocal squares, extremes, seeded boundary neighbors and double-rounding cases | Four `PositRSqrtCalculator` CPU entries independently checked; Catapult VHDL approved; vendor synthesis/simulation/device deferred to 56 |
| 5.5 | exp | `Exp` on all four surfaces | Pending | Pending | Pending |
| 5.5 | expMinus1 | `ExpMinus1` on all four surfaces | Pending | Pending | Pending |
| 5.5 | exp2 | `Exp2` on all four surfaces | [Ticket 17](issues/17-certified-exp2-posit8.md) byte table retained; [ticket 18](issues/18-certified-exp2-wide-formats.md) shares one generated wide kernel; non-E2 unchanged | Verified: `PositExp2Reference` exact powers and dyadic enclosures for every 8/16-bit input and both 32-bit surfaces on ties, saturation, hard and seeded cases; `PositExp2Tests` certifies all reduced fractions | Four `PositExp2Calculator` entries checked on CPU; Catapult VHDL approved; synthesis, latency/resources, simulation and device checks deferred to 56 |
| 5.5 | exp2Minus1 | `Exp2Minus1` on all four surfaces | Pending | Pending | Pending |
| 5.5 | exp10 | `Exp10` on all four surfaces | Pending | Pending | Pending |
| 5.5 | exp10Minus1 | `Exp10Minus1` on all four surfaces | Pending | Pending | Pending |
| 5.5 | log | `Log` on all four surfaces | Pending | Pending | Pending |
| 5.5 | logPlus1 | `LogPlus1` on all four surfaces | Pending | Pending | Pending |
| 5.5 | log2 | `Log2` on all four surfaces | Pending | Pending | Pending |
| 5.5 | log2Plus1 | `Log2Plus1` on all four surfaces | Pending | Pending | Pending |
| 5.5 | log10 | `Log10` on all four surfaces | Pending | Pending | Pending |
| 5.5 | log10Plus1 | `Log10Plus1` on all four surfaces | Pending | Pending | Pending |
| 5.5 | sin | `Sin` on all four surfaces | Pending | Pending | Pending |
| 5.5 | sinPi | `SinPi` on all four surfaces | Pending | Pending | Pending |
| 5.5 | cos | `Cos` on all four surfaces | Pending | Pending | Pending |
| 5.5 | cosPi | `CosPi` on all four surfaces | Pending | Pending | Pending |
| 5.5 | tan | `Tan` on all four surfaces | Pending | Pending | Pending |
| 5.5 | tanPi | `TanPi` on all four surfaces | Pending | Pending | Pending |
| 5.5 | arcSin | `ArcSin` on all four surfaces | Pending | Pending | Pending |
| 5.5 | arcSinPi | `ArcSinPi` on all four surfaces | Pending | Pending | Pending |
| 5.5 | arcCos | `ArcCos` on all four surfaces | Pending | Pending | Pending |
| 5.5 | arcCosPi | `ArcCosPi` on all four surfaces | Pending | Pending | Pending |
| 5.5 | arcTan | `ArcTan` on all four surfaces | Pending | Pending | Pending |
| 5.5 | arcTanPi | `ArcTanPi` on all four surfaces | Pending | Pending | Pending |
| 5.5 | sinH | `SinH` on all four surfaces | Pending | Pending | Pending |
| 5.5 | cosH | `CosH` on all four surfaces | Pending | Pending | Pending |
| 5.5 | tanH | `TanH` on all four surfaces | Pending | Pending | Pending |
| 5.5 | arcSinH | `ArcSinH` on all four surfaces | Pending | Pending | Pending |
| 5.5 | arcCosH | `ArcCosH` on all four surfaces | Pending | Pending | Pending |
| 5.5 | arcTanH | `ArcTanH` on all four surfaces | Pending | Pending | Pending |
| 5.6 | hypot | `Hypot` on all four surfaces | Pending | Pending | Pending |
| 5.6 | pow | `Pow` on all four surfaces | Pending | Pending | Pending |
| 5.6 | arcTan2 | `ArcTan2` on all four surfaces | Pending | Pending | Pending |
| 5.6 | arcTan2Pi | `ArcTan2Pi` on all four surfaces | Pending | Pending | Pending |
| 5.7 | fMM | `FMM` on all four surfaces | Pending | Pending | Pending |
| 5.8 | compound | `Compound` on all four surfaces | Pending | Pending | Pending |
| 5.8 | rootN | `RootN` on all four surfaces | Pending | Pending | Pending |
| 3.4, 5.11, 6.2 | pToQ | Explicit `(Quire)posit` on all four surfaces | One generated E2 algorithm; `Posit32` delegates; 128/256/512-bit width retained in `Size` | Ticket 08: `PositQuireConversionTests` checks every limb against independently scaled section 3.3 values, all posit8/16 and boundary/seeded posit32 inputs, including NaR and round trips | `PositQuireConversionCalculator` CPU vectors and Catapult VHDL at each width; synthesis/simulation/device deferred to 56 |
| 3.4, 5.1, 5.11 | qNegate | `-q` at 128/256/512 bits | Exact zero minus operand; independent storage | [Ticket 09](issues/09-quire-unary-additive.md#comments): `PositQuireArithmeticTests` vs signed BigInteger, including zero, NaR and extrema | `PositQuireArithmeticCalculator` CPU vectors and Catapult VHDL at each width; synthesis/simulation/device deferred to 56 |
| 3.4, 5.1, 5.11 | qAbs | `Quire.Abs(q)` at all three widths | Sign-selected exact magnitude, preserves NaR | Ticket 09: independent magnitude, both signs, non-aliasing | Same ticket 09 CPU and VHDL coverage; FPGA tools deferred to 56 |
| 3.2, 5.1, 5.11 | qAddP | `q + p` on all four posit surfaces | Generated exact pToQ then checked qAddQ | Ticket 09: section 3 decoder, every posit8/16, seeded and boundary posit32, sum limit | Same ticket 09 CPU and VHDL coverage including Posit32; FPGA tools deferred to 56 |
| 3.2, 5.1, 5.11 | qSubP | `q - p` on all four posit surfaces | Generated exact pToQ then checked qSubQ | Ticket 09: same scaled inputs, exact cancellation, signed overflow and NaR | Same ticket 09 CPU and VHDL coverage including Posit32; FPGA tools deferred to 56 |
| 3.4, 5.1, 5.11 | qAddQ | `q + r` at all three widths | Corrects modular wrap, NaR and width mismatch | Ticket 09: BigInteger sums, full limb carry chains, signed extrema, sticky NaR | Same ticket 09 CPU and VHDL coverage plus Catapult/Xilinx fused approvals; FPGA tools deferred to 56 |
| 3.4, 5.1, 5.11 | qSubQ | `q - r` at all three widths | Same adder with complemented right operand and carry-in | Ticket 09: BigInteger differences, limb borrows, cancellation, one-unit residuals, seeded and invalid widths | Same ticket 09 CPU and VHDL coverage; FPGA tools deferred to 56 |
| 5.11 | qMulAdd | Matching-precision quire multiply-add | Pending | Pending | Pending |
| 5.11 | qMulSub | Matching-precision quire multiply-subtract | Pending | Pending | Pending |
| 3.4, 4.1, 5.11, 6.2 | qToP | `Quire` constructor argument on all four posit surfaces | Shared generated constructor fixes NaR, least bit, scale, sticky rounding and operand mutation; rejects mismatched widths | Ticket 08: `PositQuireReference` signed integers and independent `Round`; both signs of every interior posit8/16 U1 tie and neighbors, posit32 regime patterns, every leading bit, dense seeded tails and extrema | Same CPU and Catapult coverage; Posit32Fused Catapult and Xilinx conversion changes audited; synthesis/simulation/device deferred to 56 |
| 6.1 | precision conversion | All six directed E2 8/16/32 conversions; `Posit32` compatibility conversions | Widening remains exact; narrowing now follows standard rounding and saturation | Verified: independent exact-rational oracle; exhaustive 8/16-bit sources and all 32-bit target-boundary ties/neighbors; all six directions and `Posit32` adapters | Six bounded raw-memory entry points; CPU outputs and Catapult VHDL approved; vendor synthesis/simulation/device deferred to ticket 56 |
| 6.3 | decimal parse | `Parse`, `TryParse`, static `ParseDecimal` on all four surfaces | Static/instance signatures retained; [ticket 15 grammar](issues/15-exact-decimal-parsing.md#comments) replaces double parsing, grouping and ambient `TryParse` culture; non-E2 unchanged | `PositDecimalParsingTests`: shared `PositDecimal` and generated E2 rounding checked against independent decimal rationals for all signed posit8 interior U1 ties and neighbors, regime and seeded posit16/32 cases, extreme exponents, zero, NaR, equivalent spellings and errors | `PositDecimalParsingCalculator`: four bounded CPU entry points checked for raw bits and statuses; Catapult VHDL approval; synthesis/simulation/device and costs deferred to 56 |
| 6.3 | decimal format | `ToString` adapters on all four surfaces | Pending | Pending | Pending |
| 6.4 | integer conversion | Signed/unsigned 8/16/32/64-bit constructors, explicit output casts and `IConvertible` methods on all four surfaces | Shared `GenerateIntegerMembers` kernels replace truncation/saturation with nearest-even then range checking; MSB-only sentinel in both directions; `int` operators convert first; non-E2 unchanged | Ticket 12 `PositIntegerTests` and generated tests: independent section 4.1 rational rounding and exact dyadic quotient/remainder; exhaustive 8-bit integer and posit8/16 inputs, extrema, ties, range transitions, seeded vectors and mixed operators | `PositIntegerConversionCalculator`: four 21-cell CPU entry points checked against `PositIntegerReference` in both directions; Catapult VHDL approval; synthesis/simulation/device deferred to 56 |
| 6.4 | wide/native integer conversion | Int128/UInt128 and native-sized conversions on all four surfaces | Pending | Pending | Pending |
| 6.5 | IEEE binary conversion | `Half`/`float`/`double` constructors, explicit casts, `ToSingle`/`ToDouble` and raw `From...Bits`/`To...Bits` on all four surfaces | Shared `GenerateIeeeMembers` fixes lost bits and -minPos; nearest-even IEEE output; non-E2 unchanged with extension regressions | [Ticket 14 contract](issues/14-ieee-conversions.md#comments): `PositIeeeTests` and generated tests use exact dyadics, section 4.1 rounding and independent quotient/remainder; exhaustive binary16 and posit8/16 inputs, wide ties, extrema, exceptions and seeded encodings | `PositIeeeConversionCalculator`: four ten-cell CPU entry points checked against `PositIeeeReference`, Catapult VHDL approval for all 24 conversions; synthesis/simulation/device deferred to 56 |

## Ticket 01 evidence

| Scope | API/source | Preserved behavior | Independent standard correctness | Hardware |
|---|---|---|---|---|
| Raw uint32 two's-complement and absolute-magnitude primitives | Shared method emitter in `PositTemplate.tt`; generated partial `Posit32` and generated `Posit32E2` APIs | Verified by `Posit32AndPosit32E2ShareEquivalentBitOperations` against raw bit formulas for zero, NaR, signed extremes, and representative encodings | Not applicable: this refactor makes no Posit numerical-correctness claim | Hastlayer transformation/VHDL regression passed (40/40; approved snapshots unchanged); vendor synthesis/simulation/device evidence deferred |

`Posit32` and `Posit32E2` currently expose different adapters and have divergent numeric kernels. Ticket 01 does not certify their existing standard-operation results. See ticket 01 comments for the mapped correction tickets; ticket 56 audits that all those corrections converge on one shared implementation/generation source.

## Ticket 02 evidence

`PositEncodingReference` evaluates section 3.3's original signed fields into exact integer/binary-exponent pairs,
independent of production decoding or IEEE conversion. Hand-derived anchors validate positive/negative values,
zero/NaR, truncated exponent and regime fields, minPos and maxPos. E2 tests decode all 256 posit8 and 65,536 posit16
encodings, exhaust the 65,536 posit8 comparison pairs, traverse self/zero/NaR/adjacent posit16 pairs, and check
posit32 regime boundaries plus 4,096 seeded inputs and 8,192 seeded pairs per larger surface. Expected comparisons
use exact dyadics and independently agree with signed integer ordering. Every public comparison/equality surface
is checked; IEEE conversion, production numerical component helpers and rounding are not certified by these tests.

The existing 285 Arithmetics regressions remain enabled; all 307 tests pass, including new E0-E4 comparison checks.
`Posit32` and `Posit32E2` now share one template-emitted CompareTo algorithm, with declarations anchored for metadata
stability. Corrected ordering and added NaR/relational APIs are documented in `Readme.md`; no extension profile was removed.
Two forced MSBuild/T4 passes reproduce all 34 project-owned outputs identically.

`PositComparisonCalculator` supplies raw-memory comparison entry points for all four surfaces. Its CPU checks
exhaust posit8 pairs and compare larger boundary/seeded results against signed-integer flags. The new Catapult VHDL
approval includes signed casts at each precision and inlined typed comparison. The six existing Posit32 sample
snapshot updates were reviewed as intentional comparison corrections (remaining semantic blocks unchanged under
local-variable alpha-renaming), not blanket reapproval. Full VHDL suite: 44/44. Whole-solution rebuild: zero warnings/errors.
Vendor synthesis, simulation, device execution and hardware-dependent DynamicTests remain deferred evidence gaps.
