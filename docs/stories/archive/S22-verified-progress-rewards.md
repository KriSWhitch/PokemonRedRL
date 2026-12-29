# Verified Progress Rewards

**Status:** Done
**ID:** S22
**Depth:** Standard
**Flow:** Full
**Initiative:** I1 — Computer-Vision + RL Overhaul
**Parent Epic:** E2 — RL Training and Models
**Parent Branch:** `epic/e2-rl-training-and-models`
**Branch:** `story/s22-verified-progress-rewards`
**Created:** 2026-12-28

## Why (Motivation)

The approved learner needs sparse, environment-side rewards for verified Pokémon Red progress, distinct badge, story-milestone, and completion reporting, and one-time accounting across recovery. S10 closed only reduced contract checks: its runtime/lifecycle eligibility and actual badge, story, and post-credits transitions remain unqualified. S22 must therefore establish a fail-closed reward contract without admitting current candidate evidence or claiming live gameplay verification.

## What (Specification)

### Capabilities

| ID | Intent (WHAT) | Success Signal (how to verify) |
|---|---|---|
| CAP-1 | Produce versioned progress rewards only from evidence admitted by an explicitly qualified source. | Tests prove unsupported, unavailable, stale, discontinuous, malformed, unqualified, candidate-only, and legacy `GameState` evidence yields zero progress reward and cannot signal completion. Unversioned legacy replay entries are rejected from startup and periodic training batches. The current S10 producer remains refused. |
| CAP-2 | Pay each selected achievement at most once per logical playthrough, with pre-existing progress unpaid. | Tests cover initial baselines, repeated evidence, reconnect/reload, recovery, and compatible/incompatible resume; no case creates an extra payout or a new playthrough by guessing. |
| CAP-3 | Report eight badge identities, selected story milestones, completion, and reward totals as distinct environment outputs. | Tests decode all eight identities and evaluate completion independently of badge count; outputs do not conflate milestones, completion, optional novelty, or training loss. |
| CAP-4 | Keep progress evidence and ledger data outside policy inputs and model-accessible replay observations. | Data-flow review and tests show RAM facts, event identifiers, ledger state, and reward components are not added to actor inputs or replay observations. |

### Proposed reward contract — requires plan approval

- Catalog version: `pokemon-red-progress-v1`, pinned to the S10-selected Pokémon Red ROM SHA-256 `5ca7ba01642a3b27b0cc0b5349b52792795b62d3ed977e98a09390659af96b7b` and read-map `pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1`.
- Rewarded achievements: each of the eight separately decoded badges, `EVENT_GOT_STARTER`, and the separately verified `POST_CREDITS_RETURN` completion predicate. The latter two are catalog selections only; the S10 candidate facts are not eligible evidence.
- Proposed weight: `1.0` for each of the ten distinct achievements; maximum total progress reward is `10.0` per logical playthrough. No negative failure terms. Initial observations of existing achievements pay `0`.
- Pokedex, champion-rival, Hall of Fame count, levels, money, ordinary battles, and optional novelty remain metrics or excluded inputs; they do not earn rewards in this version.

### Constraints

- Current `ProgressEvidenceResult`, including `Available`, is not proof of runtime/lifecycle eligibility or a real game transition. Do not connect it directly to rewards or episode completion until the required S10 qualification gates pass.
- Disable the existing `GameState`/location-derived reward path while no qualified source exists. Map changes, badge counts, money, party levels, and battle flags must not affect progress rewards or episode completion.
- Replay entries without an explicit, recognized reward-contract version have unknown provenance and must not reach learner batches. Do not manually inspect, delete, rewrite, or migrate existing Redis entries; normal repository sampling may decode the version field solely to exclude unknown records before training.
- A test-created qualified fixture can verify reward arithmetic and ledger behavior only; it is not evidence that a ROM, runtime, badge transition, starter event, or completion predicate is qualified.
- Keep RAM evidence environment-side. Do not add it, achievement IDs, or progress-ledger state to actor inputs or model-accessible replay.
- Do not reuse legacy reward formulas, guessed RAM values, FireRed evidence, or S10 endpoint samples.
- Reward/ledger persistence and logical-playthrough identity must fail closed on loss or incompatibility; resolve ownership and atomicity in the architecture phase before implementation.

### Non-goals

- Qualifying or repairing the S10 producer, runtime lifecycle, or actual game transitions.
- Enabling any new reward or termination use before those qualification gates pass; legacy `GameState`-derived rewards remain disabled until a qualified source is available.
- Migrating or deleting existing replay data to label or remove unversioned reward records.
- Reworking the learner or replay architecture (S11), checkpoint persistence (S13), or optional novelty (S12).
- Rewarding levels, money, ordinary battles, Pokedex, or champion-rival candidates in catalog v1.

### Success Signal

Offline tests establish the versioned catalog, per-achievement one-time accounting, unpaid initial baseline, bounded total reward, completion independence from badge count, and zero reward/termination effect for every unqualified or unsupported outcome. A production integration and live success signal remain explicitly blocked until runtime/lifecycle eligibility and real transitions are independently qualified; no synthetic test is reported as that evidence.

