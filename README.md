# Pokémon Red Reinforcement Learning

This repository is being re-planned around a Rust migration. The intended product is a reinforcement-learning agent that learns from game images and its own action history, plus one cohesive operator experience and a repeatable headless runtime. The I1 baseline, PRD, migration strategy and proposed E1–E10 map are **PM-approved**; architecture and technology choices remain open, no Rust workspace exists, and the current Rust plan is not shipped behavior.

## Start here

- [Current state and preserved evidence](docs/CURRENT_STATE.md)
- [Product requirements](docs/PRD.md)
- [Migration plan and proof-of-fit research](docs/MIGRATION_PLAN.md)
- [I1 migration Initiative and E1–E10 map](docs/initiatives/I1-rust-platform-migration.md)
- [Active work registry](docs/WORK_ITEMS.md)
- [Project specification and risks](docs/PROJECT_SPEC.md)
- [Codebase map](docs/CODEBASE_MAP.md)
- [BMAD workflow](docs/BMAD-WORKFLOW.md)
- [Historical implementation and planning records](docs/legacy/README.md)

## Current implementation boundary

The checked-in application is the existing C#/.NET implementation under `src/`, with mGBA/Lua integration, TorchSharp training, Redis-backed services and a Windows ControlPanel. It is retained at its current paths as the **legacy implementation and comparison baseline** until a verified cutover. Its behavior and evidence are not claims about the proposed Rust target.

The user-directed Rust plan keeps any future implementation isolated in a top-level `rust/` Cargo workspace after the PM and architecture gates. Do not create that workspace, move source files, or migrate protected ROMs, saves, checkpoints or models during this planning stage.

## Product direction

The proposed system will train from screenshots and permitted own-action history. RAM and other privileged progress evidence remain environment-side and must fail closed when identity, lifecycle or transitions are unsupported. A host-native operator UI and long-lived emulator/trainer worker will have separate failure and resource boundaries. A simple Docker Compose entry point should run the headless worker without forcing a GUI into a container or bundling ROMs and saves.

Emulator, ML, UI and storage candidates remain unselected. Their status and measurable acceptance gates are documented in the [migration plan](docs/MIGRATION_PLAN.md); public claims and benchmarks are not project qualification.

## Development workflow

Use `/start-flow` for active work and see [docs/BMAD-WORKFLOW.md](docs/BMAD-WORKFLOW.md) for repository-specific phases and validation. The active work-item generation starts at I1/E1; no Story IDs have been allocated. Prior generations remain historical under `docs/legacy/` and do not define current status or consume active I/E/S IDs.
