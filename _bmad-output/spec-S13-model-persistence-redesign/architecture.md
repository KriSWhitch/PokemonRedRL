# S13 Architecture — Versioned Visual Training Checkpoints

**Status:** Accepted — architecture approved 2026-12-29
**Parent:** [Approved S13 specification](spec-S13-model-persistence-redesign.md)
**Decision altitude:** Visual trainer, checkpoint store, agent lifecycle, and local deployment persistence
**Decision record:** [ADR-0011](../../docs/adr/ADR-0011-versioned-visual-training-checkpoints.md)

## Evidence and Known State

- `VisualDqnTrainer` owns the visual/target models, Adam optimizer, and `TrainStepCount`; it synchronizes only model weights to `s11:visual:v1:model:state_dict`.
- `VisualPokeDQN.FactorizedNoisyLinear` samples `torch.randn` from the process-global generator. A checkpoint must not capture unrelated process-level random draws.
- `VisualAgentState` owns source- and episode-bounded four-frame/four-action history and already resets on capture/source/geometry boundaries.
- `RedisConfig.CheckpointsDir` defaults to `data/checkpoints`; `Dockerfile` creates `/app/data/checkpoints`. Docker Compose currently persists `src/data/models` only.
- S22 pins `pokemon-red-progress-v1`, ROM identity, read-map identity, and an explicit stable `PlaythroughId` in its ledger. Current S11 production training remains `DisabledZero`, and S10 has not qualified production reward use.
- TorchSharp documents model and optimizer state serialization; optimizer state compatibility is version-sensitive. The exact API must be compile- and round-trip-tested with the pinned TorchSharp CPU package before implementation is accepted.

## Invariants

- Checkpoint loading is all-or-nothing: invalid metadata, checksum, or component state cannot partially alter a live trainer.
- Compatible resume never changes the shared parameter-server key, visual replay, legacy model/replay, ROM/save data, or S22 ledger.
- Checkpoints bind to one explicit checkpoint ID and agent index; agent/process identity never substitutes for logical playthrough identity.
- Current production reward remains `DisabledZero`; future reward-enabled resume requires exact existing ledger identity and independent S10 qualification.
- Resume starts with an empty temporal window and requires fresh capture warm-up before selecting an action.
- The runtime remains CPU-only; model and optimizer tensors are disposed on both successful and failed staging paths.

## Component Boundaries

| Component | Responsibility |
|---|---|
| `VisualTrainingCheckpoint` contract | Versioned metadata, identity, trainer settings, model/target/optimizer/RNG payload sections, and integrity digest. |
| `IVisualTrainingCheckpointStore` / file implementation | Enforce safe IDs and the configured directory; serialize one complete envelope to a same-directory temporary file and atomically publish only the selected checkpoint. |
| `VisualDqnTrainer` | Own CPU model, target, Adam optimizer, counters, and dedicated CPU RNG generator; capture and restore a staged trainer state. Keep existing Redis weight-sync behavior separate. |
| `VisualPokeDQN` / `FactorizedNoisyLinear` | Accept the trainer-owned `torch.Generator` for every noisy-layer random draw. |
| `VisualExplorationAgent` | Save at 500 successful update boundaries, episode boundaries, and graceful shutdown; reset `VisualAgentState` and begin a new episode after resume. |
| `Program` / runtime configuration | Accept explicit `--checkpoint-id <id>` and optional `--resume`; reject these flags for non-visual mode and fail if the selected checkpoint is missing/incompatible. |
| Docker Compose | Mount a named persistent volume at `/app/data/checkpoints`; keep it separate from Redis and the committed `src/data/models` backup mount. |

## Checkpoint Contract

The format is one versioned binary file with bounded sections:

| Section | Required fields |
|---|---|
| Identity | Format version, checkpoint ID, `agentIndex`, save timestamp, trainer architecture ID. |
| Compatibility | S11 schema/observation/action versions, reward-contract version, S22 catalog version, TorchSharp and LibTorch versions, optimizer type/hyperparameters, training settings. |
| Progress ledger | Explicit mode. For current `DisabledZero`, `NotApplicable` is serialized with no fabricated playthrough ID. A future reward-enabled state requires exact `PlaythroughId`, ROM SHA-256, read-map ID, catalog version, and ledger version. |
| Learner | Online model and target-model state dictionaries; Adam state dictionary; `TrainStepCount`; last-loss metadata. |
| Randomness | Dedicated CPU `torch.Generator` state used by NoisyNet; no process-global RNG state. |
| Integrity | Per-section lengths and SHA-256 digest over the canonical payload. Reject excessive lengths, truncated/trailing data, unknown fields/versions, or digest mismatch. |

Replay transitions remain in the existing versioned Redis repository. The checkpoint records the replay contract version but neither copies nor rewrites replay entries. The shared model key remains a synchronization mechanism, not the checkpoint source of truth; restoring a checkpoint does not publish to that key.

