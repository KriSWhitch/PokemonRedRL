# S13 Verification Plan — Model Persistence Redesign

**Status:** Executed (2026-12-29); acceptance review pending
**Scope:** S13 capabilities CAP-1 through CAP-4

| Requirement | Risk | Scenario and oracle | Boundary |
|---|---|---|---|
| CAP-1 compatible state round trip | High | Save, dispose, construct a fresh CPU trainer, and resume; compare model/target parameters, Adam behavior/state, trainer counters, dedicated CPU generator state, deterministic evaluation, and the next optimizer update against an uninterrupted control trainer. | CPU-only focused tests using a temporary checkpoint directory. |
| CAP-1 fail-closed loading | High | Corrupt, truncate, omit, or version-bump checkpoint fields; prove load rejects before mutating live model, optimizer, counters, replay, or ledger. | Synthetic checkpoint payloads; no existing user data. |
| CAP-2 observation/action/reward compatibility | High | Independently change schema, observation, action-set, reward-contract, and progress-catalog versions; prove incompatible checkpoints are rejected or explicitly isolated and never silently loaded. | Synthetic contract records against S11/S22 versions. |
| CAP-2 playthrough and ledger identity | Critical | Verify explicit `NotApplicable` metadata with current `DisabledZero`; for any qualified reward-enabled fixture, try missing, changed, or catalog/ROM/read-map/ledger-version-inconsistent playthrough metadata and prove full resume refusal with no new identity or payout. | Temporary checkpoint directory and, only if needed, unique disposable ledger keys; S10 remains unqualified. |
| CAP-3 temporal resume boundary | High | Resume always resets the temporal window, blocks actions until four new unique frames/action history are valid, and never rereads progress evidence. | Fake frame provider and synthetic evidence; no live emulator. |
| CAP-4 storage isolation | High | Save/load only the selected checkpoint ID; compare unrelated checkpoint files, legacy model/replay keys, and existing user files before/after. | Unique temporary directory; no user filesystem data or configured training database. |
| Project regression | Medium | Run the focused persistence tests and `dotnet build src/PokemonRedRL.sln --no-restore --verbosity minimal`; run the full focused test project if targeted checks expose cross-contract failures. | Local .NET 10 CPU build/tests; no production service. |

## Executed Results

| Check | Result |
|---|---|
| CPU model/target/Adam/counter/noise round trip | Passed. An uninterrupted trainer and a fresh restored trainer produced the same next-update loss and step count after save/load. An untrained checkpoint also resumed successfully. |
| Corruption, metadata, and mutation safety | Passed. Digest corruption, agent identity, schema, observation, action, reward, catalog, and ledger-mode mismatches were rejected; failed trainer staging left deterministic evaluation unchanged. |
| Storage isolation | Passed. File tests used unique temporary directories; duplicate creation and corrupted-file save left the selected file unchanged. Training tests used a fake replay and a parameter-server stub that throws if global model publication is attempted. No Redis, ROM, save, or emulator was used. |
| Temporal reset/warm-up | Passed at the unit-contract level. `VisualExplorationAgent` resets `VisualAgentState` before restore; existing state tests verify reset and require four fresh unique captures before producing an observation. No progress evidence is read during checkpoint initialization. |
| Full focused test project | Passed: 199 passed, 20 skipped, 219 total. Redis-dependent and Lua cross-language cases were skipped because their explicit test services/flags were not configured. |
| Solution build | Passed with `dotnet build src/PokemonRedRL.sln --no-restore --verbosity minimal`; existing package and nullable warnings remain. |

Atomic replace is exercised through real temporary files and preserved-file checks, but a synthetic disk-full/interrupted-write fault was not injected. Reward-enabled ledger resume is intentionally unsupported and rejected; only current `DisabledZero`/`NotApplicable` metadata is implemented. These checks do not qualify S10, production rewards, gameplay progress, or sustained resource capacity.
