# 09: Complete quire unary and additive arithmetic

**What to build:** qNegate, qAbs, qAddP, qSubP, qAddQ, and qSubQ with exact standard quire semantics under section 5.11.

**Blocked by:** 08: Certify matching posit/quire conversion.

**Status:** done

- [x] Cover matching E2 8/16/32 quires and Posit32 adapters; preserve width/scale and exact finite results.
- [x] Detect signed carry-range overflow and reserved NaR results; return sticky NaR instead of wrapping. Validate matching widths explicitly.
- [x] Define intentional accumulator mutation clearly; ordinary unary/additive operations must not unexpectedly modify operands.
- [x] Check independent scaled-integer results at limb carry/borrow boundaries, cancellation, extrema, NaR interactions, and capacity limits.
- [x] Transform all six operations at each precision, check CPU entry points and approve VHDL. FPGA evidence deferred below.
- [x] Update quire contracts, generation where applicable, behavior notes, and software/hardware coverage mapping.

## Comments

- **Pre-implementation contract:** Original Posit Standard (2022), sections 2-3 (pp. 5-7), 4 (p. 8),
  5.1 (p. 9), 5.11 (p. 11) and 6.2 (p. 12). For E2 n = 8/16/32 (including Posit32), negate,
  absolute value, addition and subtraction act on signed 16n-bit integers in units of `2^(16-8n)`.
  Convert a matching posit exactly first. No rounding or operand mutation; reject mismatched storage.
  Any NaR input or result of magnitude at least `2^(16n-1)` yields MSB-only NaR, including equality
  on the negative side. Zero and both finite extrema are closed under negation.
- Compare raw limbs with independent BigInteger operations and the section 3 decoder, including zero/NaR,
  cancellation to zero and one unit, limb carry/borrow chains, signed extrema, seeded inputs and capacity.
  Section 2 defines the table 1 sum limit as the first count that **can** overflow: maxPos is `2^(12n-24)`
  units, so `2^(4n+23)` same-sign maxPos terms reach the excluded magnitude exactly. Test both sides of
  that boundary by construction rather than iteration.
- `Quire.AddOrSubtract` checks equal nonempty whole-limb storage. It adds low to high with both unsigned
  carry tests, complementing the right operand and starting with carry one for subtraction. Unlike unsigned
  carry, a sign change when adding like signs or subtracting unlike signs signals signed overflow. OR of
  the lower limbs distinguishes each NaR input from a finite negative value. The reserved result already
  encodes NaR. The carry loop visits n/4 limbs; canonicalizing NaR takes at most n/4 more writes.
- `-q` and `Quire.Abs(q)` use zero as the left operand; `PositTemplate.tt` emits `q +/- p` via exact pToQ
  on all four surfaces. No in-place accumulation: even `~q` now leaves its input alone. Raw storage does
  not tag non-E2 scales. Products and the fused helper contracts remain ticket 10.
- Both `PositQuireArithmeticTests` suites use `PositQuireReference` for all six results, including every
  posit8/16 encoding and seeded wider patterns. The three Catapult designs each fix the width, route all
  operations to one adder and expose NaR in-band; runtime widths are not supplied via memory. Inspected
  the width, carry, mode, sign, NaR and output-address paths. In each Posit32Fused snapshot, without
  inlining, addition calls the new kernel and the array constructor proxy changes caller only; all 18
  other processes are identical. With inlining the kernel is inside addition; of 14 other processes,
  10 are identical and four differ only by bijective local renames.
- SDK 10.0.405: two forced generations matched for all 34 outputs. Main Debug analyzer rebuild and
  NuGet Release build: zero warnings/errors. Arithmetics 454/454, full VHDL 96/96, NuGet Debug 1/1.
- **After integrating tickets 11 and 13:** Both forced passes again matched all 34 outputs. Arithmetics
  461/461, full VHDL 101/101, NuGet Debug 1/1; both analyzer builds passed with zero warnings. The three
  quire arithmetic and three fused approvals are byte-identical to SDK `9d644cc9`. No other approvals
  changed relative to SDK `c239a288`.
- [ ] Ticket 56: synthesize all six operations, measure resources, simulate and compare generated hardware
  with independent expectations, and run device checks. CPU and VHDL approvals are not numerical FPGA evidence.
