# Rust Migration Baseline

**Evidence date:** 2027-01-02
**Development baseline inspected:** `7f4d35835ae869eacd9569867de2405d83bea88a`
**Disposition:** PM evidence snapshot; branch preservation is not acceptance, and this document does not approve a Rust architecture.

This page describes the current `development` baseline after the user-directed E3/E5 synchronization. The work-item registry remains authoritative for hierarchy, status, dependencies and branch state; a merged preservation checkpoint does not complete its work item.

## Current development baseline

- The repository is a .NET 10 application using TorchSharp, Lua/TCP emulator integration, a Windows ControlPanel and Redis-backed training/replay services. The [codebase map](CODEBASE_MAP.md) and [project spec](PROJECT_SPEC.md) describe the implementation.
- The product goal remains a visual-and-own-action-history learner that can plausibly learn Pokémon Red through separately verified game completion. RAM-derived information is environment-side only; it must not enter policy observations.
- The existing DQN, Redis, mGBA, capture and checkpoint implementation is a comparison baseline and source of measured lessons, not a binding Rust design. No trained-weight port or old C# API compatibility is required by this draft.
- Production progress rewards and termination remain disabled. Candidate evidence and offline fixtures do not qualify runtime identity, real transitions or full-game completion.
- S31 ten-agent capacity, sustained native-memory behavior and partial-observability comparison remain unqualified. Existing finite Redis and CPU measurements are pilot evidence only.
- Root-level C# projects, ROM/save assets and model backups remain in place. This PM draft creates neither a Rust workspace nor Rust implementation.

## Preserved work now in development

These published changes were integrated through their recorded BMAD hierarchy. Integration preserves source and decisions; it does not change unfinished work into accepted or completed work.

| Work | Integration evidence | Current status and boundary |
|---|---|---|
| E3 / S16 / S23 | E3 source tip [`ed62cfc`](https://github.com/KriSWhitch/PokemonRedRL/commit/ed62cfc03adefd5b529531a83df63b3e0e0489fc) was merged into I1 by `95cde2c`; the I1 tip `5b2c6af` was integrated into development by `7f4d358`. | S16 and S23 remain Done; E3 remains open/Planned. S23 review notes retain licensing, provenance and runtime-trust limits. |
| S24 embedded emulator views | Inspected alias `kriswhitch-story-s24-embedded-emulator-views` contains E3/S23 synchronization ancestry, not an S24 implementation. | S24 remains Planned/not created; no feature is inferred from the branch name. |
| E5 / S29 | Published S29 checkpoint [`56f2af9`](https://github.com/KriSWhitch/PokemonRedRL/commit/56f2af970fcc8b48625288d92113bbd4f6b38593) was preserved in E5 by `9896b9f`, synchronized into I1 by `7942b60`, and included in development at `7f4d358`. | E5 remains In Progress/open. S29 remains In Progress and incomplete; all CAP-1–CAP-5 gates remain open. |
| S31 sustained capacity | Inspected alias `kriswhitch-s31-sustained-native-memory-replay` points only to E5 activation commit `6a53b6f`; it contains no S31 implementation. | S31 remains Planned/not created. Ten-agent sustained capacity remains unverified. |
| I1 | Published Initiative integration tip `5b2c6af` is contained in development at `7f4d358`. | I1 remains In Progress; this synchronization does not archive or close it. |

The user explicitly directed preservation of unfinished branch work in development. The S29 WIP integration is an exception to S34's original CAP-3 non-goal; it is not an acceptance review, qualification or completion claim. The primary checkout and its pre-existing save data were not used for this integration.

## S29 checkpoint qualification boundary

The checkpoint records a focused managed test run of **108 passed, 0 failed, 22 skipped**. Fifteen Redis-dependent and seven native-host-dependent cases were skipped, leaving candidate Redis atomicity, response-loss reconciliation and native-host behavior unverified. The run used no Redis, emulator, ROM, save or existing session. The skills synchronization check passed all 17 prompt/skill pairs; three NU1902 MessagePack advisories remain.

All five approved S29 capabilities remain open. The experimental producer refuses eligible capture, production admission remains disabled, the v1 action acknowledgment does not prove action settlement, the visual learner accepts only disabled-zero/nonterminal experience, and independently witnessed badge, starter, post-credits transitions and recovery evidence remain unavailable. The merge preserves these limits; it does not qualify production behavior.

## Migration planning disposition

The proposed [I2 Initiative](initiatives/I2-rust-platform-migration.md), [PRD](PRD.md) and [migration plan](MIGRATION_PLAN.md) use this reconciled baseline to preserve useful evidence while reopening implementation choices. Emulator, ML, GUI and storage technologies remain research candidates only. PM review is required before architecture approval, Story creation or Rust code.
