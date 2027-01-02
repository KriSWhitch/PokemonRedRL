# I1 — Rust Platform Migration

**ID:** I1
**Status:** PM-approved; architecture phase next
**Mode:** Automated
**Route:** Initiative flow; PM-approved requirements; architecture/proof-of-fit gate next
**Authority:** User-approved baseline, PRD, migration strategy and proposed E1–E10 map on 2027-01-02; this does not approve architecture, technology candidates or implementation.
**Parent:** Standalone Initiative
**Base branch:** `development` at `7f4d35835ae869eacd9569867de2405d83bea88a`
**Branch state:** Existing host-assigned worktree retained as historical session detail; no branch rename planned.
**Created:** 2027-01-02

## Outcome

Deliver a reinforcement-learning system that trains from screenshots and permitted own-action history and can plausibly learn to complete Pokémon Red. Provide one cohesive desktop operator experience to configure local ROM/optional State/scripts, manage runs, view live gameplay and metrics, and inspect checkpoint/recovery state. Provide a repeatable one-command Docker Compose headless runtime. Keep the native operator UI and long-lived emulator/trainer worker in separate failure and resource boundaries.

Plan an incremental vertical-slice migration into an isolated top-level `rust/` Cargo workspace. Keep the current C# projects and protected data at their existing paths until verified cutover. Reconsider the emulator, ML, UI and storage choices; do not mechanically port old APIs, reward formulas, data formats or TorchSharp weights without evidence. The existing application is a comparison baseline, not the future architecture contract.

## Motivation

The current repository contains valuable emulator, visual learning, progress, checkpoint, storage, deployment and operator evidence, but it does not establish end-to-end full-game learning or qualify every runtime boundary. Historical initiative, story and ADR records capture real lessons and open gates; they are preserved under [`docs/legacy/`](../legacy/README.md), not carried forward as active requirements or decisions. The [current-state baseline](../CURRENT_STATE.md) separates evidence from the proposal, the [PRD](../PRD.md) defines outcomes, and the [migration plan](../MIGRATION_PLAN.md) defines the candidate gates.

## Initiative success signals

- A reproducible end-to-end run consumes emulator-produced images and permitted own-action history, performs real optimizer updates, and reports progress against a fixed baseline and pre-registered evaluation configuration.
- Actor input and model-accessible replay contain no RAM, reward, achievement, event, completion or other privileged environment data. Invalid, stale, discontinuous or unsupported evidence fails closed.
- A declared non-scripted evaluation independently verifies all eight badges and a selected completion stage in at least one trained-policy run; protocol, seeds/checkpoints and threshold are fixed before the scored run.
- An operator configures local game inputs, manages and recovers runs, sees live frames/status/metrics, and inspects checkpoint identity without owning or crashing the worker.
- `docker compose up` starts the documented headless runtime without bundling ROMs/saves or a GUI/display stack; setup, health, logs, bounded shutdown and persistent state are reproducible on a clean supported environment.
- Legacy code and user data remain available until capability parity, protected-data handling, rollback and explicit retirement criteria pass.

## Constraints

- User-owned ROM, State, save, checkpoint and model files are protected; tests use isolated copies and no private game files are published or packaged.
- Keep current C# projects at their present root locations while the new target is planned under `rust/`.
- Policy input is pixels and permitted own-action history. Verified RAM is environment-side only after exact runtime/read-map/transition qualification.
- UI and worker have separate lifecycle, failure and resource boundaries.
- Third-party candidates require exact revision, license/provenance, build recipe and Pokémon Red fit evidence. Popularity and unrelated benchmarks are not qualification.
- Define workload, thresholds and evaluation protocol before scored runs. Preserve failures, skips and unsupported results.

## Non-goals

- Completing historical S24, S29 or S31 work, or treating their branch aliases as delivered implementation.
- Enabling production progress reward/termination before runtime, transition, replay and recovery gates pass.
- Porting legacy DQN weights, replay/model formats or C# interfaces by default.
- Creating the Rust workspace, selecting final technology, approving an ADR, creating Stories or writing production Rust code in this PM stage.
- Moving, removing or archiving current source or protected data before cutover gates pass.

## Proposed Epic map

The following ten Epics are a PM proposal. They remain Planned; no Epic branches or Story IDs are created before the required review gates.

