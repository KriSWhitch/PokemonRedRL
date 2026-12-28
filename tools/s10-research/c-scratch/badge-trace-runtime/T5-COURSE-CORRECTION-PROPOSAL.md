# Candidate T5 course correction — review required

**Status:** proposal only; the approved T5 oracle remains unchanged. This does not authorize acceptance, complete T5, or claim that eight Badge transitions were observed.

## Current requirement

Capture independently attributable, real before/after memory transitions for all eight Badge awards. Preserve this criterion as the baseline until the owner approves a revision and the required review accepts it.

## Candidate replacement criterion

Replace the empirical requirement for eight separate live awards with a two-part evidence package:

1. Capture at least one actual, independently attributable Brock/Boulder Badge award in an isolated, verified runtime. Record the same-session pre/post raw values for `D356`, `D72A`, and `D755.7`, visible scene descriptions, emulator/build/script identities, hashes, sample frames/timestamps, and process/listener ownership. The read-only sampler in this folder is designed for this single transition.
2. For all eight Badge bits, provide an exhaustive source-derived mapping from the game's Badge representation to the normalized application state, plus focused tests covering each bit, all-badges value, zero, and invalid/out-of-range inputs. Tie this static proof to the production decoder/producer code and the independently verified endpoint/build evidence. Retain native lifecycle gating: a raw diagnostic capture is not eligible evidence while the production lifecycle still reports `unsupported`/`lifecycle_unverified`.

This trades repeated live producer sampling for exhaustive representation and decoder proof. It is only a candidate threshold; T4 must confirm the exact implementation/build and endpoint artifacts it can supply, and the project owner/reviewer must explicitly approve the scope change.

The source audit should explicitly resolve the representation contract before accepting those tests: the Lua producer labels `D356` a bitmask and forwards the raw byte, while the current state preprocessor divides `Badges` by 8 and the reward calculator subtracts the raw integers. If `Badges` is indeed a bitmask, the alternative must test the intended bit-count/normalization semantics (including combined masks), not merely mirror the present arithmetic.

## Rationale

- The eight live transitions require substantial isolated gameplay and may be impractical to gather in this verification window.
- One genuine transition proves that at least one game-side award event can be correlated with an application-visible Badge change under a recorded runtime.
- Exhaustive bitwise mapping/tests can verify all eight encodings and application normalization without claiming that each individual in-game award producer path was observed.
- Existing endpoint snapshots and smoke results can corroborate the integration surface, but cannot substitute for the real before/after sample or lifecycle/build identity.

## Residual risk

- The seven unobserved award paths might set different flags, timing, or ancillary memory.
- Static decoder tests prove representation handling, not in-game award production or lifecycle attribution for each award.
- A single Brock sample cannot establish behavior across every runtime build, post-load path, reset/session lifecycle, or other Badge.
- The current raw-byte-to-application-state semantics may be inconsistent if the value is a bitmask; this must be resolved and tested rather than treated as already proven.
- If native lifecycle eligibility remains unsupported, the evidence package remains diagnostic and T5 stays blocked regardless of the raw trace.
- The original eight-transition criterion remains unmet and must be reported as superseded only after explicit approval; do not represent the alternative as satisfying the original oracle.

## Approval gate

The project owner must approve the specific revised criterion, and the required BMAD review must reassess the residual risks. Until then, retain the original eight-transition requirement and report any one-transition trace as partial evidence only.
