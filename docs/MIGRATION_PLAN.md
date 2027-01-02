# Rust Migration Plan

**Status:** PM-approved migration strategy; architecture not approved
**Initiative:** [I1 — Rust Platform Migration](initiatives/I1-rust-platform-migration.md)
**Evidence baseline:** [CURRENT_STATE.md](CURRENT_STATE.md)

## Migration strategy

Migrate incrementally through vertical slices. Keep the existing .NET projects and data at their current root locations while a future implementation is developed under a clean top-level `rust/` Cargo workspace. First prove a legal, deterministic emulator action/frame contract; then connect one real training update and a repeatable evaluation before expanding into persistence, desktop UX, scale or packaging. Do not move or retire legacy files until capability parity, protected-data handling, rollback and retirement gates pass.

The first end-to-end slice should configure one privately supplied Pokémon Red image, reset an isolated emulator, step a typed action, observe an attributable frame, create a valid visual transition, execute a real optimizer update and report a reproducible evaluation/checkpoint identity. This proves a learning-system boundary, not full-game completion.

## Candidate boundaries, not approved architecture

The Rust workspace should have a clear root README, navigation and small acyclic crates/modules. Candidate responsibilities are:

| Candidate area | Responsibility to evaluate |
|---|---|
| `contracts` | Versioned observation/action/transition/evidence/checkpoint/control contracts; keep policy data separate from environment-only progress facts. |
| `emulator` | Replaceable licensed adapter for reset, deterministic frame stepping, input, image ownership and save-state semantics. |
| `environment` | Episode lifecycle, observation history, progress evaluation and fail-closed semantics; no privileged input to policy. |
| `training` | Policy, optimizer, replay/update and deterministic evaluation; choose an algorithm only after measured proof-of-fit. |
| `storage` | Versioned checkpoints, recovery metadata and optional replay/telemetry adapters with explicit ownership and retention. |
| `runtime` | Long-lived emulator/trainer worker lifecycle, cancellation, health, limits and a versioned UI/CLI control interface. |
| `desktop` / `cli` | Operator configuration and visualization in a native desktop app; headless control/evaluation commands without GUI dependency. |

This is a planning boundary proposal, not a selected crate graph. Architecture review must decide process/API ownership, sync/async model, IPC, thread/device strategy, event contracts and test seams after candidate experiments.

## Failure boundaries and run model

Keep the UI responsive if the worker blocks, exhausts memory or crashes. The worker owns emulator instances, training state, checkpoint writes and graceful cancellation; the UI sends bounded commands and consumes observable status, metrics and frames. Reconnection must identify a run/checkpoint rather than infer process survival. Failure to read or validate progress must never become reward or completion.

The preferred deployment shape is `docker compose up` for headless emulator/training services and dependencies, with the desktop UI running natively on the host and attaching through a documented local interface. One-command setup does not require forcing a GUI/display server into a headless container. Preserve a usable headless Compose path independently of the desktop.

## Proof-of-fit gates

No candidate becomes a production dependency solely from stars, a README claim, another game's benchmark or library availability. Before selection, record the exact source revision, license/provenance, toolchain/build recipe, ROM compatibility evidence, supported API, test limits and measured results.

| Area | Evidence required before selection |
|---|---|
| Emulator | Legal/reproducible source; Pokémon Red reset/start/save/load behavior; exact frame/action contract; deterministic replay; snapshot/restore semantics; battery-save protection; side-channel separation; multi-instance safety; headless throughput; UI/worker API; CI and ROM/read-map validation. |
| Training | A real DQN or selected small-baseline update using emulator-produced images; numerical/gradient correctness; checkpoint round-trip; CPU and target-GPU behavior; build, release and license support. Validate the algorithm instead of assuming an RL library is mature. |
| Desktop | Prototype configure/start/stop/recover/frame/metrics workflow; test accessibility, responsiveness, target OS and custom visualization needs. Choose egui, Iced, Tauri or another option only after comparison. |
| Storage | Compare local append/checkpoint formats with Redis for durability, single-worker simplicity, bounded replay, concurrent sampling, eviction, operations and recovery. Keep Redis a candidate until measurements justify it. |

### Candidate research snapshot (checked 2027-01-02)

