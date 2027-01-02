# ADR-0019: Experimental Visual Progress Commit

**ID:** ADR-0019
**Date:** 2027-01-01
**Status:** Accepted — experimental only
**Supersedes:** None
**Superseded by:** None
**Complements:** [ADR-0009](ADR-0009-atomic-progress-reward-commits.md), [ADR-0016](ADR-0016-progress-commit-transition-identity.md)
**Scope:** E5, S29
**Decision approval:** Agent decision under standing Automated delegation; ID reserved by coordinator.

## Context and Constraints

S29 must atomically connect qualified progress to visual training, but the existing progress commit stores `ModelExperience` while the visual learner accepts `VisualExperienceV1` only under `DisabledZero`. The producer, evidence attribution and actual transitions are not qualified. The existing public observation records and session IDs are not admission authority.

## Invariants and Seed Facts

- Production progress and termination remain disabled; no unqualified observation creates a production reward or a visual learner input.
- The ledger transition and complete visual experience must share one atomic Redis mutation, and the exact retry must not pay twice even after later transitions.
- The same evidence identity cannot create both a legacy and visual commit. Existing ledger and replay data must remain readable and unchanged.
- Only frames and own-action history enter the actor. Existing `DisabledZero` replay and training admission remain unchanged.

## Decision

Prepare an internal, unregistered candidate visual commit path using the existing ledger and single-`HSET` transaction machinery. Store visual commit records under a distinct versioned field prefix in the same playthrough ledger; reject a matching identity in the other commit namespace before any mutation. Preserve expected and next ledger snapshots and the full versioned visual payload for exact-byte retry reconciliation. Reuse the existing ledger/observation checks and separately validate visual shape without relaxing the production replay policy.

The candidate requires an internal admission token with no production issuer. It is not registered, sampled by the learner, or reachable from the agent; synthetic tests may construct the token only inside the isolated test process. No GUID, public DTO or synthetic token establishes runtime authority. A later independently reviewed decision must supply an actually attested producer-bound issuer, visual sampling/budget policy and safe training admission before enabling the path.

## Alternatives

- Write a visual payload to the legacy `commit:` record: rejected because the legacy sampler decodes those records as `ModelExperience`.
- Store ledger and visual stream through multiple Redis writes: rejected because Redis scripts do not roll back earlier writes on a later failure.
- Enable `QualifiedProgressV1` in the current visual replay: rejected until producer, action, lifecycle and transition admission are qualified.

## Consequences and Verification

The candidate record is versioned and separate from legacy replay; shared ledger versioning and cross-namespace identity checks prevent duplicate claims across formats. The proposed candidate does not provide production sampling, priority/budget management, checkpoint migration, or reward enablement. Test exact and conflicting retries, changed ledger or visual payload, cross-format identity conflicts, malformed visual inputs and unchanged `DisabledZero` admission against isolated Redis. Reconcile uncertain responses through the existing deterministic record comparison; unavailable Redis remains an explicit failure. Actual producer and live transition gates remain open.
