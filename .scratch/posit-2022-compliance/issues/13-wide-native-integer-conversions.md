# 13: Complete 128-bit and native integer conversions

**What to build:** Section 6.4 conversions for Int128/UInt128 and native-sized signed/unsigned integers.

**Blocked by:** 12: Complete 8-64-bit integer conversions.

**Status:** done

- [x] Cover E2 8/16/32 and Posit32 in both directions, reusing the established integer rounding/sentinel contract.
- [x] Use the same authoritative 32-bit Posit32/Posit32E2 conversion kernels as ticket 12, with explicit adapters where the existing public signatures differ.
- [x] Preserve all 128-bit source information; implement hardware transport with explicit words when host wide types are not directly transformable.
- [x] Define native-sized conversion width explicitly for each supported host/hardware profile, without assuming all native integers are 64 bits.
- [x] Independently check MSB-only sentinels, signed/unsigned boundaries, wide sticky-bit rounding, and range checking after rounding.
- [ ] Synthesize all wide/native conversion realizations and compare hardware outputs with independent raw-word expectations (deferred to ticket 56).
- [x] Update public adapters, generation, platform documentation, and coverage matrix; retain smaller-width regression coverage.

## Comments

- **Pre-implementation contract:** Read the original [Posit Standard (2022)](https://posithub.org/docs/posit_standard-2.pdf),
  definitions (p. 5), 3.1-3.3 (pp. 6-7), 4 (p. 8), 5.1-5.2 (p. 9) and 6.4 (p. 12), checking the rendered
  encoding and rounding formulas. For E2 8/16/32 and Posit32, reserve the original MSB alone (even unsigned)
  for NaR at 128 bits or the host's actual 32/64-bit native width. Preserve zero and exact values; round all
  other integers once per 4.1, retaining all bits needed to distinguish either side of the appended-one
  boundary, choosing even encodings at equality and clamping finite overflow to signed maxPos.
- Retain ticket 12's interpretation of "after rounding": 5.2 `nearestInt` (even integer on ties), then range
  check. NaR and out-of-range results yield the destination MSB alone. By 3.2 all finite magnitudes fit signed
  128 bits (at most 2^120); negative results other than rounded zero are outside unsigned range. Check public
  and raw-memory results against independent exact rational rounding and dyadic quotient/remainder, including
  sentinel neighbors, limb carries, ties +/- one, native limits and exhaustive posit8/16 encodings.
- **Implementation:** `GenerateIntegerMembers` specializes `AppendIntegerKernels` at generation time. Both
  32-bit surfaces share the same source; the one-limb kernels retain their bodies and incur no two-limb
  hardware cost. `FromInt128Bits` takes the magnitude modulo 2^128 (the high limb borrows iff low is nonzero).
  Start at the top nonzero limb and shift both together at most 63 times. At scales below 120 the packer
  drops at most 32 bits (one plus at most 31 regime bits); U1 is at bit 32 or above in the packed word.
  The remaining tail and low 32 significand bits are strictly below U1; OR them into sticky. For instance
  2^118 ties down at `0x7FFFFFFE`, while a single low bit more rounds to maxPos. Reflect the rounded magnitude
  as in ticket 12. `ToInt128Bits` decodes in at most n-1 regime shifts and uses ticket 12's rounding below
  scale 64. Scales 64-120 are integral (at most 27 fraction bits), so split the top-aligned significand
  exactly with right shift 127-scale and left shift scale-63. Both shifts are in 1-63.
- **Hardware profile:** Hastlayer's `TypeConverter` maps integer primitives through 64 bits, not `Int128`,
  `UInt128`, `IntPtr` or `UIntPtr`. On every target, select the existing signed/unsigned 32-bit lanes for
  a 32-bit process or 64-bit lanes for a 64-bit process. The 11-cell wide sample transports four 32-bit
  words per integer, low first. Its dynamic signed flag drives both directions; inlining is disabled.
  `PositIntegerReference` checks both samples on CPU as well as the typed adapters. The new Catapult
  approval contains all four pairs of wide kernels; both posit32 pairs match under type and bijective
  local renaming. No prior approvals changed.
- **Deferred to ticket 56:** vendor synthesis and resource costs, HDL simulation and device execution
  against independent raw-word vectors for all native and wide paths. CPU and VHDL generation are not
  numerical hardware evidence.
- **Verification:** SDK 10.0.405, 34/34 outputs identical across two forced T4 passes. Arithmetics x64
  449/449, integer conversion tests on x86 .NET 10.0.16 4/4, full VHDL 91/91, NuGet Debug 1/1. SDK Debug
  rebuild and NuGet Release build passed with analyzers enabled and zero warnings.
- **After integrating ticket 11:** Both forced passes again matched all 34 outputs. All four one-limb
  kernel pairs matched the pre-ticket sources. Only the wide integer approval was added relative to ticket 11;
  the FMM approval was unchanged. Arithmetics 456/456, x86 conversions 4/4, VHDL 95/95, NuGet Debug 1/1;
  both analyzer builds passed with zero warnings.
