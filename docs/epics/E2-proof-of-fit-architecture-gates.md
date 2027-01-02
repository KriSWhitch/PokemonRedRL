# Epic E2: Proof-of-Fit and Architecture Gates

**ID:** E2
**Parent Initiative:** [I1 — Rust Platform Migration](../initiatives/I1-rust-platform-migration.md)
**Status:** Planned
**Branch:** `epic/e2-proof-of-fit-architecture-gates` (not created)

## Intent

Choose emulator, training, desktop, storage and process-boundary technologies from reproducible evidence rather than inherited choices or repository popularity.

## Success signal

Every selected candidate has an exact source revision, license/provenance review, reproducible setup and measured Pokémon Red/use-case results. Reviewed architecture records compare alternatives, document rejected choices and close required questions before implementation.

## Boundaries

- Emulator tests cover compatibility, deterministic frame/action stepping, reset/restore, side-channel isolation, multi-instance behavior and no-render throughput.
- Training tests demonstrate a real image-based optimizer update, correctness, checkpointing and target-device behavior.
- UI tests exercise operator flows, accessibility, responsiveness, asynchronous control and worker-failure containment.
- Storage tests compare local and Redis paths against measured single/multi-worker requirements.
- Do not accept Ramiel, x0cero/gameboy, retroflux-gb, Burn, Candle, egui, Iced, Tauri or Redis solely from public claims.
- Depends on E1; E3 depends on the reviewed architecture gate.
