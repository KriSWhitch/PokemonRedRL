# Epic E10: Legacy Cutover and Retirement

**ID:** E10
**Parent Initiative:** [I1 — Rust Platform Migration](../initiatives/I1-rust-platform-migration.md)
**Status:** Planned; architecture gate required
**Branch:** `epic/e10-legacy-cutover-retirement` (not created)

## Intent

Move the default project path to the verified Rust system without losing user data, reproducibility, useful historical evidence or a safe rollback.

## Success signal

Every accepted product capability has Rust parity and migration evidence; ROM/save/checkpoint/model data is preserved or deliberately converted with independent verification; rollback is demonstrated; documentation and one-command setup are current; a reviewed decision explicitly authorizes retirement or retention of each legacy component.

## Boundaries

- Keep old C# projects at root until cutover gates pass.
- Do not require TorchSharp weight conversion unless a measured product need is accepted separately.
- Keep historical branch decisions and unqualified experiments available as clearly labeled evidence.
- Deleting or moving protected data requires separate explicit authorization; age or apparent duplication is not authorization.
- Depends on E1–E9.
