# Project Overview

## Product intent

PokemonRedRL is being re-planned as a researcher-facing reinforcement-learning platform for Pokémon Red. The desired result is an agent that trains from screenshots and permitted own-action history and can plausibly learn to complete the game, supported by reproducible evaluation rather than a runnable loop alone.

The operator should have one cohesive desktop experience for local ROM/optional State/script configuration, training control, live visual progress, metrics, checkpoints and recovery. The operator UI and long-lived emulator/trainer worker must remain distinct failure and resource boundaries. A one-command Docker Compose path should launch headless runtime services without embedding a GUI or private game files in containers.

## Current implementation

The repository currently contains the C#/.NET, TorchSharp, mGBA/Lua/TCP, Redis and Windows ControlPanel implementation. It remains at its existing root paths as the legacy implementation and measured comparison baseline until a verified cutover. Its current paths, saved data and unresolved qualification gates are documented in the [current state](CURRENT_STATE.md) and [codebase map](CODEBASE_MAP.md).

Historical implementation decisions are evidence, not mandatory Rust architecture. The previous planning generation, accepted/superseded ADRs, stories and specs are preserved in [`docs/legacy/`](legacy/README.md). Their old statuses do not alter the active [I1 registry](WORK_ITEMS.md).

## Migration principles

- Migrate through small vertical slices: qualify an emulator action/frame contract, then prove a real policy update and reproducible evaluation before expanding scope.
- Separate policy observations from environment-side facts. Unknown or stale progress evidence fails closed.
- Keep user-owned ROMs, saves, checkpoints and models protected; do not package or mutate source inputs.
- Choose emulator, ML, desktop and storage technologies from exact-license and workload evidence, not familiarity or headline benchmark claims.
- Keep the operator responsive through worker isolation and explicit lifecycle, cancellation and recovery contracts.
- Build a navigable Rust workspace only after PM and architecture gates. Do not create `rust/` during this draft stage.

## Current planning boundary

The active [I1 Initiative](initiatives/I1-rust-platform-migration.md), [PRD](PRD.md) and [migration plan](MIGRATION_PLAN.md) are PM-approved; architecture/proof-of-fit review is next. No architecture, crate graph, emulator, ML framework, UI framework, or storage source of truth has been accepted. No Stories or Rust source have been created.
