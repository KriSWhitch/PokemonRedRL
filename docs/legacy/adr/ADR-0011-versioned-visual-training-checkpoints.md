# ADR-0011: Versioned Visual Training Checkpoints

**ID:** ADR-0011
**Date:** 2026-12-29
**Status:** Accepted
**Supersedes:** None
**Superseded by:** None
**Complements:** [ADR-0009](ADR-0009-atomic-progress-reward-commits.md), [ADR-0010](ADR-0010-visual-temporal-dqn-bounded-replay.md)
**Scope:** E2, S13
**Decision approval:** Accepted 2026-12-29 (user approved the S13 architecture proposal)

## Context and Constraints

S11's `VisualDqnTrainer` synchronizes visual model weights through a versioned Redis key, but does not persist the target model, Adam optimizer state, training counter, or NoisyNet random state. `VisualAgentState` owns a four-frame/four-action temporal window scoped to the current capture source and episode. S13 requires compatible experiment checkpoints without reading or migrating legacy model/replay data, changing the shared parameter-server contract, or enabling S22 rewards.

`RedisConfig.CheckpointsDir` already defaults to `data/checkpoints`, and the Docker image creates `/app/data/checkpoints`; the Compose agent currently has no persistent mount there. S11 visual replay and the shared parameter-server key are Redis-backed and shared, while optimizer/training state belongs to one agent process. The S22 ledger remains authoritative in its existing Redis hash and is not copied into a checkpoint.

TorchSharp provides model state serialization and optimizer `save_state_dict`/`load_state_dict` operations, but optimizer state is version-sensitive. The current visual NoisyNet implementation uses process-global `randn`; this must become trainer-owned CPU generator state so each checkpoint can restore its own noise sequence without capturing unrelated process randomness.

## Invariants and Seed Facts

- The visual actor, its temporal input, and replay contain only approved visual observations and own-action history; RAM facts and progress-ledger state remain outside them.
- The S11 CPU target, four-frame/four-action v1 observation, action-set v1, and current `DisabledZero` reward behavior remain unchanged.
- Production progress rewards and progress termination remain disabled until S10's runtime/lifecycle and actual-transition gates pass.
- A logical playthrough ID is explicit and stable. It is never inferred from agent, process, session, or a decreasing progress counter.
- Legacy model/replay keys, ROMs, saves, model backups, shared Redis data, and existing checkpoint files remain unmodified unless the selected checkpoint ID is explicitly resumed and saved.
- Redis remains the source of truth for the S22 ledger and S11 replay; a checkpoint stores identity/version references, not copies of either.

## Decision

### Storage and invocation

Store a single versioned checkpoint file per explicit checkpoint ID under `RedisConfig.CheckpointsDir`. The default is the local `data/checkpoints` directory; ignore generated files in Git. Add a dedicated named Docker volume at `/app/data/checkpoints` so checkpoint data survives agent-container recreation independently of Redis replay storage.

Checkpointing is opt-in. `--checkpoint-id <id>` selects the safe, explicit per-agent checkpoint name. `--resume` requires that ID and an existing compatible file; missing files, unsafe IDs, or an existing target on a fresh run fail visibly rather than silently starting fresh or overwriting data. A selected run atomically updates only that checkpoint ID after every 500 successful trainer updates, at episode boundaries, and on graceful shutdown. The 500-update point follows the existing model/target synchronization cadence. No checkpoint operation writes the shared `s11:visual:v1:model:state_dict` key.

### Checkpoint envelope

The file contains a format magic/version, checkpoint ID and agent index, a bounded metadata header, length-delimited model and target `state_dict` payloads, Adam optimizer state, trainer step count and loss metadata, trainer hyperparameters, a trainer-owned CPU `torch.Generator` state, and a SHA-256 integrity digest. Compatibility metadata pins the visual model architecture, S11 schema/observation/action versions, reward-contract version, progress-catalog version, TorchSharp/LibTorch versions, and the optimizer configuration. The existing Redis replay remains in its versioned S11 namespace and is not copied into the file.

Each `VisualDqnTrainer` owns a CPU generator used by every NoisyNet random draw. Its state is checkpointed and restored independently of process-global RNG state, so concurrent agent processes or unrelated TorchSharp code do not perturb the saved noise sequence. Optimizer state is serialized using TorchSharp's state-dictionary API; exact serialization and round-trip behavior must pass against the repository's pinned TorchSharp version. A version mismatch is incompatible; there is no optimizer migration fallback.