## How (Implementation Plan)

### Architecture Notes

The existing `IProgressEvidenceClient` and `EnvironmentProgressEvidenceConsumer` expose S10 transport/schema outcomes, not an eligibility attestation. [ADR-0009](../../adr/ADR-0009-atomic-progress-reward-commits.md) records the accepted separate qualification boundary, disabled legacy rewards, reward-version replay filter, stable playthrough ID, and single-command Redis ledger/experience commit. Production rewards and progress-based termination remain disabled until the S10 gates pass.

### Steps

- [x] 1. Define the versioned ROM/read-map/reward catalog and badge/story/completion identities.
  - **Files:** `src/PokemonRedRL.Models/Experience/RewardContractVersion.cs`, `ProgressRewardEvaluator.cs`, `ProgressRewardCommit.cs`
  - **What:** Preserve raw S10 facts as candidates; define explicit qualification and reward contracts without treating transport validity as semantic eligibility.
  - **Verify:** Contract tests reject unsupported identity/version combinations and establish that badge count alone is not completion.
- [x] 2. Disable unqualified legacy rewards and replay, then implement bounded reward evaluation and one-time ledger behavior behind the qualified-evidence boundary.
  - **Files:** `src/PokemonRedRL.Core/Services/RewardCalculatorService.cs`, `src/PokemonRedRL.Agent/ExplorationAgent.cs`, `src/PokemonRedRL.Models/Experience/TrainingExperiencePolicy.cs`, `src/PokemonRedRL.Models/ReinforcementLearning/DQNTrainer.cs`, `src/PokemonRedRL.Models/Services/RedisExperienceRepository.cs`, `src/PokemonRedRL.Models/Services/RedisMaintenanceService.cs`
  - **What:** First ensure map/location changes, badge counts, money, party levels, and battle flags from the legacy `GameState` path cannot affect reward or episode completion while no source is qualified. Add an explicit reward-provenance/version gate so unversioned legacy replay entries are excluded from both initial and periodic learner batches; preserve the persisted entries unchanged. Implement the approved catalog weights, unpaid initial baseline, one-award-per-achievement semantics, and safe recovery/resume behavior behind the qualified boundary. Do not wire unqualified S10 candidates into reward or `done`.
  - **Verify:** Regression tests vary each legacy `GameState` signal and prove it cannot affect reward or completion. Tests prove unversioned replay entries cannot reach either learner sampling path. Deterministic tests cover each achievement, duplicates, initial progress, recovery, reload, and incompatible resume; unsupported evidence cannot produce reward or completion.
- [x] 3. Add regression coverage for learner isolation and finite reward bounds.
  - **Files:** `src/PokemonRedRL.Vision.Tests/ProgressRewardSafetyTests.cs`, `ProgressRewardCommitTests.cs`
  - **What:** Use clearly synthetic fixtures for offline contract tests and verify no RAM facts or ledger fields reach actor/replay data.
  - **Verify:** Focused test suite passes; fixtures are documented as logic tests, not live evidence.
- [x] 4. Reassess production enablement against the S10 qualification gates.
  - **Files:** `docs/stories/archive/S22-verified-progress-rewards.md`
  - **What:** Enable no production reward/termination path unless runtime/lifecycle eligibility and actual badge, starter, and post-credits-return transitions have independently passed the applicable gates. Do not reopen or alter S10's reduced-scope closure.
  - **Verify:** If those gates remain open, record the exact limitation here and leave production integration disabled; do not claim S22's full end-to-end acceptance or change S10's status.

### Dependencies

- New packages or external dependencies: none planned.
- Data-store, persistence, or protocol changes: ledger storage and atomicity are an architecture decision; no S10 wire change is presumed.
- Configuration, deployment, or migration changes: reward catalog versioning and S13 ledger-identity compatibility require architecture review.

## Risks & Edge Cases

| Risk | Likelihood | Mitigation |
|---|---|---|
| `Available` or a candidate field is mistaken for qualified evidence. | High | Keep awardable transitions behind an explicit eligibility boundary; test every S10 refusal and unqualified path as zero reward and not done. |
| The legacy `GameState` reward path trains on unqualified location, badge, money, level, or battle signals. | High | Disable these signals while no qualified source exists; add regression tests proving they cannot affect reward or completion. |
| Persisted replay contains unversioned rewards from the legacy calculator. | High | Exclude unknown-provenance entries from startup and periodic training batches without modifying stored data; test both paths. |
| Restart or reload clears the ledger and pays the same achievement again. | High | Verify the accepted stable playthrough identity and atomic commit/recovery behavior; reject ambiguous recovery. |
| Synthetic tests are misrepresented as real game-transition proof. | Medium | Label fixtures as synthetic logic tests and retain production eligibility as a separate, closed gate. |
| Proposed unit weights or catalog selections do not support useful learning. | Medium | Require user approval for exact values and measure learning only in the later S11 training/evaluation work. |

## Verification

