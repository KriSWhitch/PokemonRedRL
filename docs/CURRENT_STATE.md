# Current State

**Evidence baseline:** `development` at `7f4d35835ae869eacd9569867de2405d83bea88a`
**Planning status:** The user approved the I1 baseline, PRD, migration strategy and proposed E1–E10 map. Architecture and technology choices are not approved; architecture/proof-of-fit review is next.

This document separates the checked-in implementation and historical evidence from the proposed Rust target. [`WORK_ITEMS.md`](WORK_ITEMS.md) is authoritative for active hierarchy and status. The previous planning generation and its source records remain under [`legacy/`](legacy/README.md).

## Repository baseline

- The repository currently contains the C#/.NET application, Windows ControlPanel, mGBA/Lua bridge, TorchSharp training paths, Redis-backed replay/services, Docker files, and one .NET test project. These are the legacy implementation and comparison baseline; keep their source paths unchanged during planning.
- No top-level `rust/` workspace or Rust implementation exists. The planned Rust architecture is not shipped behavior.
- The long-term product goal is visual policy learning from screenshots and permitted own-action history, with progress evidence kept environment-side. The agent should plausibly learn to complete Pokémon Red, supported by reproducible evaluation rather than a runnable loop alone.
- The operator outcome combines local ROM/optional State/script configuration, run control, live visual progress, metrics, checkpoints and recovery. A host-native UI and long-lived emulator/trainer worker must remain separate failure and resource boundaries.
- The intended headless runtime should be repeatable through Docker Compose without packaging ROMs/saves or requiring a GUI/display stack in the worker container. The existing Compose stack is legacy behavior, not proof that this Rust target exists.

## Preserved implementation and qualification evidence

Historical work records, source links and review details are preserved in [`legacy/WORK_ITEMS.md`](legacy/WORK_ITEMS.md), [`legacy/initiatives/`](legacy/initiatives/), [`legacy/epics/`](legacy/epics/) and [`legacy/stories/`](legacy/stories/). The prior integrated baseline includes:

| Area | Evidence and current boundary |
|---|---|
| S16 headless emulator evaluation | Integrated through E3/I1 into `development`; the bounded emulator overlay is not a complete training runtime or distribution approval. |
| S23 managed emulator sessions | Integrated through E3/I1; runtime licensing, provenance and session qualifications remain bounded by its review. |
| S24 embedded views | The inspected branch was an E3 synchronization alias, not an S24 implementation. S24 was not completed. |
| S29 runtime progress qualification | Preserved as incomplete WIP. Its focused run reported 108 passed, 0 failed and 22 skipped (15 Redis-dependent, 7 native-host-dependent). Production rewards and termination remain disabled; CAP-1–CAP-5 remain open. |
| S31 sustained capacity | The inspected branch was an E5 alias, not sustained qualification implementation. Ten-agent capacity remains unverified. |
| Existing training | DQN/TorchSharp and Redis measurements are comparators, not binding Rust choices or evidence of full-game learning. Existing checkpoint and replay behavior does not qualify every migration/recovery case. |

The S29 checkpoint did not use Redis, a ROM/save, or an existing emulator session; skipped checks remain unverified. The prior details and limitations are retained in the [legacy S29 spec](legacy/_bmad-output/spec-S29-runtime-evidence-progress-qualification/spec-S29-runtime-evidence-progress-qualification.md) and [legacy work registry](legacy/WORK_ITEMS.md).

## Planning gate

The active [I1 Initiative](initiatives/I1-rust-platform-migration.md), [PRD](PRD.md), and [migration plan](MIGRATION_PLAN.md) are proposed outcomes, not approved architecture. PM review precedes architecture work; technology selection requires measurable proof-of-fit; Stories, code and `rust/` workspace creation remain gated.
