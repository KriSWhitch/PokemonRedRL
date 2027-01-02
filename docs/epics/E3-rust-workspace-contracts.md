# Epic E3: Rust Workspace and Contracts

**ID:** E3
**Parent Initiative:** [I1 — Rust Platform Migration](../initiatives/I1-rust-platform-migration.md)
**Status:** Planned; architecture gate required
**Branch:** `epic/e3-rust-workspace-contracts` (not created)

## Intent

After architecture approval, create a navigable, independently testable Rust foundation under `rust/`, with clear crate/module ownership and versioned boundaries between operator UI, runtime worker, environment and policy.

## Success signal

The workspace builds and tests without depending on the legacy .NET solution; its README explains crates, run/data locations and commands; typed contracts express observation, action, transition, progress, checkpoint and control identity while preserving the policy/environment data split.

## Boundaries

- Candidate areas include contracts, emulator adapter, environment, training, storage, runtime orchestration, desktop and CLI; architecture may combine or split them after proof-of-fit.
- Keep all C# projects at current root paths during migration.
- Include build/lint/test setup and the codebase/navigation map when the workspace is actually created.
- Do not add runtime features, finalize framework choices, or create source files before the architecture gate.
- Depends on E2.
