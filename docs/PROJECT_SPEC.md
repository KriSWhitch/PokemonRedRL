# Project Spec

**Project:** PokemonRedRL
**Active planning context:** [I1 — Rust Platform Migration](initiatives/I1-rust-platform-migration.md)
**Status:** PM-approved baseline and migration strategy; architecture and implementation choices remain open.

## Product outcome

Build a reinforcement-learning system that can train from Pokémon Red screenshots and permitted own-action history and can plausibly learn to complete the game. Provide one cohesive desktop operator experience for configuring local game inputs, managing runs, viewing live frames and metrics, and inspecting checkpoints/recovery. Provide a repeatable Docker Compose headless runtime while keeping the desktop UI and long-running worker in separate failure/resource boundaries.

## Current repository baseline

The shipped code in the repository is the existing C#/.NET solution with mGBA/Lua/TCP integration, TorchSharp models/trainers, Redis-backed services and a Windows ControlPanel. These components remain at their current locations as the legacy implementation and comparison baseline until an explicit, verified cutover. No Rust workspace or Rust implementation exists.

The baseline is not proof of full-game learning. Historical progress, learning, replay, checkpoint and runtime evidence is catalogued in [CURRENT_STATE.md](CURRENT_STATE.md) and retained with its original records under [`legacy/`](legacy/README.md). Production progress reward/termination remains disabled where the legacy evidence leaves runtime qualification open.

## Architecture boundary

The desired system is only a product boundary at this stage, not an accepted component design:

```mermaid
flowchart LR
    UI["Host-native operator UI\nconfiguration, run control, frames, metrics"]
    Worker["Isolated emulator/trainer worker\nlifecycle, cancellation, health"]
    Env["Environment-side validation\nidentity, progress, recovery"]
    Policy["Trainable policy\nimages + permitted own-action history"]
    Store["Checkpoint/replay/storage\ncandidate backends"]
    UI <--> Worker
    Worker --> Env
    Env --> Policy
    Policy --> Worker
    Worker <--> Store
```

Exact process/API boundaries, crate structure, emulator, ML framework, UI framework, storage, concurrency model and deployment topology remain subject to proof-of-fit and architecture review. Keep the future implementation in a clean top-level `rust/` workspace after those gates; preserve current C# paths until cutover.

## Constraints and risks

- Keep RAM-derived progress, reward, event and completion facts out of policy inputs and model-accessible replay. Missing, stale, discontinuous or unsupported evidence must fail closed.
- Preserve ROM/save/model/checkpoint data and existing emulator sessions; never publish or package private game assets.
- Qualify exact emulator/runtime/read-map identity, reset/action/frame semantics, save/restore, multi-instance safety and no-render throughput.
- A worker stall or crash must not make the operator UI unresponsive or corrupt persistent training state.
- A runnable training loop or one optimizer update does not establish learning. Pre-register baselines, seeds, duration, metrics and success thresholds.
- Do not adopt Redis as the durable source of truth by inheritance; compare local storage with Redis under measured concurrency and recovery needs.
- License and provenance can block candidate use even when technical tests pass.

## Decision records

There are no active Rust architecture ADRs. The active ADR sequence starts at ADR-0001; prior ADRs, including accepted decisions for the earlier implementation, are historical evidence under [`legacy/adr/`](legacy/README.md). They do not approve or constrain a future Rust design unless the PM/architecture flow explicitly revalidates them. The active brainstorm sequence starts at BR-0001; previous artifacts remain under `legacy/_bmad-output/`.

## Active work authority

[`WORK_ITEMS.md`](WORK_ITEMS.md) owns the fresh active I1/E1–E10 generation, statuses and dependencies. The user approved the baseline, PRD, migration strategy and proposed Epic map; architecture/proof-of-fit review is next. The user-directed reset preserves old records under `docs/legacy/`; no Story IDs are allocated until the architecture gate permits decomposition.
