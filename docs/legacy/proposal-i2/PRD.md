# Product Requirements: Rust-First Pokémon Red RL Platform

**Status:** Draft for PM review
**Initiative:** [I2 - Rust Platform Migration](initiatives/I2-rust-platform-migration.md)
**Baseline:** [Current state](CURRENT_STATE.md), inspected 2027-01-02

## Problem and outcome

The repository contains a useful but incomplete .NET learning pipeline, fragmented operator workflows, and several evidence gates that distinguish a runnable training loop from verified game progress. The user wants a deliberate Rust migration that reconsiders the whole product and architecture rather than mechanically porting the existing code.

Deliver a researcher-facing system that can train a visual policy with its own action history and plausibly learn to complete Pokémon Red, supported by one cohesive desktop operator experience and a repeatable, one-command Docker Compose headless runtime. The desktop experience must configure ROM/optional State/scripts, control runs, show live visual progress and metrics, and inspect checkpoints/recovery. The trainer/emulator worker and UI must remain separate failure and resource boundaries.

## Users and jobs

| User | Job |
|---|---|
| Researcher/operator | Select legal local game inputs, configure and start/stop training, inspect live frames and run health, and recover from an interruption without corrupting inputs or checkpoints. |
| RL developer | Reproduce an evaluation, inspect agent/environment contracts, measure actual updates and performance, and compare algorithms or storage without relying on unverified claims. |
| Maintainer | Build/test the workspace, understand component ownership through clear navigation, start headless services consistently, and retire legacy code only after a verified cutover. |

## Capabilities and success signals

| ID | Intent | Success signal |
|---|---|---|
| CAP-1 | Train a policy from screenshots and permitted own-action history. | A repeatable test observes a real parameter update from transitions produced by the selected emulator; actor inputs contain no RAM, reward, event, badge or privileged progress data. |
| CAP-2 | Demonstrate plausible learning toward game completion rather than merely a functioning loop. | A pre-registered evaluation protocol records reproducible progress across declared seeds/checkpoints and independently verifies all eight badges and the selected completion stage in at least one non-scripted evaluation. The threshold and protocol are fixed before the scored run. |
| CAP-3 | Provide a unified operator surface for setup, control and monitoring. | A researcher can configure ROM/State/scripts, start/stop/recover a run, view its game frame and metrics, and inspect checkpoint identity/status; failure and unsupported-input states remain explicit and readable. |
| CAP-4 | Make the runtime reproducible and safely recoverable. | A clean environment starts the headless runtime with `docker compose up`; a documented interruption/restart scenario restores only compatible checkpoint state and does not mutate protected source inputs or manufacture progress. |
| CAP-5 | Keep the project understandable and maintainable through migration. | A documented Rust workspace boundary, contributor entry point, build/test commands and runtime/data-flow map agree with the implementation; the old C# implementation remains available until cutover gates pass. |

## Confirmed constraints

- Keep the current C# projects at their existing root paths during migration. Place any future Rust implementation in a clean top-level `rust/` Cargo workspace; do not create that workspace in this PM-review stage.
- Policy observations contain images and permitted own-action history only. RAM, reward, progress labels, event IDs and other privileged data remain in environment-side evaluation/metrics; unknown or discontinuous evidence must fail closed.
- Preserve user-owned ROMs, saves, checkpoints, models and existing emulator sessions. Never package ROMs or private saves.
- Separate the UI from the long-lived trainer/emulator worker for failure containment and resource ownership.
- Preserve useful existing test results and design lessons as evidence; do not inherit old formulas, C# architecture or DQN weights as mandatory compatibility.
- Do not choose an emulator, ML framework, GUI framework, replay backend or storage source of truth before its proof-of-fit and legal gates.
- Use measurable incremental vertical slices; avoid a large speculative rewrite.

## Non-goals

- Porting TorchSharp weights or promising compatibility with old model/replay formats.
- Completing S24, S29, S31 or other existing I1 work as part of this Initiative draft.
- Enabling production rewards/termination using the current unqualified runtime.
- Shipping emulator ROMs, user saves, models, private evidence or unreviewed third-party binaries.
- Creating the Rust workspace, selecting final technology, approving architecture or creating Stories in this PM stage.
- Claiming full-game mastery from a short smoke, synthetic fixture, benchmark headline or single pipeline update.

## Assumptions to verify

- A Rust implementation can meet end-to-end training throughput and operator needs on the project's target Windows workstation while retaining a viable headless container path.
- At least one emulator candidate can meet Pokémon Red support, deterministic stepping, save/restore, legally usable licensing and isolated multi-instance requirements.
- Rust-native training and GUI frameworks can provide enough GPU and UI capability without requiring the current C# runtime.
- A one-command headless runtime plus a host-native desktop client is a clearer and more portable setup than forcing display/UI dependencies into a headless container.

## Scope boundary

The evidence baseline and proposed Epic sequence live in the [I2 Initiative](initiatives/I2-rust-platform-migration.md). Candidate evaluation and gates are in the [migration plan](MIGRATION_PLAN.md). This PRD defines outcomes; it does not approve a target architecture.
