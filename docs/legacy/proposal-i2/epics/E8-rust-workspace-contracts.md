# Epic E8: Rust Workspace and Contracts

**ID:** E8
**Parent Initiative:** [I2 - Rust Platform Migration](../initiatives/I2-rust-platform-migration.md)
**Status:** Proposed; PM review required
**Branch:** `epic/e8-rust-workspace-contracts` (not created)

## Intent

Create a well-navigated, independently testable Rust foundation under `rust/` with clear crate/module ownership and versioned boundaries between operator UI, runtime worker, environment and policy.

## Success signal

The workspace builds and tests without depending on the legacy .NET solution; its README explains crates, run/data locations and build commands; contracts express observation/action/transition/progress/checkpoint/control identity and enforce the policy/environment data split.

## Boundaries

- Candidate boundaries include contracts, emulator adapter, environment, training, storage, runtime orchestration, desktop and CLI; architecture may combine or split them after proof-of-fit.
- Keep all C# projects at current root locations during migration.
- Include CI/build/lint/test setup and the codebase/navigation map when the workspace is actually created.
- Do not add runtime features, finalize framework choices or create source files in this PM stage.
- Depends on E7.
