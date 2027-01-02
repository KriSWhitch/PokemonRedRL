# Epic E5: Training and Evaluation Vertical Slice

**ID:** E5
**Parent Initiative:** [I1 — Rust Platform Migration](../initiatives/I1-rust-platform-migration.md)
**Status:** Planned; architecture gate required
**Branch:** `epic/e5-training-evaluation` (not created)

## Intent

Show that the migrated system updates a trainable policy from real emulator-produced visual transitions and evaluate learning with reproducible measurements.

## Success signal

A declared CPU/GPU setup completes a real optimizer update from the selected environment; tests verify gradient/update correctness, action/data isolation and deterministic evaluation; a pre-registered run reports progress against a fixed baseline with exact software, configuration and resource metadata.

## Boundaries

- Use the present DQN implementation as a comparator, not an automatic Rust architecture choice.
- Choose and implement the minimum algorithm needed to prove learning; avoid algorithm breadth before baseline results.
- Separate training from evaluation and keep privileged RAM/reward metadata unavailable to policy.
- Define duration, repetitions, baselines and success thresholds before scored evaluation.
- Depends on E4.