| Candidate | Public evidence checked | Caveat and disposition |
|---|---|---|
| [Ramiel](https://github.com/Zaki0xFF/Ramiel) | README describes a deterministic headless library, independent `Send + Sync` instances and in-memory `snapshot`/`restore`; the ~10,300 FPS number is a six-thread Super Mario Land benchmark on an i5-9400F. | README says educational/non-commercial use; no license was visible. Do not adopt without legal permission, reproducible Pokémon Red qualification and project measurements. |
| [x0cero/gameboy](https://github.com/x0cero/gameboy) | README claims Pokémon Red playable start-to-finish, save states and headless frame dump; repository declares MIT. | Public repo showed 17 commits at inspection. No stable reusable core API, determinism, restore semantics or workload throughput were established. Promising permissive proof-of-fit candidate, not accepted core. |
| [retroflux-gb](https://github.com/nchapman/retroflux-gb) | README documents a Rust Gambatte-derived core, headless `GameBoy::run_cycles`, SDK/libretro adapter and save-state replay checks. | GPL-2.0-only and Gambatte provenance need deliberate distribution review. Project API, Pokémon Red behavior and throughput remain unqualified. Technical benchmark candidate, not accepted core. |
| [EmuRL](https://github.com/sethkarten/EmuRL) | README describes visual-pretraining/reward/PPO research. | It refers to an `emurust` local package path supplied by the project lead; the dependency and reported outcomes are not independently reproducible. |
| [Burn](https://docs.rs/burn/latest/) | Current docs describe training/autodiff, optimizers, checkpoint/model facilities and CPU/GPU backends. | Framework capability does not prove DQN, image sequence, target device or checkpoint fit. Best first Rust-native training proof-of-fit candidate; algorithm/backend maturity still needs validation. |
| [Candle](https://github.com/huggingface/candle) | Active Rust ML ecosystem with GPU support, tensor/NN APIs and training/optimizer examples. | Its minimalist API may require more training-loop/checkpoint integration; evaluate if Burn misses a concrete requirement. |
| [egui](https://github.com/emilk/egui) | Native/web immediate-mode Rust GUI suited to dense tool/debug panels. | Prototype state-heavy forms, accessibility, polish, charts and async controls before choosing. |
| [Iced](https://github.com/iced-rs/iced) | Native Rust GUI with typed message/update model and native renderers. | Validate widget completeness, rendering, worker integration and real operator UX. |
| [Tauri v2 process model](https://v2.tauri.app/concept/process-model/) | Rust core and OS WebView/frontend processes with IPC and process isolation. | Frontend is HTML/CSS/JavaScript, not an all-Rust UI; deliberate trade-off only if web UI capability outweighs that requirement. |
| [redis-rs](https://docs.rs/redis/latest/redis/) | Rust client docs describe async connections, Streams, multiplexing and reconnection support. | Client capability does not establish Redis as the right replay backend or durable source of truth. |

Public README/documentation claims identify experiment candidates, not validated application facts. Recheck source revisions, license and reproduction instructions at the proof-of-fit gate.

## Ordered Epic sequence and exit gates

The [I1 Initiative](initiatives/I1-rust-platform-migration.md) and [active registry](WORK_ITEMS.md) define the proposed E1–E10 hierarchy. No Story IDs or Story branches are created now.

1. **E1 — Baseline, Requirements and SDD:** reconcile evidence, outcomes, risks and test protocol. Exit when every signal has a measurable method and baselines/thresholds are pre-registered.
2. **E2 — Proof-of-Fit and Architecture Gates:** compare emulator, training, UI, storage and deployment options. Exit with cited measurements, legal review, alternatives and reviewed architecture decisions.
3. **E3 — Rust Workspace and Contracts:** after architecture approval, create `rust/` with navigation, versioned typed contracts, tests and component maps.
4. **E4 — Deterministic Emulator Environment:** verify identity, input/step/frame/reset/save-restore, replay determinism, data isolation and isolated working copies.
5. **E5 — Training and Evaluation Vertical Slice:** train from real environment frames, demonstrate an actual parameter update, compare a fixed baseline and report repeatable evaluation.
6. **E6 — Progress, Checkpoints and Recovery:** keep verified progress environment-side; fail closed on unsupported evidence, bind milestones to runtime identity, and test idempotency and compatible recovery.
7. **E7 — Desktop Operator Experience:** deliver configure/start/stop/recover/monitor flow while preserving UI/worker boundaries and responsive failure behavior.
8. **E8 — Scale and Storage:** measure one-worker behavior first; scale only against declared throughput, memory, storage, fairness and reliability budgets.
9. **E9 — Docker Runtime Packaging:** make `docker compose up` start healthy headless services without GUI or private game files; verify logs, volumes, shutdown and host UI attachment.
10. **E10 — Legacy Cutover and Retirement:** require capability parity, data protection, rollback and explicit retirement decision before moving or deleting current C# projects.

Each Epic requires its own review, evidence, documentation reconciliation and parent integration. The Initiative closes only after PRD capabilities pass on declared runs.

## Verification and reporting

- Use unit, contract, integration and end-to-end checks at their narrowest boundaries; cover cancellation, stale identity, resets, malformed input and cleanup.
- Label offline fixtures, host-native checks, Redis checks, live emulator runs and full-game evaluations separately. Skipped means unverified.
- Record software revision, toolchain, config, ROM hash (never the ROM), read-map/catalog versions, seed, checkpoint identity, hardware, metrics, failures and command.
- Fix thresholds before scored evaluation. Keep gates open when evidence is missing or fails.

## Open architecture questions

- Which legal emulator core, if any, satisfies exact Pokémon Red and lifecycle requirements?
- Is Burn sufficient for the chosen model/update/target GPU, or should Candle or a smaller custom tensor layer be compared?
- Which desktop framework meets native UX, accessibility, supported OS and worker-control needs?
- What worker IPC and ownership contracts make shutdown, restart and reconnection reliable?
- Does one local learner need Redis? Which measured concurrency or retention threshold would justify it?
- Which progress events and completion witness are independently verifiable for the selected ROM/runtime?
- Which pre-registered evaluation threshold defines “plausibly learns” without overclaiming?

## Risks

| Risk | Severity | Mitigation |
|---|---|---|
| No candidate supports faithful, legal, deterministic Pokémon Red stepping. | High | Require the complete emulator gate; keep mGBA as a comparison baseline, not a presumed Rust solution. |
| Rewrite scaffolding delays learning evidence. | High | Require the first end-to-end vertical slice before broad UI, scale or packaging. |
| Sparse progress and partial observability impede learning. | High | Pre-register seeds and baselines; preserve image/history-only policy and independently measure progress. |
| Worker failure blocks UI or corrupts state. | High | Separate lifecycle/resource ownership and inject crash/cancellation/recovery tests. |
| Storage complexity is added before measured need. | Medium | Start with local storage/checkpoints and adopt Redis only for a measured multi-worker need. |
| License or ROM/save handling blocks distribution. | High | Review exact dependency provenance and protect private game inputs. |
| Cutover loses user data or reproducibility. | High | Preserve the C# baseline and require backup, parity, rollback and explicit retirement gates. |
