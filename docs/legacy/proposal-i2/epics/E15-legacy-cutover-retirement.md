# Epic E15: Legacy Cutover and Retirement

**ID:** E15
**Parent Initiative:** [I2 - Rust Platform Migration](../initiatives/I2-rust-platform-migration.md)
**Status:** Proposed; PM review required
**Branch:** `epic/e15-legacy-cutover-retirement` (not created)

## Intent

Move the default project path to the verified Rust system without losing user data, reproducibility, useful historical evidence or a safe rollback.

## Success signal

Every accepted product capability has Rust parity and migration evidence; existing ROM/save/checkpoint/model data is preserved or deliberately converted with independent verification; rollback is demonstrated; documentation and one-command setup are current; a reviewed decision explicitly authorizes retirement or retention of each legacy component.

## Boundaries

- Keep old C# projects at root until cutover gates pass.
- Do not require TorchSharp weight conversion unless a measured product need is accepted separately.
- Keep historical branch decisions and unqualified experiments available as clearly labeled evidence.
- Deleting or moving protected data requires separate explicit authorization; no cleanup based solely on age or duplicate-looking branches.
- Depends on E6-E14.
