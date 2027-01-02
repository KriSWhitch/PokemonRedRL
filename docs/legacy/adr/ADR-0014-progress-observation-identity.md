# ADR-0014: Progress Observation Identity

**ID:** ADR-0014
**Date:** 2026-12-29
**Status:** Accepted
**Supersedes:** None
**Superseded by:** None
**Complements:** [ADR-0009](ADR-0009-atomic-progress-reward-commits.md), [ADR-0016](ADR-0016-progress-commit-transition-identity.md)
**Scope:** E5, S29
**Decision approval:** Agent decision under standing Automated delegation

## Context and Constraints

The accumulated ledger union cannot establish which achievements were present in its last observation. A synthetic regression shows that a changed observation can therefore be accepted as a duplicate. Binding only the achievement union would still omit other raw evidence fields.

## Invariants and Seed Facts

- An identical evidence identity with different raw evidence or different qualified observation must be refused.
- Existing ledger JSON and commit records are not rewritten or deleted. Existing replay remains readable.
- A persisted observation cannot attest its own producer, action continuity or lifecycle.
- Production progress and termination remain disabled until all S29 gates are independently met.

## Decision

For new evaluator snapshots, persist the complete qualified observation, including the complete decoded evidence sample, a nonempty host evidence-session identifier and continuity classification, alongside the accumulated achievement union. The evidence identity and sample ROM/read-map must agree with the observation; a stored observation must also agree with its enclosing ledger. Its achievement set must equal the candidate achievement mapping of the decoded facts. For a new-format commit, the next ledger claims must equal the prior union plus the observed candidates, and a paid commit requires a stored prior observation and a continuous current observation in the same session. Compare all scalar and sample fields and the achievement set for duplicate identity. Copy and canonically sort the achievement set before persisting.

Optional observation and session fields are omitted for older ledger snapshots, preserving their previous serialized bytes and allowing existing atomic commit retries to reconcile unchanged. A ledger missing the last observation or its session lacks proof of continuity: reject a duplicate and require an unpaid discontinuous observation before accepting a subsequent continuous one. A changed session also requires an unpaid discontinuous observation. The new snapshot and its evidence participate in the existing exact ledger-transition comparison. Raw evidence here means all fields in the decoded sample, not the original transport bytes.

An observation-free or session-free request is accepted only as an exact retry of an already stored matching commit: even an unpaid new write could falsely consume a future achievement. A paid request also requires a stored prior session-bound observation, except for an exact retry of an already stored matching commit. The Redis script checks the existing commit atomically before refusing any new unproven mutation, preserving established retry identity without permitting a fresh write. Legacy records without transition identity still fail closed as specified by ADR-0016. New-format observations and claims are canonically sorted and validated on ledger load as well as commit. The mapping is a candidate interpretation, not proof of game semantics. The session identifier is currently caller-supplied; its connection epoch and binding to OS/process and action evidence remain unverified. Continuity and producer authorization remain independent open gates, not consequences of this change.

The managed runtime attestor binds its lifetime to the initial `TcpClient` and socket objects as well as the existing OS owner and process identity checks. Reconnection, including to the same process, permanently refuses that attestor session; a new attestor and independent requalification are required. This fail-closed boundary does not by itself connect the attestor session to a reward observation or establish emulator lifecycle coverage.

## Alternatives Considered

- Compare against accumulated achievements: rejected by the reproduced conflicting duplicate.
- Store only the last achievement set: rejected because unrelated decoded evidence fields could still change under the same identity.
- Rewrite historical ledgers or infer their last sample: rejected because the original sample is unavailable and user data must be preserved.

## Consequences, Risks, and Migration

New ledgers are larger. Tests must cover exact repeats, changed sample and achievements, malformed bindings, old ledger serialization and fail-closed unpaid migration, as well as atomic commit compatibility. The decoded sample is not a trusted attestation by itself. Independent action/lifecycle proof and real transition witnesses remain necessary.
