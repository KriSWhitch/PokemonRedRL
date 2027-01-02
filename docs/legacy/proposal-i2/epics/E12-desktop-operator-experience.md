# Epic E12: Desktop Operator Experience

**ID:** E12
**Parent Initiative:** [I2 - Rust Platform Migration](../initiatives/I2-rust-platform-migration.md)
**Status:** Proposed; PM review required
**Branch:** `epic/e12-desktop-operator-experience` (not created)

## Intent

Give researchers one clear desktop place to configure the run, operate the worker and understand live game/training/recovery state.

## Success signal

On the supported host, an operator can select a private ROM and optional State/scripts, validate the configuration, start/stop/reconnect, view a live game frame and run metrics, inspect checkpoint/recovery state, and see actionable failures. The UI stays responsive when the worker stalls/crashes and does not own worker resources.

## Boundaries

- Target a polished native Rust desktop experience; egui, Iced and Tauri remain candidates until the UX/proof-of-fit gate.
- Treat accessibility, keyboard operation, readable status/error states, layout and larger worker counts as acceptance criteria.
- Keep file selection and source-path display safe; never transmit or bundle protected assets unnecessarily.
- Depends on E8-E11.
