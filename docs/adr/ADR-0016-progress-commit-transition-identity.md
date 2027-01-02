# ADR-0016: Progress Commit Transition Identity

**ID:** ADR-0016
**Date:** 2026-12-29
**Status:** Accepted
**Supersedes:** None
**Superseded by:** None
**Complements:** [ADR-0009](ADR-0009-atomic-progress-reward-commits.md)
**Scope:** E5, S29
**Decision approval:** Agent decision under standing Automated delegation

## Context and Constraints

An isolated Redis regression demonstrated that two requests with the same evidence identity and experience, but different proposed ledger snapshots, were treated as the same committed transition. The existing commit record does not contain either ledger snapshot. A matching experience alone is therefore insufficient to reconcile a retry.

The existing Redis hash and commit records must be preserved. The atomic one-command ledger and experience update, fail-closed reconciliation, and disabled production reward boundary in ADR-0009 remain mandatory.

## Invariants and Seed Facts

- One evidence identity cannot confirm two different ledger transitions.
- An exact retry is idempotent, including after a lost response or later ledger advances.
- A prior record without transition identity cannot prove an exact retry; it must not be silently upgraded or rewritten.
- Existing committed experience remains readable. No existing ledger, replay record, save or checkpoint is deleted.
- Synthetic evidence and this change do not qualify production rewards or termination.

## Decision

Append the exact serialized expected and next ledger snapshots to new MessagePack commit records. The absent expected ledger is represented explicitly. The existing commit payload byte comparison then binds the full ledger transition as well as the experience, both during Redis-script retry and uncertain-response reconciliation. The script retains its single multi-field `HSET`; commit IDs, ledger JSON and the wire protocol do not change.

Legacy commit records lack the appended fields. They remain readable by the replay sampler but cannot match a new-format retry, which fails closed rather than asserting an unprovable identical transition. Recovery of such a retry requires explicit reconciliation outside this decision; it must not rewrite old records automatically.

## Alternatives Considered

- Compare only current ledger state: rejected because a legitimate retry can arrive after later ledger advances.
- Treat a matching experience as sufficient: rejected by the reproduced conflicting-ledger case.
- Rewrite all legacy records: rejected because their original expected and next snapshots are not reliably recoverable and user data must be preserved.

## Consequences, Risks, and Migration

New commit records are larger and existing records are not modified. The new reader must continue to deserialize legacy records for replay. Tests must cover changed expected and next snapshots, exact retry, lost response, later ledger advances, and legacy replay plus failed-closed legacy retry against isolated Redis. A changed or unknown payload is never reported as already committed. Runtime identity, lifecycle, complete duplicate-observation identity, and actual-transition qualification remain separate open gates.
