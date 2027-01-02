# Epic E1: Baseline, Requirements and SDD

**ID:** E1
**Parent Initiative:** [I1 — Rust Platform Migration](../initiatives/I1-rust-platform-migration.md)
**Status:** Planned
**Branch:** `epic/e1-baseline-requirements-sdd` (not created)

## Intent

Establish an evidence-backed product baseline and spec-driven verification contract for migration work. Preserve measured results and historical status while separating facts, accepted product constraints, candidate decisions and unresolved evidence.

## Success signal

Every load-bearing current-state fact links to a repository artifact, commit or public source; every PRD capability has an observable test/evaluation method; workload and acceptance thresholds are recorded before scored runs. A repository-wide Markdown link check validates both active and legacy documents.

## Boundaries

- Include implementation inventory, integrated S16/S23 and incomplete S29 evidence, S24/S31 status reconciliation, test-evidence catalog, risk register and migration vocabulary.
- Preserve known limits, including policy input as pixels plus permitted own-action history and environment-side RAM separation.
- Do not implement Rust, complete historical S24/S29/S31, close prior work, or treat an unreviewed branch as accepted.
- No dependencies; E2 consumes the reconciled baseline.
