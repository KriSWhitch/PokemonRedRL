# ADR-0010: Visual Temporal DQN and Bounded Replay

**ID:** ADR-0010
**Date:** 2026-12-28
**Status:** Accepted
**Supersedes:** None
**Superseded by:** None
**Complements:** [ADR-0002](ADR-0002-rl-algorithm-review.md), [ADR-0003](ADR-0003-vision-frame-pipeline.md), [ADR-0005](ADR-0005-visual-policy-ram-progress-boundary.md), [ADR-0009](ADR-0009-atomic-progress-reward-commits.md)
**Scope:** E2, S11; S13 consumes the observation/action compatibility contract
**Decision approval:** Accepted 2026-12-28 (user approved D1–D5 architecture proposal)

## Context and Constraints

S11 replaces the legacy RAM-derived actor with a visual policy and online trainer. S9 supplies a host-local diagnostic frame pipeline and a two-frame stack, but not long-term temporal state. The selected learner is Double DQN with Dueling Heads and Noisy Nets (ADR-0002); S11 must define bounded sequence/reset behavior, replay compatibility, resource ownership, evaluation, and finite shared storage.

The actor may receive pixels and its own permitted action history only (ADR-0005). Capture failure cannot switch it to the historical RAM learner. S22's production progress reward and termination remain disabled because S10 runtime/lifecycle eligibility and actual transitions are unqualified. Existing replay/model records have incompatible semantics and must not be migrated or sampled by the visual learner.

The repository's `MaxStreamLength` is a record count, not a byte budget, and the existing replay writer does not enforce it as a byte cap. No visual replay payload, Redis key-memory cost, 10-agent capacity, quantization comparison, or S11 live training result has been measured. The numeric deployment Redis budget is unknown and must not be inferred from historical estimates.

## Invariants and Seed Facts

- Actor, temporal state, and model-accessible replay contain visual observations and permitted own-action history only. RAM, reward ledger, progress evidence, achievement IDs, privileged labels, and progress metrics remain environment-side.
- S9 capture identity, platform, ownership, warm-up, reset, and disposal contracts remain in force. Missing/invalid visual input never triggers a RAM-policy fallback.
- Follow ADR-0002's Double DQN + Dueling + Noisy Nets starting learner; this ADR does not introduce PPO, n-step returns, recurrent state, or a privileged critic.
- Current S11 production replay accepts only explicit `DisabledZero` experiences with `Reward = 0` and `Done = false`. No S10 evidence becomes reward or completion authority through this decision.
- Legacy replay/model keys remain untouched and are isolated from the S11 visual model.
- S11 history and learner state are per-agent; Redis replay is shared.

## Decision

**Temporal observation.** Use a stateless window of the four most recent unique 84×84 grayscale frames and four most recent executed actions, with validity bits for the initial action history. Reuse S9 preprocessing: seed the frame window from its first ready previous/current pair and append only the newest frame thereafter. Do not duplicate frames to fill the window. Do not select an action until four unique frames and a valid capture are available. Reset frame/action history at episode start, capture failure, source or geometry change, and agent-scope disposal. This is a bounded starting context, not evidence that four frames/actions solve game-level partial observability.

**Learner and evaluation.** Use a trainable visual CNN and separate action-history features feeding Dueling value/advantage heads, with NoisyLinear exploration, one-step Double DQN targets, and the existing target-network concept. Evaluation uses the same versioned observation with gradients and exploration noise disabled and does not mutate replay or optimizer state. S11 defines only the observation/action compatibility contract for resume; S13 owns checkpoint persistence.

**Replay and model versions.** Add a typed `VisualExperienceV1`; do not reinterpret legacy `ModelExperience.StateBytes`. Persist four current `uint8` grayscale frames, one next frame, four prior actions and their validity mask, selected action, reward, nonterminal flag, priority/ID, and independent observation, action-set, and reward-contract versions. Reconstruct next windows by shifting and appending one frame/action, so each transition stores five unique frames. Convert image bytes to normalized float32 at inference/training time. Uniform 8-bit quantization in normalized `[-1,1]` space has a mathematical worst-case rounding error of at most `1/255`; the S9 round-trip oracle remains to be tested.

Use a distinct Redis namespace under the configured prefix, such as `s11:visual:v1:`, and a distinct versioned model-parameter key. Reject missing/unknown observation or action versions before trainer sampling. Do not read, relabel, delete, import, or rewrite legacy replay/model data. Keep reward contract versioning independent from observation/action schema versions.

**Reward boundary.** The current S11 production writer admits only explicit `DisabledZero` records (`Reward = 0`, `Done = false`). Keep the reward-contract field for future compatibility, but register no positive reward producer or progress-based termination until S10's separate qualification gates pass. Candidate evidence and synthetic fixtures remain ineligible production inputs.

**Finite replay storage.** Require a positive deployment setting named `S11_REPLAY_BUDGET_BYTES`; there is no implicit default, and absent/invalid configuration prevents S11 training startup. The budget bounds the shared S11 visual replay and its priority index, not all Redis usage. Before enabling storage, measure serialized payload and actual Redis key memory on an isolated disposable Redis Stack instance with fixed-shape synthetic records. Record the sample count, per-record distribution, and observed upper envelope; derive a strict retained-record cap and verify it under concurrent 10-agent writes. Keep the stream authoritative and the priority index rebuildable. Validate key types before mutation, surface partial-write errors, and pause S11 sampling until index reconciliation rather than assuming Redis/Lua rollback.

The numeric byte budget, actual key overhead, transition rate, and 10-agent capacity remain unmeasured. Record measured and projected values separately; these storage acceptance checks must pass before claiming CAP-4. A short live wiring smoke, if separately approved, does not establish S10 qualification, reward correctness, convergence, game completion, or multi-agent capacity.

## Alternatives Considered

- **LSTM/recurrent DQN with contiguous replay and burn-in:** deferred because recurrent-state replay, reset/burn-in behavior, training cost, and S13 checkpoint coupling add complexity without project-specific evidence of benefit.
- **Persist float32 windows:** preserves S9 values exactly but uses four times the image payload of `uint8` before serialization/index overhead. Retain as a revision option if the quantization test fails or approved learning evidence requires it.
- **Cached/frozen embeddings:** rejected for this learner because they can freeze the trainable encoder or mix encoder versions; they require a separately reviewed gradient- and version-valid design.
- **Reuse legacy replay/model keys:** rejected because existing entries represent a different actor and lack visual observation/action versions.
- **RAM-policy fallback on capture failure:** rejected because it changes the policy input contract and violates ADR-0005.

## Consequences, Risks, and Migration

- Four-frame/action history gives fixed memory and simple feed-forward replay but may not provide enough context for all game decisions; S11 tests boundaries and reports learning evidence without claiming convergence.
- `VisualExperienceV1` adds a new serializer and sampling path. Unknown schema versions fail closed; old data and keys remain unchanged.
- `S11_REPLAY_BUDGET_BYTES` must be provided by deployment, and its record cap must be derived from isolated Redis measurements. Until then, storage acceptance is incomplete and visual training must not start.
- Redis stream/index updates can fail partially. Repository errors must be visible; sampling stays paused until the rebuildable priority index is reconciled with the authoritative stream.
- The quantization error is a mathematical bound only until the S9 conversion test runs.
- No code, live training, data migration, or reward/termination enablement is authorized by this ADR. These remain behind their respective implementation, runtime, and S10 qualification gates.
