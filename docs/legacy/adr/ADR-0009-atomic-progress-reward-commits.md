# ADR-0009: Atomic Progress Reward Commits

**ID:** ADR-0009
**Date:** 2026-12-28
**Status:** Accepted
**Supersedes:** None
**Superseded by:** None
**Complements:** [ADR-0005](ADR-0005-visual-policy-ram-progress-boundary.md), [ADR-0006](ADR-0006-bounded-emulator-evidence-protocol.md)
**Scope:** E2, S22; ledger metadata is carried forward by S13
**Decision approval:** Accepted 2026-12-28 (decision delegated after explicit architecture approval)

## Context and Constraints

S22 needs a versioned environment-side reward contract, one-time achievement accounting, unpaid initial progress, and crash-safe persistence of both the reward and the training experience. S10 closed only reduced transport/schema and refusal contracts. Runtime/lifecycle eligibility and actual badge, starter, and completion transitions remain unqualified; `Available` and candidate fields are not award authority.

The legacy `RewardCalculatorService` calculates reward from `GameState` and location changes. `ModelExperience` persists a scalar reward without a reward-contract version, and both initial and periodic learner batches sample the shared Redis replay store. Consequently, disabling future legacy calculations alone would not prevent old, unversioned rewards from reaching training.

Redis Lua scripts prevent interleaving but do not roll back commands already executed if a later script command fails. The commit design must not infer rollback from script atomicity, or depend on multiple writes succeeding together.

## Invariants and Seed Facts

- Only an independently qualified source may create an awardable progress transition. S10 transport/schema success, current candidate samples, and synthetic fixtures do not qualify a source.
- RAM-derived facts and reward-ledger state remain outside policy observations and actor inputs.
- Legacy location, badge, money, party-level, and battle fields produce no progress reward while no qualified source exists. No unqualified field may signal completion.
- Replay entries with missing or unsupported reward provenance cannot reach the trainer. Existing Redis data is retained without manual inspection, rewrite, deletion, or migration; ordinary repository reads decode the version and filter unknown entries before training.
- Achievement identity is scoped to an explicit, stable logical `PlaythroughId`; runtime session/source IDs and decreasing counters do not define a new playthrough.
- The initial qualified observation is an unpaid baseline. An achievement can be awarded at most once per playthrough.

## Decision

This proposal preserves S10 as a candidate-only producer and introduces a separate qualified-evidence/reward boundary. Production must not register an award-capable source or use progress-based termination until the deferred S10 runtime/lifecycle and actual-transition gates pass. Synthetic sources are test fixtures only.

`ModelExperience` gains a `RewardContractVersion` at a new MessagePack key. `Unknown = 0` is the default, so records serialized before the field existed remain unqualified when read. Explicit disabled-zero records are admissible only with `Reward = 0` and `Done = false`; qualified catalog records require the independently qualified reward path. Unknown or unsupported versions are filtered before both initial and periodic trainer calls. The legacy reward calculator is disabled while no qualified source is registered.

The durable progress ledger is stored in one Redis hash per explicit `PlaythroughId`. Its metadata pins the playthrough ID, ROM identity, read-map identity, and reward-catalog version. The ledger snapshot and each deterministic progress-commit field contain the claimed achievement state and the full versioned `ModelExperience` payload, respectively. Progress experiences are sampled from those commit records; the commit does not require a second stream or priority-index write.

Before committing, the implementation validates input shape and bounds, Redis key type, ledger metadata/version, achievement state, reward version, and deterministic commit ID. A concurrent ledger-version change returns a conflict so the caller can reread and recompute; it must not reuse a stale proposed reward. The script's sole mutation is one multi-field `HSET` on the ledger key, writing the next ledger snapshot and the complete experience commit together. No mutating command follows it. This design relies on one Redis command updating the fields, not on Lua rollback.

The commit ID is deterministic from the explicit playthrough ID and the qualified evidence source, generation, and sequence. If the response is uncertain, the caller reads that exact commit field: a matching stored record is authoritative and already committed; an absent commit with unchanged ledger state may be retried with the same ID. A Redis error after the `HSET` may mean the write committed. If the ledger and commit record disagree, metadata conflicts, or the outcome cannot be reconciled, the system fails closed and pauses reward commits for that playthrough; it does not retry under a new ID or attempt automatic repair.

The first qualified observation establishes the unpaid baseline. Later validated transitions may claim catalog achievements once. The separately selected completion predicate may set `Done` only after qualification; no badge count alone means completion. A missing playthrough ID, incompatible ledger metadata, or unqualified evidence yields no progress reward or completion.

The host supplies a stable explicit playthrough ID for each logical save trajectory; it is not generated anew at process start. S13 must preserve the same ID and reward-catalog version in compatible checkpoint metadata. S22 does not implement S13.

## Alternatives Considered

- **At-most-once ledger followed by ordinary experience insertion:** rejected because a process failure between the two writes can permanently lose a committed training reward.
- **Multiple Redis Lua writes to ledger, stream, and priority index:** rejected because script execution is not rollback-capable; a later error can leave earlier writes applied.
- **Infer playthrough identity from runtime/session IDs or progress counters:** rejected because those identities can change on restart and progress can decrease on state load.
- **Use `ProgressEvidenceResult.Available` or candidate facts directly:** rejected because S10 has not established runtime/lifecycle eligibility or real transitions.
- **Delete or migrate existing unversioned replay:** rejected; unknown-provenance data is excluded from training and retained unchanged.

## Consequences, Risks, and Migration

- The reward-bearing experience and ledger claim share one canonical Redis hash key and one `HSET`. An uncertain reply is resolved by the deterministic commit field; disagreement is an explicit failure, not a rollback assumption.
- The reward-bearing replay sampler must enumerate the bounded progress-commit records and merge them with ordinary replay. Cost grows with the number of retained playthroughs and must be measured before broad workload claims.
- Ordinary sampling decodes legacy replay entries to read the version field; unknown entries are discarded before training. Their bytes and keys are not rewritten or removed.
- An explicit playthrough ID is required for persistence/recovery. Missing, reused, or incompatible IDs fail closed; the operator must deliberately choose a new ID for a genuinely new playthrough.
- Redis commit behavior must be tested only against an isolated test instance or isolated test keyspace, never a shared/user training database. Tests verify precondition refusal, duplicate and concurrent claims, response-loss retry, replay inclusion of committed experiences, and inconsistent-state refusal.
- No production reward or completion behavior is enabled by this decision alone. S10 qualification remains a separate, unsatisfied gate.
