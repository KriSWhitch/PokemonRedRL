# Rust Migration Plan

**Status:** Draft for PM review; architecture not approved
**Initiative:** [I2 - Rust Platform Migration](initiatives/I2-rust-platform-migration.md)
**Evidence baseline:** [CURRENT_STATE.md](CURRENT_STATE.md)

## Migration strategy

Use incremental vertical slices. Keep the existing .NET projects and their current root locations untouched while the new implementation is developed under a top-level `rust/` Cargo workspace. First prove a deterministic emulator step and frame/action contract, then connect one training update and a repeatable evaluation before expanding into persistence, UI, scale or packaging. Do not move or retire legacy files until the new path passes the cutover gates and a rollback path is documented.

The first end-to-end slice should be intentionally small: configure one privately supplied Pokémon Red image, reset an isolated emulator, step a typed action, observe an attributable frame, create a valid transition, execute a real optimizer update, and report a reproducible evaluation/checkpoint identity. It must prove the trust boundary and lifecycle as well as throughput; it is not a completion claim.

## Candidate boundaries, not approved architecture

The eventual Rust workspace should have a clear root README and small, acyclic crates/modules. Candidate responsibility boundaries are:

| Candidate area | Responsibility to evaluate |
|---|---|
| `contracts` | Versioned observation/action/transition/evidence/checkpoint and worker-control contracts; policy data separated from environment-only progress facts. |
| `emulator` | A replaceable, licensed emulator adapter with reset, deterministic frame stepping, input, screenshot/frame ownership and save-state semantics. |
| `environment` | Episode lifecycle, observation history, reward/progress evaluation and explicit fail-closed semantics; no privileged inputs into the policy. |
| `training` | Policy, optimizer, replay/update and deterministic evaluation; algorithm chosen only after a measured proof-of-fit. |
| `storage` | Versioned checkpoints, recovery metadata and optional replay/telemetry adapters with explicit ownership and retention. |
| `runtime` | Long-lived emulator/trainer worker lifecycle, cancellation, health, resource limits and a versioned UI/CLI control interface. |
| `desktop` / `cli` | Operator configuration and visualization in a host-native desktop app; headless control/evaluation commands without a GUI dependency. |

This is a planning boundary proposal, not a selected crate graph. Architecture must settle process/API ownership, sync/async model, IPC, thread/device strategy, event contracts and test seams after candidate experiments.

### Failure boundaries and run model

Keep the desktop UI responsive if the worker blocks, exhausts memory or crashes. The worker owns emulator instances, training state, checkpoint writes and graceful cancellation; the UI sends bounded commands and consumes observable status/metrics/frames. Reconnection must identify a run and checkpoint explicitly rather than infer that the old process survived. Failure to read or validate progress must not become reward or completion.

The preferred setup is `docker compose up` for headless emulator/training services and dependencies, with the desktop UI running natively on the host and attaching through a documented local interface. Do not put a GUI, display server or user desktop session in the headless container merely to make deployment look like one container. The eventual onboarding may offer one operator action to bring up both parts, but the headless Compose path must remain usable without the desktop.

## Proof-of-fit gates

No candidate becomes the production dependency solely from stars, a README claim, another game benchmark, or library availability. Before choosing a candidate, record its exact source revision, license and notices, toolchain/build recipe, ROM compatibility evidence, supported API, test limits and measured results.

| Area | Evidence required before selection |
|---|---|
| Emulator | Legal/reproducible source; Pokémon Red reset/start/save/load behavior; exact frame/action contract; deterministic replay; snapshot/restore semantics; battery-save protection; side-channel separation; multi-instance safety; headless throughput; UI/worker API; CI and ROM/read-map validation. |
| Training | A real DQN or selected small baseline update using emulator-produced images; numerical/gradient correctness; checkpoint round-trip; CPU and target-GPU behavior; build/release/license support. Implement or own the algorithm contract rather than assume an RL library is mature. |
| Desktop | Prototype the configure/start/stop/recover/frame/metrics workflow; test accessibility, responsiveness, target OS support and custom visualization needs. Choose egui, Iced, Tauri or another option only after this comparison. |
| Storage | Compare local append/checkpoint formats against Redis for durability, single-worker simplicity, bounded replay, concurrent sampling, eviction, operational setup and recovery. Keep Redis an optional multi-worker candidate until measurements justify it. |