| Requirement / invariant | Risk | Scenario and oracle | Evidence, boundary, and setup |
|---|---|---|---|
| CAP-1; S10 remains candidate-only until independently qualified | High | Exercise valid transport, `Available`, candidate facts, refusals, stale/discontinuous results, and unsupported identities through the reward boundary. Every unqualified outcome has `Reward = 0` and `Done = false`; production DI has no award-capable source. | Deterministic xUnit tests with synthetic clients and DI inspection; no emulator or live S10 claim. |
| Legacy reward and replay provenance invariants | High | Vary map/location, badges, money, levels, and battle flags; none changes reward or completion. Deserialize pre-version replay as `Unknown` and prove it is absent from both startup and periodic trainer batches while stored payloads remain unchanged. | xUnit regression tests with test doubles around each sampling path and legacy serialization fixtures; never inspect or modify shared replay data. |
| CAP-2; unpaid baseline and one award per playthrough | High | Existing achievements at baseline pay zero; a later newly qualified achievement is credited once across duplicate evidence, reload, and compatible resume. Missing or incompatible identity fails closed. | Pure evaluator tests plus persistence tests using an explicit synthetic playthrough ID. |
| ADR-0009 atomic ledger/experience commit | High | Invalid inputs, key type, metadata, reward version, or stale ledger version cause no mutation. A successful commit exposes the next ledger snapshot and complete versioned experience together via one multi-field `HSET`. | Redis integration tests against a disposable isolated instance/keyspace with unique test keys; assert both resulting fields and absence of partial state. Never target the user's training database. |
| ADR-0009 concurrency and uncertain-outcome recovery | High | Concurrent claims from one ledger version cannot both commit stale state; retry uses the same deterministic commit ID; a ledger/commit mismatch or unreconcilable result blocks further commits without retrying under a new ID. | Isolated Redis integration tests prove stale-write conflict, duplicate retry, restart/reload, and a simulated lost response after the real Redis commit; recovery reads the same commit record and verifies one ledger advancement. Tests clean up only the unique key prefix. |
| CAP-3; catalog identity, reward bounds, and completion independence | Medium | Each of eight badges, starter, and completion remain distinct; the first observation is unpaid; the total cannot exceed `10.0`; badge count alone never sets completion. | Table-driven xUnit tests over synthetic qualified fixtures; fixtures prove arithmetic only, not ROM or transition qualification. |
| CAP-4; actor/replay information boundary | High | Evidence facts, achievement IDs, and ledger state are not serialized into actor inputs or model-accessible replay observations. | Contract/serialization tests and focused data-flow review of preprocessing and experience construction; use synthetic records only. |
| S10 production qualification gate | High | Confirm production reward/termination remains disabled while runtime/lifecycle and real badge, starter, and post-credits-return transitions are unqualified. | Manual evidence review against S10's independently completed gates; no test fixture, transport success, or `Available` result can satisfy this gate. Residual risk is intentionally accepted by leaving production disabled. |

Automated tests use the existing `PokemonRedRL.Vision.Tests` xUnit project. Redis integration tests require a disposable isolated Redis instance, `S22_TEST_REDIS_PORT`, and a unique `RedisConfig.KeyPrefix`; if that prerequisite is unavailable, those tests remain unverified and the production feature stays disabled. Run the focused test project and `dotnet build src/PokemonRedRL.sln`. Live gameplay and S10 qualification are not part of offline test evidence.

**Executed verification (2026-12-28):** `dotnet test src/PokemonRedRL.sln --no-restore --verbosity minimal` with disposable Redis and `S22_TEST_REDIS_PORT` passed 175, with only the two Lua integration tests skipped because `POKEMONREDRL_TEST_LUA` was unset. The same command without the Redis variable passed 169 and skipped the six Redis tests plus the two Lua integration tests. `dotnet build src/PokemonRedRL.sln --no-restore --verbosity minimal` succeeded with zero errors; existing MessagePack advisory and System.Drawing package warnings remain. No live emulator or S10 qualification test was run.

## Verification Checklist

- [x] Focused tests pass for versioning, badge identity, completion independence, one-time accounting, baseline behavior, ledger reload, and fail-closed eligibility.
- [x] Focused regression tests prove legacy map/location, badge, money, level, and battle signals cannot affect reward or episode completion while evidence remains unqualified.
- [x] Focused regression tests prove unversioned replay entries are excluded from both initial and periodic learner batches, without mutating existing records.
- [x] `dotnet build src/PokemonRedRL.sln` passes.
- [x] Review confirms RAM and ledger separation from actor/replay; only serialized state/action/reward/next-state/weight/id/done/version are in `ModelExperience`, and the S10 candidate producer is not wired to evaluator or commit store.
- [x] Live reward/termination behavior is not claimed: S10 runtime/lifecycle and real-transition gates remain open.

## Acceptance Review

**Verdict:** Pass with Notes (2026-12-28).

The approved offline contract, fail-closed replay boundary, persistence behavior, recovery cases, and documented verification passed review. Production reward/termination integration remains explicitly deferred until S10 independently qualifies runtime/lifecycle eligibility and real badge, starter, and post-credits transitions. Lua cross-language tests were skipped in the S22 validation run because `POKEMONREDRL_TEST_LUA` was unset; they do not qualify S10 or enable S22 production rewards.
