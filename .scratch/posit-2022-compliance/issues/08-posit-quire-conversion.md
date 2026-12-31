# 08: Certify matching posit/quire conversion

**What to build:** Exact pToQ and correctly rounded qToP under sections 3.4, 5.11, and 6.2.

**Blocked by:** 03: Correct rounding and standard precision conversions.

**Status:** done

- [x] Pair E2 8/16/32 with standard 128/256/512-bit quires, including Posit32. Preserve width, minPos-squared scale, zero, and the quire NaR pattern.
- [x] Make corrected 32-bit posit/quire conversion algorithms authoritative for both Posit32 and Posit32E2; keep any existing constructor/operator differences as explicit delegating adapters.
- [x] Convert all finite posit inputs exactly and all valid quire values using section 4.1; distinguish quire zero from its least nonzero bit.
- [x] Reject mismatched precision/width explicitly. Conversions must not mutate caller-owned quire storage.
- [x] Use independent integer-scaled quire expectations; exhaust posit8/16 round trips and test wide cancellation residuals, signs, ties, NaR, and extremes.
- [x] Provide bounded hardware conversion entry points, independent CPU checks and approved VHDL. Synthesis and hardware numerical checks are deferred below.
- [x] Update public contracts, parameterized generation, storage documentation, coverage matrix, and existing quire regressions.

## Comments

- **Pre-implementation contract:** Original Posit Standard (2022) PDF, sections 2-3 (pp. 5-7), 4 (p. 8),
  5.1 (p. 9), 5.11 (p. 11) and 6.2 (p. 12). For E2 n = 8/16/32 (including Posit32), pToQ is exact:
  encode the value times `2^(8n-16)` as a signed 16n-bit integer. qToP reads that integer without modifying
  storage and rounds once per 4.1. Both directions map MSB-only NaR to NaR and zero to zero. All other quire
  patterns are finite; clamp nonzero underflow to signed minPos and overflow to signed maxPos. Between neighbors
  use the lower encoding extended with a one, with ties to even, not an arithmetic midpoint. Reject wrong widths.
- Independently scale the section 3 decoder with BigInteger and use the section 4.1 oracle for raw quire inputs.
  Check every posit8/16 encoding, seeded and boundary posit32 cases, both signs of one-unit cancellation residuals,
  extended ties and neighbors, distant sticky bits, extremes, NaR, width and input preservation, including kernels.
- `PositTemplate.tt` emits both directions for all four surfaces. The section 3 significand is placed exactly in
  at most two limbs. In reverse the leading limb, its predecessor and the OR below them suffice: normalization
  shifts at most 63 times and section 4.1 needs at most 28 fraction/guard bits. The shared rounding emitter gets
  sticky from the normalized low half, the rest of the predecessor and all lower limbs. Magnitude rounding
  commutes with negation: two's complement reverses the neighbors, maps their odd U1 encoding to the opposite
  odd boundary, and preserves parity. No caller-owned limb is written.
- `Quire(ulong[])` infers all supplied bits when the optional size is zero, including for legacy shift and sum
  results. The standard constructor checks **both** declared width and physical length. Raw data is untagged;
  the caller supplies the E2 interpretation. Quire arithmetic, products and fusion remain tickets 09-10.
- Hardware uses one precision per transformation, 2/4/8 fixed 64-bit limbs. The SDK keeps `throw new` inside
  the throw rather than hoisting an unsupported exception object. Width guards fold away in the dedicated kernels.
  In the existing fused sample the backend omits the throw; all three quire construction paths have fixed width
  512. The changed Catapult and two Xilinx fused approvals replace both conversion paths and remove obsolete
  helper machines; the only remaining left shift is the NaR mask (511), equality uses eight limbs and addition
  still uses `8 << 6` bits. Inlining removes the Posit32 adapter's `ToQuire` call when enabled. Of the 11 common
  non-conversion posit and sample processes per snapshot, five are identical and six differ only by bijective
  local-ID substitutions.
- With tickets 31, 15, 14 and 18 integrated, two forced generation passes produced identical hashes for all 34
  outputs. SDK 10.0.405: main Debug analyzer rebuild and NuGet Release build each had zero warnings and errors.
  Passed: Arithmetics 449/449, transformer 5/5, full VHDL suite 90/90 and NuGet Debug 1/1. The only approval
  differences from the integrated base are the three new conversion samples and the three fused samples above.
- [ ] Ticket 56: vendor synthesis and resource costs, simulation against independent vectors, device execution
  and hardware-dependent `Hast.DynamicTests` remain deferred. CPU kernel tests and VHDL generation are not
  numerical hardware evidence.