### Research snapshot (checked 2027-01-02)

| Candidate | Verified public evidence | Caveat / disposition |
|---|---|---|
| [Ramiel](https://github.com/Zaki0xFF/Ramiel) | README describes a deterministic, headless `ramiel` library with independent `Send + Sync` emulator instances and `snapshot`/`restore`; its ~10,300 FPS figure is a six-thread Super Mario Land benchmark on an i5-9400F. | README says educational/non-commercial use; repository listing showed no license file. Not a dependency candidate absent legal permission, reproducible Pokémon Red qualification and project-specific measurements. |
| [x0cero/gameboy](https://github.com/x0cero/gameboy) | README claims Pokémon Red playable start-to-finish, save states and a headless frame dump; repository exposes an MIT license. | The public repository showed 17 commits at inspection. The visible headless path is a binary/frame dump, not a demonstrated stable reusable core API; determinism, restore semantics, runtime identity and throughput for this workload remain unverified. Promising first permissive proof-of-fit, not selected. |
| [retroflux-gb](https://github.com/nchapman/retroflux-gb) | README documents a safe Rust Gambatte-derived core, headless `GameBoy::run_cycles`, SDK/libretro adapter, and recorded compatibility/save-state replay checks. | GPL-2.0-only and Gambatte provenance require deliberate distribution review. Public evidence describes private recorded routes, not this project's Pokémon Red API contract or measured throughput. Strong technical benchmark candidate, not accepted core. |
| [EmuRL](https://github.com/sethkarten/EmuRL) | Its README describes a visual-pretraining/reward/PPO research pipeline. | Public README asks for an `emurust` local package path and model weights; the package isn't an independently verifiable public dependency. Do not treat reported/claimed outcomes as reproducible project evidence. |
| [Burn](https://docs.rs/burn/latest/) | Current docs describe tensors, autodiff, modules, optimizers, training utilities, model storage and selectable CPU/GPU backends. | Framework capability is not proof that our DQN, image sequence, target device, checkpoint and training performance fit. Best first Rust-native training proof-of-fit; validate its algorithm and backend maturity before selection. |
| [Candle](https://github.com/huggingface/candle) | Active Rust ML project with CUDA support, tensor/NN APIs and model/optimizer examples. | Its simpler, inference-friendly API may require more training-loop and checkpoint integration; compare only if Burn fails a concrete requirement. |
| [egui](https://github.com/emilk/egui) | Native/web, immediate-mode Rust GUI; useful for dense diagnostic and operator tools. | Prototype state-heavy forms, accessibility, visual polish, charts and long-running async controls before choosing. |
| [Iced](https://github.com/iced-rs/iced) | Native Rust GUI inspired by Elm, with a message/update-oriented application model. | Validate rendering, widget completeness, async/worker integration and operator UX against a real screen flow. |
| [Tauri v2 process model](https://v2.tauri.app/concept/process-model/) | Rust core and separately hosted OS WebView processes; documentation emphasizes IPC and process isolation. | The frontend is HTML/CSS/JavaScript, not an all-Rust UI; this is a deliberate trade-off only if web UI capability outweighs that requirement. |
| [redis-rs](https://docs.rs/redis/latest/redis/) | Rust client docs expose async connections, Streams, multiplexing and a connection manager. | Client support does not establish Redis as the right replay or durable source of truth. Benchmark it against simpler local storage and explicit recovery needs. |

External README and docs claims are candidates for experiments, not independently validated facts about this application. Recheck sources and licenses at the relevant proof-of-fit gate.

## Ordered delivery and exit gates

The [I2 Epic map](initiatives/I2-rust-platform-migration.md#proposed-epic-map) is the hierarchy authority. No Story IDs or Story branches are created at this stage.

1. **Baseline and SDD:** reconcile repository evidence, user outcomes, risks and test protocol; keep status/provenance separate from decisions. Exit when every required signal has an observable test and its baseline/threshold is pre-registered.
2. **Proof-of-fit and architecture:** compare emulator, training, UI, storage and deployment candidates. Exit with cited measurements, license review, rejected alternatives and a user-reviewed architecture decision; no inference from stars or estimates.
3. **Rust workspace and contracts:** after architecture approval, create `rust/` with a navigable README and versioned, typed contracts. Add CI, tests and component maps with the workspace.
4. **Deterministic headless environment:** implement one selected emulator adapter and verify input/step/frame/reset/save-restore, identity, deterministic replay, side-channel separation and isolated working copies.
5. **Training/evaluation vertical slice:** train one policy on real environment-produced frames, demonstrate a real parameter update, compare against a fixed baseline, and publish repeatable evaluation results and run metadata.
6. **Progress, checkpoints and recovery:** keep verified achievements in the environment; fail closed on unsupported evidence, bind progress to image/read-map/run identity, make milestone claims idempotent, and test exact checkpoint compatibility/recovery without leaking privileged data to policy.
7. **Desktop operator experience:** deliver the complete configure/start/stop/recover/monitor workflow with clear health, frame and metric views while preserving worker/UI process and resource boundaries.
8. **Optimization and scale:** establish one-agent measurements first; increase concurrency only against predeclared throughput, memory, storage, fairness and reliability budgets. Compare local and Redis replay under actual multi-worker need.
9. **Docker runtime packaging:** make `docker compose up` start the documented headless runtime without GUI or private game files; verify health, logs, bounded shutdown, data volumes and fresh-machine setup.
10. **Legacy cutover and retirement:** require parity evidence for accepted capabilities, preserved data and rollback, a stable migration guide and an explicit retirement decision before moving or deleting the current C# projects. Legacy model weights need not be ported unless a later measured product requirement justifies it.

Each Epic closes only after its own review, evidence, documentation reconciliation and immediate-parent merge. The I2 Initiative closes only when the PRD capabilities and measurable signals pass across declared runs.

## Tests and reporting rules

- Maintain unit, contract, integration and end-to-end checks at the narrowest owner boundary; test cancellation, stale identity, resets, malformed input and resource cleanup.
- Keep separately labeled offline fixtures, host-native checks, Redis checks, emulator live checks and full-game evaluation. A skipped test is unverified, not passed.
- Record software revision, toolchain, config, ROM hash (never the ROM), read-map/catalog versions, seed, checkpoint identity, hardware, metrics, failures and exact command.
- Never weaken thresholds after seeing a result. If a threshold is not met, report the measured blocker and keep the gate open.

## Open decisions for PM / architecture review

- Which legal emulator core, if any, satisfies exact Pokémon Red and lifecycle requirements?
- Is Burn sufficient for the actual model/update/target GPU, or should Candle or a smaller custom tensor layer be compared?
- Which desktop framework meets the required polished native UX, accessibility, target OS and worker control model?
- What UI/worker IPC and ownership contracts are needed for shutdown, restart and reconnection?
- Does a single local learner need Redis at all? What measured concurrency or retention threshold would justify it?
- Which progress events and completion witness are independently verifiable for the selected ROM and emulator?
- Which training/evaluation protocol and full-game threshold define "plausibly learns" without overclaiming from a lucky run?
- How should unfinished I1/E3/E5 work be dispositioned after PM approval without rewriting its history?

## Risks and mitigations

| Risk | Severity | Mitigation |
|---|---|---|
| No candidate supports faithful, legal, deterministic Pokémon Red stepping. | High | Require the full emulator gate; retain mGBA as a comparison/reference, not a presumed solution. |
| Rust rewrite delays learning evidence while building scaffolding. | High | Require the first vertical slice before broad UI, scale or packaging work. |
| Sparse progress and partial observability prevent learning. | High | Pre-register evaluation seeds/baselines, preserve image/history-only policy, measure progress and completion independently. |
| UI blocks or crashes with trainer/native resource load. | High | Separate worker lifecycle and UI process; inject crashes/cancellation and verify restart/reconnect. |
| Replay/storage complexity is added before measured need. | Medium | Start with local storage/checkpoints; adopt Redis only after multi-worker measurements. |
| Candidate license or ROM/save handling blocks distribution. | High | Review exact dependency licenses/provenance before selection; use only user-supplied private game files and protect originals. |
| C# / Rust cutover loses run or checkpoint information. | High | Preserve old code/data and require explicit format conversion, backup, parity and rollback evidence before retirement. |
