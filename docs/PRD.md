# Product Requirements: Pokémon Red RL Platform

**Status:** PM-approved requirements; architecture not approved
**Initiative:** [I1 — Rust Platform Migration](initiatives/I1-rust-platform-migration.md)
**Baseline:** [Current state](CURRENT_STATE.md)

## Problem and outcome

The existing C#/.NET implementation is useful historical and comparative evidence, but does not establish the desired end-to-end learning and operator experience. The project needs a deliberate migration plan that reconsiders implementation choices while preserving verified lessons and user data.

Deliver a reinforcement-learning system that trains from game images and its permitted own-action history and can plausibly learn to complete Pokémon Red. Pair it with one cohesive desktop operator experience for configuring local game inputs, controlling training, viewing live gameplay and metrics, and inspecting checkpoints/recovery. Provide a repeatable one-command Docker Compose headless runtime. Keep the native UI and long-lived emulator/trainer worker in separate failure and resource boundaries.

## Users and jobs

| User | Job |
|---|---|
| Researcher/operator | Select private local inputs, configure and control a run, inspect live frames and health, and recover without corrupting inputs or checkpoints. |
| RL developer | Reproduce evaluations, inspect policy/environment boundaries, measure actual optimizer updates, and compare algorithms/storage against a fixed baseline. |
| Maintainer | Navigate the workspace, build and verify components, start headless services consistently, and retain a safe legacy rollback path until cutover. |

## Capabilities and success signals

| ID | Intent | Success signal |
|---|---|---|
| CAP-1 | Train a policy from screenshots and permitted own-action history. | A repeatable test observes a real parameter update from transitions produced by the selected emulator; policy inputs and replay contain no RAM, reward, event, badge or other privileged progress data. |
| CAP-2 | Demonstrate learning toward game completion, not just a functioning loop. | A pre-registered evaluation records reproducible progress across declared seeds/checkpoints and independently verifies all eight badges and a declared completion stage in at least one non-scripted run. The protocol and threshold are fixed before scored runs. |
| CAP-3 | Provide one cohesive operator surface for setup, control and monitoring. | An operator can configure a ROM and optional State/scripts, start/stop/reconnect, view frames and metrics, inspect checkpoint/recovery identity, and receive actionable errors while worker failure leaves the UI responsive. |
| CAP-4 | Make the runtime reproducible and recoverable. | On a clean supported environment, `docker compose up` starts healthy headless runtime services; documented restart restores only compatible checkpoint state and does not mutate protected inputs or manufacture progress. |
| CAP-5 | Keep the project understandable and maintainable through migration. | A navigable Rust workspace, contributor guide, build/test commands and runtime/data-flow map agree with implementation; legacy C# remains available until cutover gates pass. |

## Confirmed constraints

- Keep existing C# projects at their current root paths while the new implementation is planned for an isolated top-level `rust/` Cargo workspace. The workspace is not created in this planning stage.
- The policy receives images and permitted own-action history only. RAM, reward, progress labels, event IDs and other privileged data remain environment-side; unknown, stale or discontinuous evidence fails closed.
- Preserve user-owned ROMs, saves, checkpoints, models and existing emulator sessions. Never package private game files.
- Separate the operator UI from the long-lived emulator/trainer worker and make ownership, cancellation, health and reconnection explicit.
- Preserve implementation/test results as evidence without inheriting old formulas, C# architecture, DQN weights or Redis as mandatory compatibility.
- No emulator, ML, UI, replay backend or source of truth is selected before legal review and measurable proof-of-fit.
- Use incremental vertical slices; avoid a large speculative rewrite.

## Non-goals

- Porting TorchSharp weights or promising compatibility with old model/replay formats.
- Completing S24, S29 or S31 as part of this Initiative; their historical statuses remain in legacy records.
- Enabling production reward/termination through an unqualified runtime.
- Shipping ROMs, saves, private evidence or unreviewed third-party binaries.
- Creating Rust source, a workspace, Stories, or an accepted architecture during this PM stage.
- Claiming game mastery from a smoke test, synthetic fixture, benchmark headline or single update.

## Assumptions to verify

- A Rust implementation can meet training and operator needs on the supported Windows host while retaining a viable headless container path.
- At least one emulator candidate can meet Pokémon Red compatibility, deterministic stepping, state lifecycle, legal use and isolated-instance requirements.
- Rust training and UI frameworks can meet GPU, accessibility, responsiveness and polish needs without requiring the C# runtime.
- A one-command headless runtime plus a native host UI is clearer and safer than forcing display/UI dependencies into the worker container.

The [I1 Initiative](initiatives/I1-rust-platform-migration.md) owns the proposed Epic sequence. The [migration plan](MIGRATION_PLAN.md) records the candidate gates. This PRD defines outcomes, not architecture approval.