| ID | Epic | Intent | Success signal | Depends on |
|---|---|---|---|---|
| E1 | [Baseline, Requirements and SDD](../epics/E1-baseline-requirements-sdd.md) | Establish the evidence baseline, user-facing requirements, risk register and spec-driven verification protocol. | Every load-bearing fact has a source; each capability has a measurable method and pre-registered threshold; no status is inferred from an alias branch. | — |
| E2 | [Proof-of-Fit and Architecture Gates](../epics/E2-proof-of-fit-architecture-gates.md) | Compare emulator, training, desktop, storage and deployment candidates under legal, reproducibility and workload constraints. | Selected candidates have exact revisions/licenses and reproducible Pokémon Red measurements; alternatives and decisions are recorded before implementation. | E1 |
| E3 | [Rust Workspace and Contracts](../epics/E3-rust-workspace-contracts.md) | After architecture approval, establish a navigable, independently testable Rust workspace and explicit versioned boundaries. | `rust/` builds/tests independently; typed contracts preserve ownership and the policy/environment data split. | E2 |
| E4 | [Deterministic Emulator Environment](../epics/E4-deterministic-emulator-environment.md) | Provide an isolated reset/step/frame/action environment with verified identity and lifecycle semantics. | Repeated declared traces meet pre-registered determinism, reset/restore, identity, data-protection, concurrency and failure thresholds. | E3 |
| E5 | [Training and Evaluation Vertical Slice](../epics/E5-training-evaluation.md) | Prove that a policy learns from real environment-produced visual transitions and evaluate it reproducibly. | A real parameter update is measured and evaluation across declared seeds/checkpoints compares against a fixed baseline without privileged policy inputs. | E4 |
| E6 | [Progress, Checkpoints and Recovery](../epics/E6-progress-checkpoints-recovery.md) | Bind environment-side progress to safe reward/termination and compatible durable recovery. | Independently witnessed transitions are idempotent; reset, stale evidence, crash, retry and incompatible checkpoints fail safely without policy leakage. | E4, E5 |
| E7 | [Desktop Operator Experience](../epics/E7-desktop-operator-experience.md) | Provide the cohesive host-native setup, run control and visual monitoring workflow. | A researcher configures inputs, controls/reconnects, sees frames/metrics and inspects recovery while worker failure leaves the UI responsive. | E3–E6 |
| E8 | [Scale and Storage](../epics/E8-scale-and-storage.md) | Optimize concurrency, replay and persistence only when measured workload requires it. | Predeclared throughput, memory, storage, fairness and reliability budgets pass; Redis is retained only if it meets a measured multi-worker need. | E5, E6 |
| E9 | [Docker Runtime Packaging](../epics/E9-docker-runtime-packaging.md) | Package a reproducible headless worker/emulator runtime with a simple Compose entry point. | A clean supported host starts healthy headless services; shutdown, logs, volumes and local UI attachment work without ROMs or display services in the container. | E4–E8 |
| E10 | [Legacy Cutover and Retirement](../epics/E10-legacy-cutover-retirement.md) | Transition from the C# baseline only after parity, data protection, recovery and rollback are demonstrated. | Accepted capabilities have Rust parity evidence, protected data is preserved, rollback works, and a reviewed decision authorizes any retirement. | E1–E9 |

## Open questions

- Which emulator and ML backend pass the complete legal and technical proof-of-fit gates?
- Which native desktop framework meets accessibility, visual polish, host support and worker isolation needs?
- What evidence establishes actual game progress and completion for the selected ROM/runtime?
- What evaluation threshold makes “plausibly learns” meaningful without overstating a lucky run?
- What measured concurrent workload would justify Redis rather than local replay/checkpoint storage?
- Which historical results remain useful evidence, independent follow-on work, or obsolete plans after this Initiative is reviewed?

## Decision boundary

This is a fresh active planning generation, reset by explicit user direction. Historical IDs and records remain unchanged under `docs/legacy/`; the active sequence begins at I1/E1, with no Stories allocated. The user approved the PM baseline, PRD, migration strategy and proposed Epic map; architecture and technology remain unapproved, and this approval does not authorize Stories or implementation.

## PM-slice synchronization checkpoint

**Approval provenance:** The user approved the PM baseline, PRD, migration strategy and proposed E1–E10 map on 2027-01-02, then explicitly authorized synchronizing that planning package to the configured `development` base and selected the dedicated `/bmad-pm-sync` route.

**Approved source slice:** The active Rust-generation `CURRENT_STATE`, `PRD`, `MIGRATION_PLAN`, Initiative, E1–E10 Epic map, `WORK_ITEMS`, active project overview/spec/code map, user-directed relocation of prior planning/evidence under `docs/legacy/`, and directly required BMAD configuration, routing, generated skill, synchronization tests and navigation documentation. This does not include source/runtime changes, user data, Stories, architecture decisions or accepted technology selections.

**Lifecycle boundary:** This is an open-Initiative PM checkpoint, not archive, completion or closure. I1 remains PM-approved with architecture/proof-of-fit pending; E1–E10 remain Planned; no Stories or implementation are authorized. The checkpoint is not recorded as synchronized until the destination merge and remote verification succeed.
