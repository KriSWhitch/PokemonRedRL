# Epic E6: Progress, Checkpoints and Recovery

**ID:** E6
**Parent Initiative:** [I1 — Rust Platform Migration](../initiatives/I1-rust-platform-migration.md)
**Status:** Planned; architecture gate required
**Branch:** `epic/e6-progress-checkpoints-recovery` (not created)

## Intent

Make progress evaluation, episode termination, durable training state and crash recovery trustworthy without exposing privileged environment information to policy.

## Success signal

Independently witnessed eligible achievements are applied once and completion terminates correctly; unsupported/stale/runtime-identity mismatch/reset/reconnect/retry paths cannot create progress. Compatible checkpoints restore declared model, optimizer, RNG, run and ledger identity; incompatible/corrupt versions fail safely.

## Boundaries

- Keep RAM-derived progress environment-side; prove actor and replay schemas exclude privileged fields.
- Design ledger/replay atomicity for selected storage and versioned experience format.
- Separate disabled-zero baselines from any qualified reward-enabled run.
- Do not infer completion from badge count, synthetic fixtures or unrelated save-state snapshots.
- Depends on E4 and E5.
