---
companions: [architecture.md, verification.md, tickets.toml, .memlog.md]
sources:
  - docs/WORK_ITEMS.md
  - docs/epics/archive/E2-rl-training-and-models.md
  - docs/adr/ADR-0002-rl-algorithm-review.md
  - docs/adr/ADR-0005-visual-policy-ram-progress-boundary.md
  - docs/adr/ADR-0009-atomic-progress-reward-commits.md
  - docs/adr/ADR-0010-visual-temporal-dqn-bounded-replay.md
  - docs/stories/archive/S9-vision-project-frame-pipeline.md
  - docs/stories/archive/S22-verified-progress-rewards.md
---

# Spec: S11 Visual Policy and Online Trainer

**Status:** Done
**Acceptance review:** Pass with Notes (2026-12-28); the user explicitly deferred the remaining long-duration resource and production-capacity notes on 2026-12-28, accepting S11 only within the bounded CPU pilot scope. See [verification results](verification.md).
**ID:** S11
**Depth:** Full
**Flow:** Full
**Initiative:** I1 — Computer-Vision + RL Overhaul
**Parent Epic:** E2 — RL Training and Models
**Parent Branch:** `epic/e2-rl-training-and-models`
**Branch:** `story/s11-dual-modality-network-trainer`
**Created:** 2026-12-28

## Why

The approved learner must act from images and its own interaction history instead of the legacy 14-value RAM-derived state. S11 now integrates S9 capture/preprocessing with a four-frame visual policy, online learner, versioned replay, and a required positive configured replay-byte bound. Episode metrics report candidate progress separately from zero production reward, unverified completion, disabled novelty, and learner loss. Current progress evidence is not production-eligible, so this work cannot enable positive progress rewards or claim rewarded gameplay.

## Capabilities

| ID | Intent | Success Signal |
|---|---|---|
| CAP-1 | Select actions from visual observations and permitted own-action history only. | With model/history/visual inputs fixed, perturbing every environment-side RAM, progress, reward-ledger, and event value leaves actor inputs and deterministic action outputs unchanged; unavailable visual input fails explicitly and never falls back to RAM. |
| CAP-2 | Preserve enough bounded temporal context for the selected learner and replay model. | Tests prove chronological sequence construction/sampling, episode and capture-failure reset, agent isolation, correct evaluation initialization, and an explicit temporal-state compatibility contract for S13 resume; no sequence crosses a reset or identity boundary. |
| CAP-3 | Train the approved learner online and support a non-learning evaluation mode. | A bounded synthetic eligible batch produces a real parameter update; evaluation produces repeatable actions with learning and exploration noise disabled and leaves model/optimizer state unchanged. |
| CAP-4 | Persist only version-compatible learning observations within an explicit storage budget. | Versioned replay round-trips the chosen observation/sequence representation; unknown or legacy records remain excluded without mutation; measured per-transition cost and the bounded 10-agent workload fit the finite Redis budget recorded by architecture approval, with projections distinguished from observed capacity. |
| CAP-5 | Keep progress rewards, novelty, training loss, and game progress distinct. | Reporting tests separate badge identities, selected milestones, qualified completion status, reward totals, novelty, and loss; while S10 gates remain open, completion is never reported as verified and production progress reward/termination remain disabled; optional S12 novelty is off for the initial baseline. |

## Constraints

- Actor and temporal state receive images and permitted own-action history only. RAM, progress evidence, achievement IDs, reward-ledger state, privileged labels, and critic inputs cannot reach model-accessible inputs or replay observations.
- Follow ADR-0002's Double DQN, Dueling Heads, and Noisy Nets starting learner. An algorithm replacement requires a separately approved decision; PPO is not an S11 shortcut.
- Reuse S9 capture/preprocessing contracts where compatible, but do not equate its two-frame stack with long-term temporal memory or silently ignore missing capture.
- Preserve S22's zero/disabled production reward behavior until independent S10 runtime/lifecycle eligibility and actual transitions are qualified. Synthetic fixtures test logic only.
- Version compatibility must cover observation/temporal sequence, action, and reward contracts; an existing reward-contract version alone does not prove visual replay compatibility.
- Preserve existing ROMs, saves, model files, replay data, and user configuration. Do not migrate, delete, or relabel existing records; incompatible data must be isolated or rejected.
- Bound tensor/native-resource ownership, sequence length, replay storage, and verification runs. Do not claim multi-agent capacity from theoretical estimates.
- No production dependency or emulator-protocol change without a reviewed need and approval.

## Non-goals

- Qualifying or repairing S10's evidence source, lifecycle eligibility, or real badge, starter, and post-credits transitions.
- Enabling positive production progress rewards, progress-based termination, or claiming rewarded end-to-end gameplay.
- Proving convergence, full-game completion, or ten-agent capacity with a short smoke test.
- Enabling S12 novelty for the initial progress-reward baseline.
- Migrating legacy replay/model/checkpoint data or redesigning S13 persistence beyond defining the compatibility contract S13 must honor.
- Replacing the approved DQN algorithm with PPO or another learner.

## Success Signal

Focused tests prove actor/RAM isolation, temporal reset and replay boundaries, versioned storage compatibility, actual online parameter updates, deterministic evaluation without learning/noise, and resource disposal. A measured finite replay/storage budget is recorded before storage representation is accepted. Any bounded live training smoke is separately authorized and demonstrates wiring only; it cannot establish S10 eligibility, positive reward behavior, real progress transitions, convergence, or game completion.

## Verification

The approved risk-based matrix, actual build/test results, measured isolated Redis fixture, and outstanding acceptance gaps are recorded in the [S11 verification results](verification.md). Automated CPU, synthetic actor-boundary perturbation, and disposable-Redis checks pass; deployment/environment gates remain open, while CAP-5's candidate-only reporting separation is covered by synthetic tests. Implementation is not equivalent to acceptance.

## Resolved Architecture Questions

- Q1: Resolved by [ADR-0010](../../docs/adr/ADR-0010-visual-temporal-dqn-bounded-replay.md): use a stateless four-unique-frame/four-action window with explicit reset and versioned replay contracts. This is a bounded starting design, not a claim that the temporal horizon is sufficient for full-game learning.
- Q2: Resolved architecturally by ADR-0010: require a positive `S11_REPLAY_BUDGET_BYTES` setting and derive the retained-record cap from isolated Redis key-memory measurements. The numeric deployment value, observed overhead, transition rate, and 10-agent capacity remain acceptance evidence; they are not guessed in this decision.

## Open Questions

- Q3: Is a bounded live capture/action/update smoke available within an explicitly isolated, non-destructive execution boundary? If not, record it as unverified and do not substitute an offline fixture.

## Assumptions

- S7, S8, S9, S10, and S22 are registered prerequisites; S22 is merged into the parent E2 branch.
- S9's diagnostic frame pipeline can be consumed by the agent without adding a RAM fallback or changing its capture ownership guarantees.
- The initial S11 learner uses the approved DQN algorithm and may be tested with synthetic records while production progress rewards remain disabled.
