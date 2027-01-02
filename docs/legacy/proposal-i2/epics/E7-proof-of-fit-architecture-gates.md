# Epic E7: Proof-of-Fit and Architecture Gates

**ID:** E7
**Parent Initiative:** [I2 - Rust Platform Migration](../initiatives/I2-rust-platform-migration.md)
**Status:** Proposed; PM review required
**Branch:** `epic/e7-proof-of-fit-architecture-gates` (not created)

## Intent

Choose emulator, training, desktop, storage and process-boundary technologies from reproducible evidence rather than inherited decisions or repository popularity.

## Success signal

Every selected candidate has an exact source revision, license/provenance review, reproducible setup and measured Pokémon Red/use-case results. A reviewed architecture record compares alternatives, records rejected candidates and closes the required open questions before implementation.

## Boundaries

- Emulator tests include ROM compatibility, deterministic frame/action stepping, reset/restore, side-channel isolation, multi-instance behavior and no-render throughput.
- Training tests demonstrate a real image-based optimizer update, correctness, checkpointing and target-device behavior.
- UI tests exercise the actual operator flow, accessibility, responsiveness, async control and worker failure containment.
- Storage tests compare local and Redis paths against measured single/multi-worker needs.
- Do not approve Ramiel, x0cero/gameboy, retroflux-gb, Burn, Candle, egui, Iced, Tauri or Redis solely from public README/docs claims.
- Depends on E6; E8 depends on reviewed architecture outputs.
