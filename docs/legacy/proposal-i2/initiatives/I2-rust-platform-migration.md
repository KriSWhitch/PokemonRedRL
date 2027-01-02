# I2 — Rust Platform Migration

**ID:** I2
**Status:** Draft; PM review required
**Mode:** Automated
**Authority:** User-directed migration planning; this draft does not claim user approval of its architecture or technology candidates.
**Parent:** Standalone Initiative
**Base branch:** `development`
**Branch:** `initiative/i2-rust-platform-migration`
**Created:** 2027-01-02

## Outcome

Deliver a researcher-facing Pokémon Red reinforcement-learning platform that trains a policy from screenshots and permitted own-action history and can plausibly learn to complete the game. Provide one cohesive desktop operator experience for configuring local ROM/optional State/scripts, managing training, viewing live gameplay and metrics, and inspecting checkpoint/recovery state. Provide a repeatable one-command Docker Compose headless training/runtime setup. Keep the desktop UI and long-lived emulator/trainer worker in separate failure and resource boundaries.

Migrate incrementally into a clean top-level `rust/` Cargo workspace. Leave current root-level C# projects and protected data in place until a verified cutover. Do not mechanically port old APIs, reward formulas or TorchSharp weights unless later evidence justifies compatibility. Treat the .NET implementation as a comparison baseline, not as the architecture contract.

## Motivation

The current repository contains useful visual learning, emulator, reward, persistence, deployment and operator experience evidence, but it does not establish end-to-end learning or qualified full-game completion. Earlier architecture choices were made against a changing baseline; new emulator, ML, UI and storage candidates now warrant direct, reproducible proof-of-fit before implementation. The [current-state snapshot](../CURRENT_STATE.md) separates integrated facts from persisted branch work, and the [PRD](../PRD.md) turns the user's product outcome into testable capabilities.

## Initiative success signals

- A reproducible end-to-end run consumes emulator-produced images and permitted own-action history, performs real optimizer updates and reports evaluation progress against a fixed baseline and pre-registered seeds/configuration.
- Actor inputs and model-accessible replay contain no RAM, reward, achievement, event, completion or other privileged environment data. Invalid, stale, discontinuous or unsupported progress fails closed.
- A declared non-scripted evaluation independently verifies all eight badges and the selected completion stage in at least one trained-policy run; the evaluation protocol, seeds/checkpoints and success threshold are fixed before the scored run.
- The desktop operator can configure local game inputs, manage and recover runs, see live frames/status/metrics and inspect checkpoint identity without owning or crashing the trainer/emulator worker.
- `docker compose up` starts the documented headless runtime without bundling ROMs, saves or a GUI/display stack. Setup, health, logs, bounded shutdown and persistent state are reproducible on a clean environment.
- Legacy code and data remain available until capability parity, protected-data handling, rollback and explicit retirement criteria pass.

## Constraints

- User-provided ROM, State, save, checkpoint and model files remain protected. Only isolated working copies may be used by tests; never publish or package private game data.
- Keep current C# projects at their present root locations while the new implementation is under `rust/`.
- Separate policy and environment contracts. Pixels and permitted own-action history are actor input; verified RAM is environment-side only after the exact runtime/read-map/transition path is qualified.
- Keep the operator UI and long-running worker as distinct failure/resource boundaries with explicit lifecycle and communication contracts.
- Select dependencies only after reviewing exact revision, license, reproduction instructions and Pokémon Red fit. Do not infer correctness from stars, another game's benchmark or README claims.
- Establish workloads, thresholds and evaluation protocol before collecting scored results; preserve failed and skipped outcomes.

## Non-goals

- Completing S24, S29 or S31 as part of this Initiative draft, or claiming their branch names represent delivered work.
- Enabling the current production reward/termination path before its runtime, transition, replay and recovery gates pass.
- Porting legacy DQN weights, old model/replay formats or C# interfaces by default.
- Creating the Rust workspace, selecting final emulator/ML/UI/storage technologies, approving an ADR, creating Stories or writing production Rust code in this PM stage.
- Removing, moving or archiving legacy sources or protected data before the final cutover gates.

## Proposed Epic map

The IDs below are allocated in order from the current registry. The map is a PM proposal; the Epics remain Planned, no Epic branch is created, and no Story IDs are allocated until the Initiative breakdown is reviewed.

