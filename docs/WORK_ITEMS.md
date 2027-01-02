# Active Work Item Registry

**Updated:** 2027-01-02
**Generation:** Rust migration planning, reset by explicit user direction
**Authority:** This file is the source of truth for the active Initiative/Epic/Story hierarchy, lifecycle, dependencies, branch state and next action. Legacy records under `docs/legacy/` are evidence only and do not consume active I/E/S identifiers.

## Active ID allocation

| Namespace | Allocated in this generation | Next available |
|---|---|---|
| Initiative | I1 | Next sequential ID |
| Epic | E1–E10 | E11 |
| Story/Bug | None | S1 |
| ADR | None | ADR-0001 |
| Brainstorm | None | BR-0001 |

The user-directed reset preserves previous IDs and records under `docs/legacy/`; it does not rewrite their historical contents. IDs are stable within this active generation. Do not import legacy status, approval, branch or completion state into this registry.

## I1 PM-slice authorization

On 2027-01-02 the user approved the Rust-generation baseline, PRD, migration strategy and proposed E1–E10 map, and authorized synchronizing that exact PM planning slice to the configured `development` base through `/bmad-pm-sync`. The slice includes active-generation planning records, the relocation of prior planning/evidence to `docs/legacy/`, and directly required BMAD configuration, routing, skill, test and navigation changes; it excludes source/runtime changes, protected data, Stories, architecture decisions and technology selection. I1 remains In Progress and PM-approved, architecture/proof-of-fit remains pending, E1–E10 remain Planned, and no Story or implementation is authorized. Source checkpoint `f1372a4c5496247f3507c99acd0b792891c8ee31` is recorded by the non-closure synchronization merge commit; remote destination parity is verified separately before reporting completion.

## Initiative

| ID | Title | Status | Parent | Branch state | Next action |
|---|---|---|---|---|---|
| I1 | [Rust Platform Migration](initiatives/I1-rust-platform-migration.md) | In Progress; PM-approved | Standalone | PM slice merged into `development` by non-closure sync; source `f1372a4c5496247f3507c99acd0b792891c8ee31` | Architecture/proof-of-fit review is next; keep E1–E10 Planned and do not create Stories or code before architecture approval. |

## Epics

| ID | Title | Status | Parent | Dependencies | Branch state |
|---|---|---|---|---|---|
| E1 | [Baseline, Requirements and SDD](epics/E1-baseline-requirements-sdd.md) | Planned | I1 | — | Not created |
| E2 | [Proof-of-Fit and Architecture Gates](epics/E2-proof-of-fit-architecture-gates.md) | Planned | I1 | E1 | Not created |
| E3 | [Rust Workspace and Contracts](epics/E3-rust-workspace-contracts.md) | Planned | I1 | E2 | Not created |
| E4 | [Deterministic Emulator Environment](epics/E4-deterministic-emulator-environment.md) | Planned | I1 | E3 | Not created |
| E5 | [Training and Evaluation Vertical Slice](epics/E5-training-evaluation.md) | Planned | I1 | E4 | Not created |
| E6 | [Progress, Checkpoints and Recovery](epics/E6-progress-checkpoints-recovery.md) | Planned | I1 | E4, E5 | Not created |
| E7 | [Desktop Operator Experience](epics/E7-desktop-operator-experience.md) | Planned | I1 | E3–E6 | Not created |
| E8 | [Scale and Storage](epics/E8-scale-and-storage.md) | Planned | I1 | E5, E6 | Not created |
| E9 | [Docker Runtime Packaging](epics/E9-docker-runtime-packaging.md) | Planned | I1 | E4–E8 | Not created |
| E10 | [Legacy Cutover and Retirement](epics/E10-legacy-cutover-retirement.md) | Planned | I1 | E1–E9 | Not created |

## Stories and next gate

No Story/Bug IDs or plans are allocated. The user approved the I1 baseline, PRD, migration strategy and proposed E1–E10 map. Architecture and proof-of-fit review is next; do not create Stories or implementation branches until that approval gate is resolved.

Next action is the [architecture/proof-of-fit phase](epics/E2-proof-of-fit-architecture-gates.md), which must present candidate evidence and tradeoffs for user review. The PM-approved package does not select technologies or approve architecture; no child branch is created.
