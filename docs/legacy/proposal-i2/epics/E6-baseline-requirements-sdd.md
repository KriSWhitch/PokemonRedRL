# Epic E6: Baseline, Requirements and SDD

**ID:** E6
**Parent Initiative:** [I2 - Rust Platform Migration](../initiatives/I2-rust-platform-migration.md)
**Status:** Proposed; PM review required
**Branch:** `epic/e6-baseline-requirements-sdd` (not created)

## Intent

Give migration work a current, evidence-backed product baseline and a spec-driven development (SDD) verification contract. Preserve existing results and status history while separating measured facts, accepted constraints, candidate decisions and unresolved evidence.

## Success signal

The current-state ledger links every load-bearing fact to a repository artifact, commit or public source; the PRD's capabilities each have an observable test/evaluation method; baseline workload and acceptance thresholds are recorded before scored runs. A clean documentation/link check finds no stale migration-plan targets.

## Boundaries

- Include legacy behavior inventory, current S23/S29/S31 branch-state reconciliation, test-evidence catalog, risk register and migration vocabulary.
- Retain prior measurement limitations and user-approved visual-policy/RAM boundary as evidence and constraints.
- Do not implement Rust, close I1/E3/E5, complete S24/S29/S31, or treat an unreviewed branch as accepted.
- Depends on none; E7 consumes the verified baseline.
