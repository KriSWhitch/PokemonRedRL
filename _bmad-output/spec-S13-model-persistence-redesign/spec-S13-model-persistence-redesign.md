---
companions: [architecture.md, tickets.toml, verification.md, .memlog.md]
sources:
  - docs/WORK_ITEMS.md
  - docs/epics/archive/E2-rl-training-and-models.md
  - docs/adr/ADR-0009-atomic-progress-reward-commits.md
  - docs/adr/ADR-0010-visual-temporal-dqn-bounded-replay.md
  - docs/stories/archive/S11-dual-modality-network-trainer.md
  - docs/stories/archive/S22-verified-progress-rewards.md
  - _bmad-output/spec-S11-dual-modality-network-trainer/spec-S11-dual-modality-network-trainer.md
---

# Spec: S13 Model Persistence Redesign

**Status:** Implemented (2026-12-29)
**Review Status:** Pass with Notes (2026-12-29)
**ID:** S13
**Depth:** Full
**Flow:** Full
**Initiative:** I1 — Computer-Vision + RL Overhaul
**Parent Epic:** E2 — RL Training and Models
**Parent Branch:** `epic/e2-rl-training-and-models`
**Branch:** `kriswhitch-s13-training-persistence`
**Created:** 2026-12-29

## Why

The S11 visual learner currently synchronizes model weights but does not provide a compatible, identifiable training checkpoint that can resume the learner and its experiment state. Restarting without a checkpoint can lose optimizer progress and training position; reusing incompatible weights, replay, or reward-ledger state can silently change policy behavior or pay an achievement twice. S13 closes that persistence boundary without claiming production reward eligibility.

## Capabilities

| ID | Intent | Success Signal |
|---|---|---|
| CAP-1 | Save and resume an identifiable visual-policy training checkpoint without silently substituting legacy or incompatible state. | A CPU round trip restores the compatible model and target parameters, optimizer and trainer counters, and the required exploration/RNG state; the next deterministic evaluation agrees with the pre-save result. Unsupported, malformed, or incomplete checkpoints are rejected before any live trainer state is changed. |
| CAP-2 | Bind each checkpoint to the exact S11 observation/action and S22 reward/playthrough contracts it represents. | Checkpoint metadata records and validates schema, observation, action-set, reward-contract and applicable progress-catalog versions, plus ROM/read-map and stable playthrough/ledger identity. Tests reject mismatched or missing required identity/version data without changing the checkpoint, replay, model, or ledger. |
| CAP-3 | Resume temporal policy state explicitly without treating prior progress as a new achievement. | Resume resets the four-frame/four-action window, waits for four new unique frames and valid action history, and never reevaluates progress; tests prove no stale window crosses the resume boundary and no initial achievement is newly rewarded. |
| CAP-4 | Keep checkpoint persistence isolated from legacy and unrelated training data. | Tests prove checkpoint save/load touches only the S13-owned namespace/path, never reads or changes legacy model/replay keys, unversioned replay, ROMs, saves, or user configuration, and fails closed on a conflicting checkpoint identity. |

## Constraints

- Preserve S11's CPU learner and versioned visual observation/action/reward contracts; do not enable GPU, replace the learner, or add a RAM policy path.
- Keep S22 rewards and progress-based termination disabled unless the independent S10 qualification gates pass; checkpoint resume cannot qualify evidence or create a reward.
- Keep legacy model/replay data unchanged. Do not inspect, relabel, migrate, or delete it, and do not overwrite ROMs, save states, model backups, personal configuration, or shared training data.
- Checkpoint identity must preserve the stable logical playthrough and S22 ledger/catalog relationship; never derive a new identity from a process/session ID or decreasing progress counter.
- Tests must use CPU and isolated disposable storage only; no shared/user Redis database or live emulator is a verification target.

## Non-goals

- Migrating legacy model weights, replay entries, or incompatible checkpoints.
- Qualifying S10 runtime/lifecycle evidence, enabling positive production rewards, or enabling progress-based termination.
- Changing S11 observation/action/reward semantics, the selected DQN algorithm, deployment replay budget, or GPU support.
- Integrating the unfinished E2 branch into I1 or `development`.

## Success Signal

A focused CPU persistence suite saves and resumes a compatible visual training checkpoint with required model/optimizer/training/RNG and identity metadata; it rejects malformed and contract-mismatched state before mutation; it proves temporal state is explicitly restored or reset and that a pre-existing achievement is not rewarded again. The solution build passes. Redis checks, if required by the approved architecture, use a disposable isolated instance and unique keys. No live game, S10 qualification, production reward, or deployment-capacity claim is inferred.

## Open Questions

- Q1-Q5: Resolved by the approved component design in [architecture.md](architecture.md) and [ADR-0011](../../docs/adr/ADR-0011-versioned-visual-training-checkpoints.md). Exact TorchSharp API behavior remains an implementation verification prerequisite; unsupported behavior must not fall back to partial resume.

## Assumptions

- S11 and S22 are prerequisites already merged into the E2 parent; the current working branch starts at the published E2 tip.
- The S11 CPU target, observation schema v1, action-set v1, and current `DisabledZero` reward behavior remain the baseline.
- A compatible reward-enabled resume must verify the existing stable playthrough identity and catalog-pinned ledger; it cannot create a new ledger or infer compatibility.
- The approved architecture selects local atomic files, explicit per-trainer CPU RNG state, and reset/warm-up temporal resume.
