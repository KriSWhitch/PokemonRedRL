# Epic E10: Training and Evaluation Vertical Slice

**ID:** E10
**Parent Initiative:** [I2 - Rust Platform Migration](../initiatives/I2-rust-platform-migration.md)
**Status:** Proposed; PM review required
**Branch:** `epic/e10-training-evaluation` (not created)

## Intent

Show that the migrated system updates a trainable policy from real emulator-produced visual transitions and evaluate learning with reproducible measurements.

## Success signal

A declared CPU/GPU setup completes a real optimizer update from the selected environment; tests verify gradient/update, action/data isolation and deterministic evaluation; a pre-registered multi-seed/checkpoint run reports progress against a fixed baseline with exact software, configuration and resource metadata.

## Boundaries

- Use the present Double DQN implementation as a comparator, not as an automatic Rust architecture choice.
- Choose and implement the minimal algorithm needed to prove learning; avoid algorithm breadth before baseline results.
- Separate training from evaluation and keep privileged RAM/reward metadata unavailable to the policy.
- Define run duration, repetitions, baselines and success thresholds before scored evaluation.
- Depends on E9.