## Save and Restore Flow

```mermaid
flowchart LR
    CLI["--checkpoint-id / --resume"] --> CFG["Runtime configuration"]
    CFG --> STORE["Checkpoint file store"]
    STORE --> VALIDATE["Envelope, digest, versions, identity"]
    VALIDATE --> STAGE["Stage CPU models, Adam, RNG"]
    STAGE --> SWAP["Atomic trainer-state swap"]
    SWAP --> RESET["Reset temporal window"]
    RESET --> WARM["Four fresh unique frames"]
    TRAIN["Visual trainer update"] --> SNAP["Snapshot trainer state"]
    SNAP --> TMP["Temp file + flush"]
    TMP --> PUBLISH["Atomic replace selected checkpoint"]
    REPLAY["S11 Redis replay"] -. "unchanged / shared" .-> TRAIN
    PARAM["S11 global weights key"] -. "unchanged key" .-> TRAIN
    LEDGER["S22 Redis ledger"] -. "verify exact identity only if reward-enabled" .-> VALIDATE
```

`--checkpoint-id` opts into persistence. A fresh run refuses to overwrite an existing file; `--resume` requires the same explicit ID and a compatible existing checkpoint. Saves occur after each 500 successful training updates (after the existing model synchronization point), at completed episode boundaries, and during graceful shutdown. A forced termination may lose work after the most recent published checkpoint.

The writer uses a unique temporary file in the destination directory, flushes it, then moves/replaces only the selected checkpoint. Failed serialization or publication reports an error and leaves the previous checkpoint intact. Loading validates file bounds, digest, all compatibility metadata, and ledger conditions first; it builds candidate modules, optimizer, and generator and restores every payload before swapping them into the live trainer. Staging failures dispose candidate native/tensor resources and leave the existing trainer untouched.

## Compatibility and Failure Rules

- Require exact recognized S11 schema, observation, action-set, and reward-contract versions. Unknown versions are incompatible.
- Require matching model architecture, optimizer configuration, TorchSharp/LibTorch versions, CPU device, and checkpoint agent index.
- Require catalog version metadata. With `DisabledZero`, ledger state must be explicitly `NotApplicable`; no new PlaythroughId is generated.
- For any future reward-enabled checkpoint, require matching explicit stable playthrough ID, ROM/read-map/catalog metadata, and existing Redis ledger version. If that ledger is absent, unavailable, or inconsistent, reject the entire resume; do not resume weights-only.
- Never call the progress-evidence reader or evaluator during checkpoint load/resume. S10 qualification remains an independent prerequisite for production reward/termination.
- A Redis global model update at its normal S11 cadence remains existing online-sharing behavior. Checkpoint restore does not change that key or cadence.

## Alternatives and Trade-offs

- **Redis checkpoint blob:** rejected because model/optimizer snapshots are agent-specific, potentially large, and unrelated to the shared replay byte budget. The filesystem path already exists in configuration and the Docker image.
- **Checkpoint in the shared model key:** rejected because it would interfere with live cross-agent synchronization and cannot represent optimizer, RNG, or ledger metadata.
- **Persist old frames/actions:** rejected because capture identity and episode may change while the process is stopped; fresh warm-up is fail-closed.
- **Process-global RNG snapshot:** rejected because other components/agents can consume the same generator; use a per-trainer CPU generator.
- **Automatic conversion or weights-only fallback:** rejected because it would silently change learning/achievement state.

The local volume adds a deployment persistence surface and separate disk use, but avoids sharing checkpoint payloads with Redis or committing them with the repository. Immutable user-selected IDs plus atomic replacement limit writes to explicitly selected files; the application does not prune or broadly delete checkpoint directories.

## Verification Required Before Acceptance

1. CPU tests round-trip online/target model, Adam state, counters/settings, and generator state; compare deterministic evaluation and the next optimizer update against an uninterrupted control trainer.
2. Compatibility tests reject schema, observation, action, reward/catalog, TorchSharp, model, optimizer, agent-index, and ledger mismatches before active trainer mutation.
3. Corruption/interruption tests cover checksum, bounds, truncation, failed temp write, and atomic replace; an existing valid checkpoint remains intact after failure.
4. Temporal tests prove resume resets the window, waits for four unique frames, and does not evaluate or pay pre-existing progress.
5. Filesystem tests use unique temporary directories and verify unrelated checkpoint IDs and files remain unchanged. Any S22 ledger test uses an isolated disposable Redis keyspace.
6. Verify Docker Compose declares a separate named checkpoint volume and that generated host-native `data/checkpoints` files are ignored by Git.
7. Run focused S13 tests and `dotnet build src/PokemonRedRL.sln --no-restore --verbosity minimal`.

No live mGBA, user Redis, ROM/save, GPU, sustained deployment-capacity, S10 qualification, or rewarded-gameplay result is part of S13 acceptance.
