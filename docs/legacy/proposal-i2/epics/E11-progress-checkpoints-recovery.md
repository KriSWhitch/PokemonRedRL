# Epic E11: Progress, Checkpoints and Recovery

**ID:** E11
**Parent Initiative:** [I2 - Rust Platform Migration](../initiatives/I2-rust-platform-migration.md)
**Status:** Proposed; PM review required
**Branch:** `epic/e11-progress-checkpoints-recovery` (not created)

## Intent

Make progress evaluation, episode termination, durable training state and crash recovery trustworthy without exposing privileged environment information to policy.

## Success signal

Independently witnessed eligible achievements pay once and completion terminates correctly; unsupported/stale/runtime-identity mismatch/reset/reconnect/retry paths cannot create progress. Compatible checkpoints restore declared model, optimizer, RNG, run and ledger identity; incompatible/corrupt versions fail safely.

## Boundaries

- Keep RAM-derived progress environment-side; prove actor and replay schemas exclude privileged fields.
- Design ledger/replay atomicity for the selected storage and versioned experience format.
- Separate disable-zero baselines from any qualified reward-enabled run.
- Do not infer completion from badge count, synthetic fixtures or unrelated save-state snapshots.
- Depends on E9 and E10.
