# Lombiq Arithmetics

[![Lombiq.Arithmetics NuGet](https://img.shields.io/nuget/v/Lombiq.Arithmetics?label=Lombiq.Arithmetics)](https://www.nuget.org/packages/Lombiq.Arithmetics/)

## About

[Next-generation arithmetic](https://posithub.org/) implementations, improved floating point number types for .NET, written in C#. Includes the following number types:

- Posit: a drop-in replacement for standard `float`s and `double`s that provides more accurate results with fewer bits. Can be used in any .NET software that needs better accuracy than `double`s. For more info see the "[Beating Floating Point at its Own Game: Posit Arithmetic](http://www.johngustafson.net/pdfs/BeatingFloatingPoint.pdf)" white paper.
- Unum: similar to posit but with a more complex implementation, a prior idea; just a basic proof of concept. For more info see the [compilation of unum resources](](http://www.johngustafson.net/unums.html) on Dr. John Gustafson's website.

This project was developed as part of [Hastlayer](https://hastlayer.com/), the .NET HLS tool that converts .NET programs into equivalent logic hardware implementations. Both the posit and unum implementation can be automatically converted into FPGA-implemented logic hardware.

We've written a detailed whitepaper about our posit implementation and its results. You can download the whitepaper for free by visiting the link found on our [Next Generation Arithmetic with Hastlayer page](https://hastlayer.com/arithmetics).

This project is developed by [Lombiq Technologies Ltd](https://lombiq.com/). Commercial-grade support is available through Lombiq.

## About unum

Unum is a new number format invented by Dr. John L. Gustafson that can be used to store any number with exact precision (or known error). It can be used to achieve better range and accuracy than IEEE floating point formats while eliminating the algebraic errors that the IEEE floats are prone to.

For more about its advantages see: [http://ubiquity.acm.org/article.cfm?id=2913029](http://ubiquity.acm.org/article.cfm?id=2913029).

## Editing generated posit code

The T4 templates are the source of truth for these generated files:

- `Posit\PositTemplate.tt` generates the `Posit8E*`, `Posit16E*`, and `Posit32E*` types.
- The same template generates `Posit\Posit32.Generated.cs`, a partial `Posit32` containing members shared with generated posit types.
- For decimal interchange it generates the string and buffer adapters, E2 decoding and parse rounding; `Posit\PositDecimal.cs` is the hand-maintained shared digit kernel.
- `Posit\PositHelper.tt` generates the integer helper overloads in `Posit\PositHelper.cs`.
- `Lombiq.Arithmetics.Tests\PositTests\FixedSizePositTests.tt` generates the corresponding `Posit*E*Tests.cs` files.

Editing generated code is **template-only**: change the owning `.tt` or shared `.ttinclude` and let the generator produce
the `.cs` outputs. Never edit generated files directly, even temporarily or with a formatter/code-fix tool. This includes
numerical fixes, API changes, test changes, formatting, and analyzer fixes: direct edits will be overwritten by the next build.
Check the projects' `ArithmeticTemplate` and `ArithmeticGeneratedFile` items for source ownership and the complete output
set, including the primary outputs of multi-file templates. `Posit32.cs` (without an E suffix), `Posit.cs`, and `Quire.cs`
are currently hand-maintained; this rule does not prohibit changes to hand-maintained C#.

Normal builds in Visual Studio, Rider, and `dotnet build` regenerate these files when a template, the shared
`CodeGeneration/TemplateFileManager.ttinclude`, or generation configuration changes, or an expected output is missing.
Unchanged builds skip template execution. Each project regenerates its own group of templates together.
The `T4.BuildTools` package is restored automatically; no extension, global tool, or machine-specific configuration is
required to build. Visual Studio also exposes regeneration through the template's **Run Custom Tool** action.
Keep the executable C# blocks in templates compatible with C# 5, as Visual Studio's MSBuild uses the .NET Framework
template compiler. This does not restrict the C# language version of the generated arithmetic code.

To explicitly run the incremental generation target, use
`dotnet msbuild Lombiq.Arithmetics.csproj -t:GenerateArithmeticSources` after restoring the project. Build the test project
to regenerate its templates as well. Generated files remain separate and checked into source control; review and commit
them together with template changes. The comment-only output of each multi-file template lists its generated files.
The templates and the generated files use Windows newlines on every platform (see `.gitattributes`), so a build doesn't
leave pending changes in Git.
If you change the supported posit environments, update both template loops and the expected output list in
`CodeGeneration/CodeGeneration.targets`.

For every generated-code change, regenerate all affected implementation and test outputs before reviewing the diff and
running the relevant tests. Confirm generation actually executed: an up-to-date build that skipped the templates is not
a regeneration check. A second actual generation pass must reproduce the same files without further changes. Include the
template/shared-input changes and their regenerated outputs together in the same change; no generated-only fix may remain.

## Posit comparison behavior (2022 standard)

Fixed-size E0-E4 types and `Posit32` compare their raw encodings as signed two's-complement integers.
All six comparison operators, typed/object `CompareTo`, and equality agree: equal inputs are neither greater nor
less; negative real values retain numerical order; NaR equals itself and precedes every real value.
This intentionally corrects former strict-comparison behavior (including equal and negative operands).
Generated types now also expose `<=` and `>=`. `Posit32` and `Posit32E2` share one template-generated comparison body.

`NaRBitMask` and `IsNaR()` name the MSB-only Not-a-Real value; `NaNBitMask` and `IsNaN()` remain compatibility aliases.
`IsNegative()` identifies only negative real values, never NaR or zero. Existing `IsPositive()` is a raw sign-bit
polarity helper, not the standard `sign` function: it returns true for zero and false for NaR. NaR has no mathematical
sign. These encoding/comparison checks do not claim correctness of arithmetic, rounding, or IEEE/text conversions.

## Posit precision conversions (2022 standard)

The E2 `Posit8E2`, `Posit16E2`, and `Posit32E2` types support explicit conversions between all precisions; `Posit32`
also provides compatibility adapters for these conversions. Widening appends zero representation bits exactly.
Narrowing follows Posit Standard (2022), sections 4.1 and 6.1: exact values are preserved, finite overflow clamps to
signed maxPos, nonzero underflow clamps to signed minPos, and ties use the literal appended-one extended-representation
boundary with an even least-significant encoding bit. Zero and NaR are preserved. Other exponent-size conversions remain
extensions and are not certified by this E2 compliance claim.

## Posit and quire conversions (2022 standard)

`(Quire)posit` converts exactly; `new Posit8E2(q)`, `new Posit16E2(q)`, `new Posit32E2(q)` and `new Posit32(q)`
round once without modifying `q` (sections 3.4, 4.1, 5.11 and 6.2). Both directions preserve zero and MSB-only
NaR. The two 32-bit types share the same generated algorithms.

| Posit precision | `Quire.Size` (bits) | `Segments` (low limb first) | `QuireFractionSize` |
| --- | --- | --- | --- |
| 8 | 128 | 2 | 48 |
| 16 | 256 | 4 | 112 |
| 32 | 512 | 8 | 240 |

Each finite quire is a two's-complement integer in 64-bit limbs, scaled by minPos squared (`2^-QuireFractionSize`).
`new Quire(segments)` now infers the width from all supplied limbs; pass the full width explicitly to zero-pad
shorter arrays. A mismatched width or limb count throws `ArgumentException` instead of reinterpreting the storage.
Raw limbs do not identify a nonstandard exponent size; do not interchange E2 and extension data.

The posit significand spans at most two limbs when placed at its exact scale. In reverse, a low-to-high pass takes
the magnitude with carry and retains the highest nonzero limb, its predecessor and the OR of all lower limbs.
At most 63 shifts normalize this pair. The leading 32 bits suffice through the appended-one boundary; all lower
bits contribute to the tie decision. This fixes lost low bits, negative scale handling and the former zero result
for a one-unit residual: nonzero underflow yields signed minPos, and finite overflow yields signed maxPos.
These guarantees do not apply to non-E2 extensions.

For Hastlayer, transform the two `PositQuireConversionCalculator` methods for **one** precision together, fixing
`Quire.Segments` to the corresponding length above. Cell 0 is the raw posit and cells 1 onward are the quire in
least-significant-first 32-bit words. The 32-bit compatibility result starts at cell 17. Allocate 5, 9 or 33 cells
respectively for either direction. The hardware layout fixes the width; it does not transport a runtime size.

## Quire unary and additive arithmetic (2022 standard)

For matching E2 precisions above, `-q`, `Quire.Abs(q)`, `q + p`, `q - p`, `q + r` and `q - r` implement
section 5.11, where `p` is a posit and `q` and `r` are quires. The posit is converted exactly before the
operation. No rounding occurs until conversion back to a posit. `q + uint` still adds raw quire units, **not**
an integer-valued posit. `~q` is a raw complement, not negation; it now returns a copy instead of modifying `q`.
All six operations return independent storage. Use `q += p` to replace the accumulator; other references to
the old value remain unchanged.

Addition and subtraction now reject empty, partial-limb or mismatched storage with `ArgumentException`.
NaR propagates and signed overflow yields NaR instead of wrapping. At width `w`, finite signed integer
magnitudes are strictly below `2^(w-1)`; the excluded negative endpoint is already MSB-only NaR. In these
units maxPos is `2^(12n-24)`, so sums of fewer than `2^(4n+23)` finite posits always fit. That many maxPos
terms of one sign reach NaR (the first possible overflow, sections 2 and 3.2).

For Hastlayer, select one `PositQuireArithmeticCalculator.CalculatePosit8/16/32` entry point per design.
Set `System.UInt64[] Lombiq.Arithmetics.Quire::Segments` and its `Segments()` getter to 2/4/8 limbs
respectively and disable method inlining to share one adder across the operations.
Cell 0 holds the raw posit `p`. Consecutive quire blocks of 4/8/16 low-first 32-bit words hold the inputs
`q`, `r` and outputs `-q`, `Abs(q)`, `q + r`, `q - r`, `q + p`, `q - p`. At 32 bits two extra blocks repeat
the last two outputs using `Posit32`. Allocate 33/65/161 cells respectively. Width is fixed at transformation
time, not supplied by the device caller.

## Quire products and explicit fusion (2022 standard)

On `Posit8E2`, `Posit16E2`, `Posit32E2` and `Posit32`, `MultiplyIntoQuire(a, b)` returns the exact product.
`QuireMultiplyAdd(q, a, b)` and `QuireMultiplySubtract(q, a, b)` return `q + a*b` and `q - a*b` in new
storage (section 5.11). For a streaming dot product, start with a zero quire of the matching width, assign
`q = Posit32.QuireMultiplyAdd(q, a, b)` for each pair and round only at the end with `new Posit32(q)`.
Use `q = Posit32.FusedSum(chunk, q)` for streaming sums. A wrong quire width throws `ArgumentException`,
even for an empty chunk. NaR propagates (including the formerly zero `MultiplyIntoQuire(0, NaR)`); quire
overflow produces sticky NaR. A finite product can be as small as one quire unit, not one posit unit.

`FusedSum(x)`, `FusedDotProduct(x, y)`, `FusedMultiplyAdd(a, b, c)`, `FusedAddMultiply(a, b, c)` and
`FusedMultiplyMultiplySubtract(a, b, c, d)` round the exact sum, dot product, `a*b+c`, `(a+b)*c` and
`a*b-c*d` once (sections 4.1-4.3). Supply non-null arrays. Empty sums and empty dot products give zero;
unequal dot lengths give NaR. Ordinary operators still round separately: `FusedAddMultiply(maxPos, maxPos,
minPos)` gives 2, but `(maxPos + maxPos) * minPos` gives 1.

In quire units, maxPos squared is `2^(16n-32)`. Starting at zero, **fewer than** `2^31` finite products
fit in any order by the triangle inequality. Exactly `2^31` like-signed maximum products reach the reserved
magnitude `2^(16n-1)`, just as `2^(4n+23)` maximum summands do. This follows section 4.2 and section 5.11
footnote 13; the inclusive wording in section 3.2 cannot hold at the endpoint.

For Hastlayer, use `PositQuireProductCalculator.CalculatePosit8/16/32E2/32` with the same fixed limb
settings and inlining disabled as for additive arithmetic. Allocate 27/43/75 cells for 8/16/32 bits.
Cells 0-3 hold raw `a,b,c,d`, cells 4-5 the unsigned lengths (0-2) of `[a,c]` and `[b,d]`. Unused
vector elements count as zero. Cells 6-10 return the five rounded results in the order above. Starting
at cell 11 are four low-word-first quire blocks: input `q`, `q+a*b`, `q-a*b`, and `q+sum`. Unequal or
oversize lengths give NaR for the dot product; an oversize first vector also gives NaR for both sums.
The scalar expressions always use all their arguments. Stream longer inputs via the unrounded quire
results, not by adding rounded chunk results.

## Posit integer conversions (2022 standard)

`Posit8E2`, `Posit16E2`, `Posit32E2` and `Posit32` accept `sbyte`, `byte`, `short`, `ushort`, `int`, `uint`, `long`,
`ulong`, `Int128`, `UInt128`, `nint` and `nuint` constructors and convert back by explicit cast. The fixed 8-64-bit
types also have corresponding `IConvertible` methods.
Section 6.4 reserves the input bit pattern with only the top bit set, **even for unsigned types**.
For example, `new Posit32((byte)128)` is NaR, but `new Posit32(128)` is 128. To supply that numeric value, widen
the integer first. For an existing posit encoding, use `fromBitMask: true` to bypass numerical conversion.
All other integers round directly to the target posit per section 4.1, without a floating-point intermediate.
The `int` arithmetic overloads still convert first and then perform one separately rounded operation.

Integer output uses section 5.2 `nearestInt` (ties to the even integer) before checking range, not truncation
or saturation. For example, -0.5 converts to unsigned zero; -0.75 converts to the target sentinel. NaR and
out-of-range results return the target MSB alone: the signed minimum or the unsigned midpoint. That pattern
can also be an in-range result, so it does not uniquely indicate failure. `int.MaxValue` rounds to 2^31 in
posit32 and therefore converts back to `int.MinValue`. Non-E2 extensions retain their legacy conversions.

The SDK's `PositIntegerConversionCalculator` uses 21 32-bit cells per call. Cells 0-1 contain the integer
(low word first), cell 2 an independent posit encoding. Cells 3-10 return posits for the low 8, 16, 32 and
64 bits, signed then unsigned at each width. Cells 11-20 return integers in that order (zero-extended raw bits,
low word first). The same generated kernels serve both 32-bit posit types.

`nint` and `nuint` use the **process** width, not the OS or FPGA width. For hardware, use the matching
fixed-width conversions in `PositIntegerConversionCalculator` on every target:

| .NET process | Native formats | Integer input cells | Posit output cells | Integer output cells |
| --- | --- | --- | --- | --- |
| 32-bit (e.g. x86) | `int`, `uint` | 0 | 7, 8 | 15, 16 |
| 64-bit (e.g. x64) | `long`, `ulong` | 0-1 | 9, 10 | 17-18, 19-20 |

For 128-bit hardware conversions use `FromInt128Bits(ulong low, ulong high, bool signed)` and
`ToInt128Bits(bool signed, out ulong high)` (returns the low limb). Supply raw two's-complement bits for signed
values. Both limbs participate in rounding; for example, posit32 rounds 2^118 to `0x7FFFFFFE` but 2^118 + 1
to `0x7FFFFFFF`. The SDK's `PositWideIntegerConversionCalculator` takes 11 cells: 0-3 hold the integer,
4 an independent posit and 5 the signed flag (0 unsigned, 1 signed) for both directions. Cell 6 returns the
posit, cells 7-10 the integer, low word first. Transform both integer samples with method inlining disabled.

## Posit IEEE binary conversions (2022 standard)

`Posit8E2`, `Posit16E2`, `Posit32E2` and `Posit32` accept `Half`, `float` and `double` constructors and
convert back by explicit cast. `IConvertible.ToSingle` and `ToDouble` use those casts. Each conversion rounds
directly to its destination, without passing through a narrower floating-point type.

- Both IEEE zeros become posit zero. Every infinity and NaN becomes NaR. Other inputs, including subnormals,
  round per section 4.1: nonzero magnitudes clamp to minPos or maxPos outside the range; inside, the appended-one
  encoding decides rounding with ties to even. This corrects lost low bits, e.g. `new Posit32(0.999)` is `0x3FFBE76D`.
- Posit zero becomes positive zero; NaR becomes a quiet NaN. Finite outputs use round-to-nearest, ties-to-even,
  the normal .NET and hardware mode and the only mode exposed. All finite values fit exactly in `double`.
  `float` can round the significand; `Half` can also produce subnormals, signed zero or signed infinity.
  In particular, raw posit32 `0xFFFFFFFF` converts to exactly -2^-120 in `float` and `double`.

For hardware use `FromHalfBits`/`ToHalfBits` (`ushort`), `FromSingleBits`/`ToSingleBits` (`uint`) and
`FromDoubleBits`/`ToDoubleBits` (`ulong`). These use the same integer kernels as the typed APIs.
The SDK's `PositIeeeConversionCalculator` takes ten 32-bit cells: cells 0-1 hold the IEEE input (low word first),
cell 2 an independent posit encoding. Cells 3-5 return posits for the low 16, 32 and 64 input bits respectively.
Cells 6-9 return binary16, binary32 and binary64 (low word first). Narrow results are zero-extended.
Non-E2 extensions retain their legacy conversions.

## Posit unary operations (2022 standard)

Fixed-size E0-E4 types and `Posit32` expose `Negate`, `Abs`, posit-valued `Sign`, `NearestInt`, `Ceiling`, `Floor`,
`Next` and `Prior`. `Negate` and the existing unary `-` operator use the same exact two's-complement primitive;
the existing `Abs` and unary-operator behavior is unchanged. `Sign` returns -1, 0 or 1 as a posit, unlike the
raw-polarity helper `IsPositive`. These six numerical operations preserve NaR.

`NearestInt` uses ties to the even **integer**, not the even encoding. `Ceiling`/`Floor` bound the input above/below,
including negative inputs; all three preserve already integral values even beyond machine-integer range.
They operate on the posit's exact fields without IEEE or integer conversion. For nonintegral inputs, both bounding
integers are exactly representable, so integer selection requires no subsequent posit rounding.
`Next`/`Prior` instead traverse raw representations modulo their width, including NaR:
`maxPos -> NaR -> -maxPos` and `-minPos -> zero -> minPos` are successor transitions.

Independent exact-dyadic tests exhaust every E2 8/16-bit input and cover 32-bit integer/regime boundaries and seeded
inputs, including `Posit32`. E0/E1/E3/E4 regression coverage remains enabled. This unary-operation claim does not
extend to the experimental configurable `Posit` type or certify the remaining arithmetic/transcendental operations.

## Posit addition and subtraction (2022 standard)

`Posit8E2`, `Posit16E2`, `Posit32E2` and `Posit32` implement `+` as Posit Standard (2022), sections 4.1 and 5.4
require: the exact signed sum is rounded once. Exact sums, including exact cancellation to zero, are returned
unchanged. Finite overflow clamps to signed maxPos. Otherwise the literal appended-one boundary decides, with ties
going to the even encoding. NaR in either operand returns NaR, checked before any zero shortcut. `a - b` is
`a + (-b)` with exact negation, so it also rounds once.

Every operator rounds at its source boundary: `(a + b) - c` rounds twice and is never reassociated or implicitly
fused. Use the explicit `FusedSum` when a single rounding is wanted. The `int` operand overloads convert the integer
first, then add once.

`Posit32` and `Posit32E2` now share one template-generated, fixed-width, Hastlayer-compatible addition kernel.
E2 8/16-bit results are unchanged. The former 32-bit results are intentionally corrected: they differed from each
other and from the standard by one or more ulps, chiefly near the extreme regimes and when operand scales differ
widely. Addition for the E0/E1/E3/E4 extension types and the experimental configurable `Posit` type keeps its legacy
behavior and is not certified.

## Posit multiplication (2022 standard)

`Posit8E2`, `Posit16E2`, `Posit32E2` and `Posit32` implement `*` as Posit Standard (2022), sections 4.1 and 5.4
require: the complete exact product is rounded once. NaR in either operand returns NaR, checked before any zero
shortcut, so `0 * NaR` is NaR; otherwise a zero operand returns zero. Exact products, including exact powers of two,
are returned unchanged. Finite overflow clamps to signed maxPos and nonzero underflow to signed minPos, so a finite
nonzero product never becomes NaR or zero. Otherwise the literal appended-one boundary decides, with ties going to the
even encoding.

Every operator rounds at its source boundary: `(a * b) * c` rounds twice and is never reassociated or implicitly
fused. See [quire products and explicit fusion](#quire-products-and-explicit-fusion-2022-standard) for exact
accumulation. The `int` operand overloads convert the integer first, then multiply once.

All four types multiply through one template-generated, fixed-width, Hastlayer-compatible algorithm (`Posit32`
delegates its existing `*` operator to it): a bounded `MultiplyBits` per width, built from the same operand decoding
and unbounded-encoding rounding emitters as division. The exact product of the decoded significands fits the word (32
bits for 8 and 16 bits, 64 for 32 bits). The rounding emitter then shifts it right by the result's regime length, which
is also lossless: the result regime is shorter than the two operand regimes together, each operand's regime and
fraction share its n - 1 bits, and an operand without fraction bits causes no significand carry. So the result regime
and the product's fraction bits need at most 2n - 6 of the 30 or 62 bits the word leaves beside the two exponent bits,
and every product bit reaches the single rounding without a separate sticky bit. E2 8/16-bit finite products are
unchanged; only NaR propagation, including `0 * NaR`, is corrected for them. The former 32-bit results are intentionally corrected:
NaR did not propagate, and finite products differed from each other and from the standard by one or more ulps. The
legacy `Posit32E2` product was wrong near the extreme regimes, the hand-written `Posit32` product at ordinary
magnitudes too, where it could also underflow to zero. Multiplication for the E0/E1/E3/E4 extension types and the
experimental configurable `Posit` type keeps its legacy behavior and is not certified.

## Fused three-factor multiplication (2022 standard)

`Posit8E2.FMM(a, b, c)` and the corresponding `Posit16E2`, `Posit32E2` and `Posit32` methods implement `fMM`
(sections 4.1-4.3 and 5.7). The three factors have the same precision. Any NaR returns NaR, even with zero;
otherwise a zero returns zero. The exact product rounds once, independently of argument order, with the same
signed saturation and tie rules as `*`. For example, `FMM(maxPos, maxPos, minPos)` returns maxPos, whereas
`(maxPos * maxPos) * minPos` returns 1. `FusedMultiplyMultiplySubtract(a, b, c, d)` is a different operation:
the difference of two products.

The shared generated kernel uses a signed scale and up to 12, 36 or 84 product bits respectively, not a quire:
minPos cubed is below the quire's least significant bit. For Hastlayer, `PositFmmCalculator` reads raw inputs
from 32-bit cells 0-2 and writes the raw result to cell 3. Narrow values occupy the low bits.

## Posit division (2022 standard)

`Posit8E2`, `Posit16E2`, `Posit32E2` and `Posit32` divide through one template-generated algorithm (`Posit32` delegates
its existing `/` operator to it). Following sections 4.1, 5.1 and 5.4, the exact quotient is rounded once: a NaR operand
or a zero divisor (including 0 / 0) gives NaR, 0 / x gives 0, and every other quotient keeps the sign of its operands,
clamping to signed maxPos/minPos instead of reaching NaR or 0. Ties use the appended-one boundary with an even encoding.

One integer division of the decoded significands yields every bit up to and including the rounding boundary bit; its
remainder lies below that bit, so it only decides whether a quotient on the boundary is exact. The division word is
twice the posit width (at least 32 bits) and loops are bounded by the posit width. This replaces the two divergent
former 32-bit algorithms. Formerly, 0 / NaR returned 0 on all four surfaces, `Posit32` also returned 0 for 0 / 0 and
ignored the division remainder, and the generated E2 types did not check for a NaR dividend. Non-E2 extension types
keep their former division. Independent exact-rational tests exhaust all posit8 pairs and cover 16/32-bit ties,
remainder-decided rounding, saturation and seeded pairs.

## Posit square root (2022 standard)

`Sqrt` on `Posit8E2`, `Posit16E2`, `Posit32E2` and `Posit32` returns NaR for negative inputs or NaR, preserves
zero, and rounds the nonnegative mathematical root once (sections 4.1, 5.1 and 5.5). The same template generates
all four implementations. This corrects divergent 32-bit results: for example, `Posit32E2` now maps maxPos to
`0x7FFF8000` and `Posit32` maps `0x49000001` to `0x44000001`. The exhaustive 8/16-bit results are unchanged.
E0/E1/E3/E4 retain their previous square roots and are not part of this certification.

For an n-bit positive input, the regime scan takes at most n - 1 shifts. Halve the scale rounding down, absorbing
its low bit into the significand to give a radicand in [1, 4). Read n - 3 pairs starting with the two integer bits.
Each step maintains `prefix = root * root + remainder` with `0 <= remainder < 2 * root + 1`: bringing down a pair
quadruples the old prefix and adds 0-3, so the new root is twice the old root or one more. The trial subtraction
decides which. The root needs at most n - 3 bits and even the pre-subtraction remainder fits n - 1 bits. The kernel
uses only fixed-width words (32 bits for posit8/16, 64 for posit32) and 5, 13 or 29 root steps, respectively.

These pairs consume every input bit (at most n - 5 fractional bits). The root includes the hidden bit, all possible
output fraction bits and the appended-one boundary bit. The shared E2 rounder uses the remaining root bits and
nonzero remainder as sticky information, so an exact boundary is distinguished from a root just above it.
Compound functions such as reciprocal square root and hypot must not use a rounded `Sqrt` result.

## Posit reciprocal square root (2022 standard)

`Posit8E2`, `Posit16E2`, `Posit32E2` and `Posit32` expose `RSqrt(x)` (section 5.5 `rSqrt`). NaR, negative inputs
and zero return NaR: zero has no finite reciprocal-root limit (section 5.1). Positive inputs return `1/sqrt(x)`
rounded once (section 4.2, footnote 4). For example, `RSqrt(0x40000001)` in posit32 gives `0x3FFFFFFF`, whereas
reciprocating the rounded square root gives `0x40000000`. The SDK's `PositRSqrtCalculator` reads the low n bits
of memory cell 0 and writes the raw result to cell 1.

`GenerateSqrtMember` uses the same digit-by-digit root and final rounding as `Sqrt`, but works directly on a
rational radicand. Write `x = D * 2^(e - (n - 2))` with `2^(n - 2) <= D < 2^(n - 1)`. Set `s = floor(-e/2)`
and `N = 2^(n - 2 + (e mod 2))`. If `N < D`, quadruple N and decrement s. Then `1/x = 2^(2s) * N/D` with
`1 <= N/D < 4`. No reciprocal bits are discarded.

After k steps (starting at 1), `N * 4^(k - 1) = D * root^2 + remainder`, with
`0 <= remainder < D * (2 * root + 1)`. Start with zero root and `N/4` (exact). Each step quadruples the
remainder and doubles both `root` and `scaledRoot = D * root`. Incrementing the doubled root costs exactly
`2 * scaledRoot + D`; subtract it if affordable. This keeps the invariant with only shifts, comparisons and
additions/subtractions. After n - 3 steps the root includes the section 4.1 boundary bit; the remainder is
nonzero precisely when the exact root exceeds that prefix. This resolves even the closest cases without retries.

Before a step the root is below `2^(n - 4)`, so even the quadrupled remainder is below `2^(2n - 2)` (the first
step uses `N <= 2^n`). The scaled root and trial fit the same bound. As for `Sqrt`, the regime scan takes at
most n - 1 shifts and the 5/13/29 steps use 32/32/64-bit words.

## Binary exponential (2022 standard)

`Exp2(x)` on `Posit8E2`, `Posit16E2`, `Posit32E2` and `Posit32` returns 2 raised to x, rounded once under
sections 4.1 and 5.5. NaR propagates and zero gives one. At or below -24, -56 or -120 respectively the result is
minPos; at or above the corresponding positive limit it is maxPos. Integral powers can tie at truncated exponents.

Software and Hastlayer use the same [certified byte table](.scratch/posit-2022-compliance/issues/17-certified-exp2-posit8.md#comments)
or, at 16 and 32 bits, a separate integral scale and at most 49 fixed-point root products. The
[wide-format certificate](.scratch/posit-2022-compliance/issues/18-certified-exp2-wide-formats.md#comments)
checks the rounding bits over the entire reduced domain.

Use `Exp2Minus1(x)` on the same four types for 2 raised to x **minus one**, rounded once. Unlike subtracting
one from `Exp2(x)`, it preserves tiny differences, including signed minPos. NaR propagates, zero gives zero,
and inputs at or below -5, -13 or -29 respectively round to -1. Software and Hastlayer share a scaled,
18-step series with a [separate rounding certificate](.scratch/posit-2022-compliance/issues/19-exp2-minus-one.md#comments).

## Natural exponential (2022 standard)

`Exp(x)` on `Posit8E2`, `Posit16E2`, `Posit32E2` and `Posit32` returns e raised to x, rounded once under
sections 4.1 and 5.5. NaR propagates, zero gives one, and finite results stay between minPos and maxPos.
Software and Hastlayer use a 95-bit fixed-point base conversion and at most 64 root products, not `Exp2`
of a rounded posit. The [certificate](.scratch/posit-2022-compliance/issues/20-exp.md#comments) includes
the conversion and product errors. `PositExpCalculator` reads the raw input in cell 0 and writes cell 1.

## Decimal exponential (2022 standard)

`Exp10(x)` on `Posit8E2`, `Posit16E2`, `Posit32E2` and `Posit32` returns 10 raised to x, rounded once under
sections 4.1 and 5.5. NaR propagates, zero gives one, and finite results outside the positive range clamp to
minPos or maxPos. For example, `Posit16E2.Exp10` at 4 rounds 10000 to the even encoding of 9984.

Software and Hastlayer use a fixed-point base change, not `Exp2` of a rounded posit product. The
[full-domain certificate](.scratch/posit-2022-compliance/issues/22-exp10.md#comments) covers the base-change
constant, up to 64 binary root products and two posit32 corrections checked independently with roots of 10.

## Binary logarithm (2022 standard)

`Log2(x)` on `Posit8E2`, `Posit16E2`, `Posit32E2` and `Posit32` returns NaR for NaR, zero or negative inputs.
For positive inputs it rounds the binary logarithm once (sections 4.1 and 5.5). One gives zero. Powers of two
give their exact exponent before rounding: in posit8, the exponents -18 and 18 tie and round to -16 and 16.

Software and Hastlayer extract 63 fraction bits by normalized integer squaring, keeping the exponent separate
until subtraction near one. The [rounding certificate](.scratch/posit-2022-compliance/issues/24-log2.md#comments)
covers every supported significand. The SDK's `PositLog2Calculator` reads raw bits from cell 0 and writes cell 1.

## Decimal input (2022 standard)

`Posit8E2`, `Posit16E2`, `Posit32E2` (instance `Parse` and `TryParse`) and `Posit32` (static methods) accept
at most 128 characters. Use the literal `NaR` or an ASCII decimal matching
`[+-]?([0-9]+(\.[0-9]*)?|\.[0-9]+)([eE][+-]?[0-9]+)?` in full. For example, `.125`, `125.e-3` and `+1.25E-1`
are equivalent. The limit includes signs and punctuation and easily fits section 6.3's 2/5/10 significant digits
in scientific notation. Signed zero becomes zero. Exponents can use the entire remaining capacity; finite overflow
and nonzero underflow give signed maxPos and minPos, not NaR or zero.

Unlike the old `double` adapters, both methods default to invariant syntax. Remove grouping and whitespace,
use `NaR` rather than IEEE tokens, and use the E2 `Parse(string, IFormatProvider)` overload for localized decimal
separators and signs (null provider selects the current culture). `Parse` throws `ArgumentNullException` for
null, `OverflowException` for overlength input and `FormatException` for malformed text. `TryParse` returns
false and zero for each of these. Non-E2 types retain their previous parsing behavior.

For hardware, each type exposes static `ParseDecimal(uint[] characters, int length, out int status)`. Supply
`PositDecimal.Capacity` (128) cells with one invariant ASCII code per cell; only the first `length` count.
Check `status`: `PositDecimal.Success` (0) includes NaR and zero; `Malformed` (1) includes empty input;
`CapacityExceeded` (2) means a negative length or one exceeding the buffer or 128. Errors return zero bits.
The SDK's `PositDecimalParsingCalculator` uses cell 0 for length, 1-128 for input, 129 for bits and 130 for status.

The shared `PositDecimal` kernel validates every character and converts the exact decimal directly. It halves
the magnitude in decimal until it is below one, then doubles the remainder to extract binary digits. It retains
32 significant bits with the remaining nonzero tail folded into the last bit. This exceeds the 29 bits needed
even for the posit32 appended-one boundary. `PositTemplate.tt` applies the common section 4.1 rounding once,
choosing an even encoding at a tie. No `double` intermediate can erase a digit that decides rounding.

## Decimal output (2022 standard)

`ToString()` on `Posit8E2`, `Posit16E2`, `Posit32E2` and `Posit32` now emits the exact invariant value, not
`double` display text. Expect `NaR` instead of `NaN`, `0`, or fixed-point ASCII such as `-0.125` or `200000`.
There is no exponent, plus sign, redundant leading integer zero or trailing fractional zero. Use `Parse` to
recover the original bits. Section 6.3/Table 2 gives minimum significant-digit budgets of 2/5/10, not length
limits. Keeping the complete terminating decimal avoids rounding altogether; it need not be the shortest text.

Null or empty format, `G`/`g` and `R`/`r` use the same digits. An explicit provider localizes the negative sign
and decimal separator (null provider uses current culture). Other .NET display formats such as `F2` and
`0.###` may lose precision and are not interchange formats. For compatibility only, the host applies them
after reading the kernel's exact text into `double`, which can represent all finite standard values exactly.
`NaR` stays literal. Non-E2 formatting is unchanged.

For hardware, call `value.FormatDecimal(uint[] characters, int capacity, out int length)` with a 128-cell
buffer and the permitted output count. The return status is `PositDecimal.Success` (0) for `length` ASCII
codes without a terminator or `CapacityExceeded` (2) for insufficient space, a count outside 0-128 or one
larger than the buffer. Failure writes nothing and sets length to zero. The SDK's `PositDecimalFormattingCalculator`
reads bits and capacity from cells 0 and 1, writes status and length to 2 and 3, and characters starting at 4.

The shared kernel doubles and adds significand bits in decimal, then halves exactly for each remaining
negative power of two. The largest magnitude is 2^120 (37 integer digits); at or above one at most 27
fractional places are needed. Below one, every value is a multiple of 2^-120, so even `-0.` and 120
fractional places fit in 123 cells. Thus all canonical outputs fit the input buffer.

## Contributing and support

Bug reports, feature requests, comments, questions, code contributions, and love letters are warmly welcome, please do so via GitHub issues and pull requests. Please adhere to our [open-source guidelines](https://lombiq.com/open-source-guidelines) while doing so.

This project is developed by [Lombiq Technologies](https://lombiq.com/). Commercial-grade support is available through Lombiq.