| ID | Epic | Intent | Success signal | Depends on |
|---|---|---|---|---|
| E6 | [Baseline, Requirements and SDD](../epics/E6-baseline-requirements-sdd.md) | Establish the evidence baseline, user-facing requirements, risk register and spec-driven verification protocol. | Current facts and open gates have sources; each Initiative signal has a pre-registered measurement/test method and no status is inferred from an alias branch. | - |
| E7 | [Proof-of-Fit and Architecture Gates](../epics/E7-proof-of-fit-architecture-gates.md) | Compare emulator, training, desktop, storage and deployment candidates under legal, reproducibility and workload constraints. | Candidate decisions cite exact revisions/licenses and reproducible Pokémon Red measurements; alternatives and rejected options are recorded in a reviewed architecture decision. | E6 |
| E8 | [Rust Workspace and Contracts](../epics/E8-rust-workspace-contracts.md) | Establish the navigable Rust workspace and explicit versioned boundaries after architecture approval. | `rust/` builds/tests independently; typed contracts and ownership rules prevent UI, worker, environment and policy responsibilities from collapsing together. | E7 |
| E9 | [Deterministic Emulator Environment](../epics/E9-deterministic-emulator-environment.md) | Provide an isolated reset/step/frame/action environment with verified emulator identity and lifecycle semantics. | Repeated declared action traces reproduce frame and environment outputs; reset/save/restore, identity, input protection, concurrency and failure paths meet predeclared thresholds. | E8 |
| E10 | [Training and Evaluation Vertical Slice](../epics/E10-training-evaluation.md) | Prove that a policy learns from real environment-produced visual transitions and evaluate it reproducibly. | A measured parameter update occurs on a declared baseline; evaluation results across predeclared seeds/checkpoints compare against a fixed baseline without privileged policy inputs. | E9 |
| E11 | [Progress, Checkpoints and Recovery](../epics/E11-progress-checkpoints-recovery.md) | Bind environment-side verified progress to safe, idempotent reward/termination and compatible recovery. | Independently witnessed transitions pay/terminate once; reset, stale evidence, crash, retry and incompatible checkpoint paths fail safely and never leak progress to the actor. | E9, E10 |
| E12 | [Desktop Operator Experience](../epics/E12-desktop-operator-experience.md) | Provide the cohesive host-native setup, run control and visual monitoring workflow. | A researcher configures ROM/State/scripts, starts/stops/reconnects, views live frames/metrics and inspects recovery state while worker failure leaves the UI responsive. | E8-E11 |
| E13 | [Scale and Storage](../epics/E13-scale-and-storage.md) | Optimize concurrency, replay and persistence only where measured workload requires it. | Before/after measurements meet predeclared throughput, memory, storage, fairness and reliability budgets; Redis is retained only if it wins a defined multi-worker need. | E10, E11 |
| E14 | [Docker Runtime Packaging](../epics/E14-docker-runtime-packaging.md) | Package a reproducible headless worker/emulator runtime with a simple Compose entry point. | On a clean supported host, `docker compose up` starts healthy headless services; shutdown, logs, volumes and local UI attachment work without ROMs or a display server in the container. | E9-E13 |
| E15 | [Legacy Cutover and Retirement](../epics/E15-legacy-cutover-retirement.md) | Transition from the C# baseline only after parity, data protection, recovery and rollback are demonstrated. | Each accepted capability has Rust parity evidence, protected legacy data is preserved, rollback works and a reviewed decision authorizes any source retirement. | E6-E14 |

## Initiative record disposition

I1 remains In Progress and its accepted/history records remain intact. I2 proposes a better migration plan; it does not mark I1, E3, E5 or any unfinished Story Done or superseded. E3/S16/S23 and the incomplete E5/S29 checkpoint are now present in development through the recorded I1 synchronization; their source evidence and open gates remain distinct from I2 planning. After PM review, explicitly decide whether open I1 work should continue, be deferred or be superseded by a separately approved scope change.

## Open questions

- Which emulator and ML backend pass the complete proof-of-fit gates?
- Which native desktop framework best meets accessibility, visual polish, host support and worker isolation needs?
- What evidence establishes actual game progress and completion on the selected ROM/runtime?
- What training/evaluation threshold makes "plausibly learns" meaningful without overstating a lucky run?
- What measured concurrent workload would justify Redis rather than local replay/checkpoint storage?
- Which current I1 artifacts become reusable evidence, independent follow-on work or obsolete plans after the new Initiative is approved?

## Source artifacts

- [Current-state baseline](../CURRENT_STATE.md)
- [PRD](../PRD.md)
- [Rust migration plan and candidate research](../MIGRATION_PLAN.md)
- [Project context and architecture decisions](../PROJECT_SPEC.md)
- [Work-item registry](../WORK_ITEMS.md)