### Identity and reward ledger

The current `DisabledZero` checkpoint explicitly records progress-ledger mode as not applicable, the reward contract as `DisabledZero`, and the S22 catalog version; it does not invent a playthrough ID or claim the loaded ROM identity. When a future independently qualified reward-enabled contract is introduced, a checkpoint must carry the exact `PlaythroughId`, ROM SHA-256, read-map ID, catalog version, and ledger version. Resume must verify that identity against the existing Redis ledger before enabling any reward path. Missing, unavailable, or mismatched ledger state rejects the entire reward-enabled resume; it never falls back to weights-only or creates a new identity.

This checkpoint contract cannot qualify S10, enable a positive reward, or mark an achievement. Resume never replays progress-evidence evaluation.

### Temporal resume and failure behavior

Do not persist screenshot bytes, frame history, or action history. Every resume explicitly resets `VisualAgentState` and starts a new episode; policy action selection remains paused until capture provides four new unique frames and valid action history. This may discard the partial episode's uncheckpointed temporal context but cannot cross a capture/episode boundary or replay achievement accounting.

Before publication, write the complete envelope to a uniquely named temporary file in the same directory, flush it, and atomically move/replace only the explicitly selected checkpoint file. A failed write leaves the previous complete file intact and reports the error. On load, validate file bounds, checksum, metadata, and compatibility first; construct and restore candidate model, target, optimizer, and generator objects off to the side, then replace the active trainer state only after every component succeeds. Malformed or unsupported files cannot partially mutate the active trainer.

## Alternatives Considered

- **Store checkpoints in Redis:** rejected because checkpoints are agent-specific and can be substantially larger than replay metadata; placing them beside shared replay/model keys couples checkpoint size/lifecycle to the shared training database and replay budget.
- **Write checkpoints into the existing shared model key:** rejected because it would overwrite or confuse the cross-agent model synchronization contract and omits per-agent optimizer/RNG/ledger metadata.
- **Persist temporal frame/action history:** rejected because a restart may attach to a different window, episode, geometry, or game state. Fresh capture warm-up is safer than trusting stale frames.
- **Capture process-global Torch RNG state:** rejected because the RNG is shared with unrelated code and can be consumed by other trainers; a dedicated per-trainer CPU generator gives explicit ownership.
- **Migrate unknown or old checkpoint/replay formats:** rejected; unsupported data is preserved and rejected rather than guessed into a new contract.
- **Silently resume weights only when optimizer or ledger state is missing:** rejected because it changes learning progression or reward-accounting semantics without an explicit user decision.

## Consequences, Risks, and Migration

- S13 adds a local file-store contract, checkpoint CLI options, and a Docker named volume; no Redis schema, replay, or parameter-server key changes are needed.
- The checkpoint ID is an operator-managed identity. It is not generated from `agentIndex`; the embedded index rejects accidental cross-agent restore.
- A graceful stop or completed 500-update/episode boundary has a recent checkpoint. A forced process termination can lose updates since the latest completed checkpoint; no stronger crash-recovery guarantee is claimed.
- TorchSharp optimizer serialization may change across library versions; the exact package/native version is part of compatibility metadata and unsupported versions fail closed.
- Checkpoints can consume disk space. The runtime never prunes other IDs or broad directories; tests use unique temporary directories and clean only their own files.
- Existing model backups under `src/data/models`, ROMs, battery saves, save states, Redis replay, and progress ledgers are not touched.

## Verification

The S13 verification plan requires CPU-only round-trip of model/target/optimizer/counters/generator state; deterministic action and next-update checks; malformed, interrupted, and version-mismatch refusal before trainer mutation; ledger identity mismatch refusal; reset/warm-up temporal behavior; and file/Compose isolation. Redis integration is not needed for checkpoint file tests; any ledger-compatibility tests use a disposable isolated Redis instance with unique keys. Tests do not target live/user Redis, ROMs, saves, or a live emulator.

TorchSharp API references:

- [TorchSharp model and optimizer state serialization guidance](https://github.com/dotnet/TorchSharp/wiki/Sharing-Model-Data-between-PyTorch-and-TorchSharp)
- [TorchSharp optimizer state serialization API discussion](https://github.com/dotnet/TorchSharp/issues/949)
- [TorchSharp generator state API example](https://github.com/dotnet/TorchSharp/issues/1194)
