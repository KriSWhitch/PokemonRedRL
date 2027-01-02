# Epic E7: Desktop Operator Experience

**ID:** E7
**Parent Initiative:** [I1 — Rust Platform Migration](../initiatives/I1-rust-platform-migration.md)
**Status:** Planned; architecture gate required
**Branch:** `epic/e7-desktop-operator-experience` (not created)

## Intent

Give researchers one clear desktop place to configure runs, operate the worker and understand live game, training and recovery state.

## Success signal

On the supported host, an operator can select a private ROM and optional State/scripts, validate configuration, start/stop/reconnect, view a live game frame and run metrics, inspect checkpoint/recovery state, and see actionable failures. The UI stays responsive when the worker stalls or crashes and does not own worker resources.

## Boundaries

- Target a polished native Rust desktop experience; egui, Iced and Tauri remain candidates until proof-of-fit.
- Treat accessibility, keyboard operation, readable errors, layout and larger worker counts as acceptance criteria.
- Keep file selection and source-path display safe; do not transmit or bundle protected assets unnecessarily.
- Depends on E3–E6.
