# PokemonRedRL — Project Overview

> **Purpose of this document:** explain *what this project is trying to do, why it's built the way it is, and where the current implementation is known to be incomplete or inconsistent* — enough context for a human or an AI agent to reason about changes without having to reverse-engineer intent from code alone. For a file-by-file inventory, see [docs/CODEBASE_MAP.md](CODEBASE_MAP.md) (this document does not repeat that content, only links to it).

## Migration planning status

[I2's Rust migration proposal](initiatives/I2-rust-platform-migration.md) reopens implementation choices without changing the current .NET baseline. Its [PRD](PRD.md), [current-state evidence](CURRENT_STATE.md) and [migration plan](MIGRATION_PLAN.md) are drafts for PM review. No Rust workspace has been created; emulator, ML, desktop and storage candidates are not accepted architecture.

## 1. Problem statement / motivation

The user-approved target is an agent learning to complete **Pokémon Red** from screenshots and its own interaction history, without hand-coded game recognition or RAM features in the policy. Verified RAM is used by the environment to reward selected story achievements, each of eight badges and separately confirmed game completion, and to report research metrics. This separation is recorded in [ADR-0005](../adr/ADR-0005-visual-policy-ram-progress-boundary.md). FireRed assets do not establish supported RAM mappings or completion checks for that different ROM.

The agent drives a live **mGBA** process using a Lua button bridge and S9's OS-level capture. The existing learner described below is historical implementation, not the approved new observation/reward design:

- The "environment" is a live emulator process, not an in-process simulator — every state read/action write is a network round trip, which is why the C# side is built around explicit connect/retry logic (`ConnectionManager`) rather than a simple function call.
- Policy state comes from images/history; reward and completion evidence may come from validated ROM-specific RAM. An unvalidated field or stale read cannot certify achievement. RAM metrics must not leak into actor tensors, temporal inputs or model-accessible replay observations.
- Because a single emulator instance can only run one game at a time, scaling up training means running **multiple mGBA instances in parallel**, each paired with its own agent process/thread, sharing learned knowledge through a central store (Redis) rather than in-process shared memory.
- The intended operator experience is a dedicated **desktop control panel**: one application that can launch/attach many emulator+agent pairs, supervise training, and provide the stable process/window/port manifest needed by future computer-vision capture. The current WPF MVP uses a fixed three-column tile layout; future S18 work will refresh it with a restrained dark theme, clearer operator status hierarchy, an adaptive paged emulator wall, and a read-only screenshot grid.

## 2. Existing RL Implementation (Historical Baseline)

- **Algorithm:** Deep Q-Network (DQN) with a target network (`PokeDQN` + a periodically-synced copy), trained on transitions `(state, action, reward, next_state, done)` — see `DQNTrainer.TrainStep`.
- **Policy network:** a small 3-layer MLP (`Linear(14→128) → ReLU → Linear(128→64) → ReLU → Linear(64→6)`), reflecting a deliberately low-dimensional hand-crafted state vector rather than raw pixels — see `StatePreprocessorService.StateToTensor` and `PokeDQN`.
- **Exploration:** epsilon-greedy, epsilon decays exponentially each step (`ExplorationAgent.GetEpsilon`, from `1.0` down to `0.01`) based on the trainer's global step count, not per-episode.
- **Experience storage:** experience is **not** kept only in local memory — every transition is pushed straight to **Redis** via `IExperienceRepository` (Redis Streams for raw storage + a Sorted Set for priorities), so multiple concurrent agent processes/threads all read and write the same shared pool. This is why `ExperienceReplay`/`MemoryCache`/`SumTree` (local, in-process alternatives to the same idea) exist in `PokemonRedRL.Models/Services/` but are **not currently wired up anywhere** — they read like an earlier, single-process design that was superseded by the Redis-backed repository without being deleted. Treat them as historical/unused unless you're intentionally reviving a local-replay-buffer path.
- **Prioritized replay:** priorities are derived from TD-error magnitude (`Math.Abs(tdError)`), sampled with ~70% prioritized / ~30% uniform-random mix (`ExplorationAgent.TrainWithAutoBatch`, `LoadInitialExperienceAsync`) to balance exploiting high-error transitions against avoiding overfitting to a narrow experience slice.
- **Multi-agent weight sharing:** `ParameterServer` periodically pushes/pulls the full model `state_dict` to/from a single Redis key (`DQNTrainer.SyncWithGlobalModel`), so independently-running agents converge toward one shared policy instead of training N unrelated models. `AdaptiveLRScheduler` similarly persists a shared, reward-driven learning-rate schedule in Redis so all agents adapt learning rate together based on a smoothed global reward signal (`ExplorationAgent`/`DQNTrainer.TrackEpisodeReward`).

## 3. Why the projects are separated

| Project | Why it's separate |
|---|---|
| `PokemonRedRL.DAL` | Pure data shapes (`GameState`, `GameStateResponse`, `PokemonData`) with no behavior — kept dependency-free so both the emulator layer and the RL layer can reference the same types without pulling in TorchSharp/Redis/sockets. |
| `PokemonRedRL.Utils` | Genuinely cross-cutting code with no domain logic of its own: enums shared by both the C# and Lua sides (`Buttons`, `ActionType`), JSON (de)serialization, TorchSharp tensor byte (de)serialization. Deliberately has no dependency on `Core` or `Models` so it can be referenced from anywhere without cycles. |
| `PokemonRedRL.Core` | Everything about *talking to the emulator* and turning raw state into RL-ready signals: the TCP/socket protocol, the emulator client, reward shaping, state normalization. This is the layer that would need to change if the bridge protocol changed or a different emulator/game were targeted. |
| `PokemonRedRL.Models` | Everything about *learning*: the network, the trainer, prioritized replay, Redis-backed experience/parameter storage. Deliberately emulator-agnostic — nothing in here references sockets, mGBA, or Lua. |
| `PokemonRedRL.Agent` | The composition root: wires up DI, decides how many parallel agents to run, and owns the episode loop (`ExplorationAgent`) that ties `Core` (perception/action) and `Models` (learning) together. |
| `PokemonRedRL.ControlPanel` | Windows desktop supervision and operator-selected process/window associations; training diagnostics consume its persisted manifest without depending on WPF. |
| `PokemonRedRL.Vision` | Windows-guarded native capture plus platform-independent TorchSharp/TorchVision preprocessing and per-agent frame history; S9 feeds diagnostics and the separate S11 visual/history learner. |

`PokemonRedRL.Vision.Tests` is the focused S9 xUnit project; it also checks configuration, memory-state regression, manifest persistence, and separate-process startup. S9 live evidence now includes game-only viewport inspection, lifecycle checks, a historical one-window soak, and short three/ten-window measurements with previews off/on. Actual DPI changes and longer higher-concurrency resource stability remain unverified.

This mirrors a fairly standard "ports and adapters" split: `Core` is the adapter to the outside world (emulator), `Models` is the domain/algorithm, `DAL`/`Utils` are shared primitives, `Agent` is the entry point.

## 4. The emulator bridge protocol and its constraints

- Transport: a single newline-terminated **plain-text TCP** protocol (`SocketProtocol.SendCommand`) — write a command + `\n`, read until a `\n`-terminated response. No framing beyond the newline, no binary length prefix, no authentication and no TLS. The bridge binds loopback; the optional S16 Linux forwarder exposes it only on a private container network, which must not be shared with untrusted clients.
- Commands recognized by the current authoritative Lua script (`src/mGBA-0.10.5-win64/scripts/mgba_socket.lua`): `get_state` (returns a JSON-encoded full `GameState`), one command per `Buttons` value (queues a timed button press for a fixed number of frames — see `enqueueButtonPress`/`BUTTON_PRESS_DURATION`), `ping` (health check used by `NetworkConfigFactory` to find a live mGBA instance), `disconnect`.
- Port discovery: rather than a fixed port per agent, `NetworkConfigFactory.Create()` **scans** a port range (`basePort..basePort+maxAttempts`) sending a raw `ping`/`pong` handshake to find a currently-idle, already-running mGBA instance — i.e. the operator is expected to have already launched N mGBA processes listening on sequential ports (see `launch_agents.bat`) before starting the .NET agents.
- Any change to this protocol is a two-sided change: the command vocabulary, response shape, and state fields must stay in lockstep between the C# client/serializer/DTOs and Lua bridge. Focused managed and Lua-source tests cover the correlated action/response contract; they do not establish production runtime evidence eligibility or real game transitions — see §6 and the S10 record.
- There is a single authoritative bridge script, `src/mGBA-0.10.5-win64/scripts/mgba_socket.lua`. An older, non-authoritative `src/scripts/mgba_socket.lua` variant (plain CSV protocol, no JSON, immediate non-queued button presses) previously existed alongside it and has been removed as part of the pre-overhaul cleanup — it was never loaded by any running mGBA instance in practice.

## 5. Key design tradeoffs (and why they may be worth revisiting)

- **Infrastructure config is now externalized** (resolved by S5, [docs/stories/archive/S5-docker-containerization.md](../stories/archive/S5-docker-containerization.md)): Redis address is read from `REDIS_CONNECTION`/`REDIS_HOST`/`REDIS_PORT` env vars (default `localhost:6379`), and the mGBA host is a `--host` CLI arg (default `127.0.0.1`). The backend (Redis + Agent) is containerized via `docker-compose.yml` — `docker compose up` starts both services, with the Agent connecting to Redis at `redis:6379` and mGBA on the Windows host at `host.docker.internal`.
- **Headless evaluation:** An opt-in Compose overlay builds pinned Linux mGBA and runs the existing Lua bridge behind a private TCP forwarder. A real Core client received an explicit unsupported-evidence response over the Compose network; this does not establish a Linux visual-frame path, train a learner or qualify progress.
- **Verification is focused, not comprehensive.** The solution includes automated xUnit coverage, including `PokemonRedRL.Vision.Tests` and E2 learner/reward/persistence tests. Emulator-dependent lifecycle eligibility, real progress transitions, reward-enabled resume, sustained native-memory behavior, and deployment capacity remain separate qualification gates.
- **The 14-float memory-derived vector is historical policy input.** It remains relevant to the legacy memory learner, but it is not the input contract for the S11 visual/history learner; do not treat its normalization or field set as the redesigned policy specification.

## 6. Known gaps / open questions (for future review or an AI agent to act on)

These were identified while writing this document and are recorded here rather than silently fixed, because each one changes observable behavior:

1. **`ExperienceReplay`, `MemoryCache`, `SumTree` appear unused** by the current Redis-backed data path — confirmed unused by the pre-overhaul cleanup pass; kept as-is rather than deleted, in case they become the seed of a future local-buffer optimization. Not currently wired up anywhere.
2. **`DQNTrainer.SelectAction` allocates a `new Random()` per call** — statistically harmless but wasteful and non-reproducible; consider a single shared/seedable `Random` instance if run-to-run reproducibility ever matters.
3. **Production emulator evidence remains unqualified.** Focused tests exercise managed transport/action framing and Lua-source behavior, but they do not prove a selected runtime's lifecycle attribution, eligible RAM reads, or real badge/story/completion transitions. S29 owns these gates; production rewards and termination remain disabled until they pass.

> **Fixed by the pre-overhaul cleanup task** ([docs/stories/archive/S2-pre-overhaul-cleanup.md](../stories/archive/S2-pre-overhaul-cleanup.md)): the `RewardCalculatorService` badge/level reward-shaping bug (now updates `_previousBadges`/`_previousLevels` correctly), the duplicate `IExperienceRepository` DI registration (now a single `Singleton`), the diverged `mgba_socket.lua` copy (the stale `src/scripts/mgba_socket.lua` was deleted — see §4), and the hardcoded absolute Lua path (now resolved relative to the script's own location).

## 7. Current direction and implementation boundary

The approved objective remains full-game learning from visual observations and permitted interaction history, with validated RAM restricted to environment-side progress rewards, termination and research metrics. The current implementation is partial; the work hierarchy and exact completion gates are authoritative in [WORK_ITEMS](WORK_ITEMS.md) and the [Initiative record](../initiatives/I1-computer-vision-rl-overhaul.md).

- **Desktop supervision and capture:** the WPF ControlPanel and S9 Windows capture/preprocessing pipeline exist. S9 supports diagnostics and supplies the separate S11 visual/history path. S23 delivers opt-in managed emulator startup/bootstrap and owned sessions with a manually built windowless host; that bundle is not cleared for distribution. S24 interactive embedded views remain planned; see [E3](../epics/E3-emulator-integration-runtime.md).
- **Visual learning:** S11 implements a separate temporal visual learner and online trainer using images and permitted own-action history. Its bounded CPU/pilot tests and one-step wiring smoke are not evidence of full-game learning, production capacity or completion.
- **Novelty and progress:** S12 provides an optional bounded generic image-novelty evaluator, separate from the learner. S22 defines fail-closed progress semantics and candidate reporting; production rewards and termination remain disabled pending S29 runtime/lifecycle and real-transition qualification.
- **Persistence and scale:** S13 supports compatible disabled-reward checkpoints. Reward-enabled resume remains S30 work; sustained native-memory, finite replay-capacity and partial-observability measurements remain S31 work.
- **Capture evidence:** S1 measured roughly 1 Hz for `emu:screenshot()` plus file reads versus 141–145 Hz for PrintWindow, establishing the selected OS-level capture path. These historical measurements do not establish current multi-agent training capacity or runtime/session qualification.

The selected Double DQN + Dueling + Noisy architecture and pixels/history-only actor boundary are recorded in [ADR-0002](../adr/ADR-0002-rl-algorithm-review.md) and [ADR-0005](../adr/ADR-0005-visual-policy-ram-progress-boundary.md). A short smoke or synthetic fixture cannot establish learning, eligible progress evidence or completion. Keep implementation and branch state factual and current from WORK_ITEMS; do not describe planned or active gates as delivered.

## 8. S9 Implementation Boundary

On 2026-10-30 the user explicitly accepted the remaining unexecuted verification scenarios, including live DPI transition and the longer higher-concurrency soak, and the measured capacity limitations. These remain unverified/limited results, not fabricated passes. The subsequent mandatory acceptance review records Pass with Notes; archive, commit, and merge remain separate workflow actions.

The host-local frame pipeline now has a diagnostic implementation: manifest-backed PID/HWND validation, PrintWindow with an explicit game viewport, scoped F=2 tensor preprocessing, resource/latency metrics, and optional BMP capture. The default Vision.Enabled=false path retains the existing memory learner; enabled learning is explicitly rejected until S11. Diagnostic mode branches before Redis initialization. Linux Docker builds and its unsupported-capture guard have been checked, but a full Linux training run has not.

TorchVision transforms require the separate TorchVision 0.107.0 NuGet package, contrary to S6/S7's earlier assumption that TorchSharp alone supplied them. The user-approved exception is recorded in ADR-0003. The implementation uses the approved explicit viewport fallback rather than guessing Qt renderer classes or trimming dark pixels. See the S9 plan for invocation and acceptance evidence. Three and ten simultaneous windows sustain the tested 4 Hz cadence after startup, with previews off/on. At requested 40 Hz, three workers deliver approximately 32-36 successful frames/s per slot; ten deliver approximately 13-15 and fail the 25 ms p95 target. Off-page capture and a historical one-window 30-minute soak pass. Actual DPI transitions remain unverified on the single available 100%-scale monitor. The user's later limit caps new tests at five minutes; it does not retroactively invalidate the earlier soak or silently waive the longer higher-concurrency stability gate.

S9's memory-only regression fixture intentionally preserved existing normalization exactly, including Money's current integer division. That was a compatibility boundary for S9, not a requirement to reproduce this behavior in the redesigned reward/training pipeline.

### Redesign Authority

On 2026-10-30 the user clarified that the current learner, rewards, and related logic are substantially obsolete and the project is effectively rebuilding them. Descriptions of the old implementation above explain historical behavior; they are not a specification for the new system. Do not retain old reward numbers, APIs, memory-policy behavior, or accidental constraints merely to preserve compatibility.

The active work hierarchy still separates optional visual novelty in S12 from learner/network work in S11 and other stories. S12's approved contract is implemented as a standalone generic image evaluator; it does not retrofit an old-learner training mode or feed novelty to the learner. Review any conflicting accepted ADR commitments explicitly in the architecture phase. This direction does not authorize deleting old replay, models, ROMs, saves, or runtime backups.

[ADR-0005](../adr/ADR-0005-visual-policy-ram-progress-boundary.md) supersedes ADR-0001's mandatory memory fusion and ADR-0004's semantic image-context gate. The user approved revising the affected plans on 2026-10-30: S10 owns the historical emulator contract, S22 the fail-closed progress-reward contract, S11 the visual learner and temporal history, and S13 compatible resume. E2 and these bounded learner/reward/checkpoint deliverables are integrated into I1/development. Accepted [ADR-0011](../adr/ADR-0011-versioned-visual-training-checkpoints.md) defines per-agent atomic CPU checkpoints, exact contract/ledger identity, and fresh-frame temporal warm-up. Double DQN + Dueling + Noisy Nets remains the selected starting algorithm, not a claim that four frames solve long-term partial observability. E2's replay design and bounded pilot are implemented; deployment capacity and partial-observability comparison remain S31 qualification.

The [S12 plan](../stories/archive/S12-vision-aware-reward-shaping.md) defines optional bounded generic image novelty, with no object/menu dictionary and no promise that a new UI appearance is unrewardable. Its detailed plan, signature settings, and test matrix were approved on 2026-12-27; the initial progress-reward baseline leaves novelty disabled. The implementation passed acceptance review, including a bounded live run with 240/240 successful captures. Historical v1-v3 reports remain intact, including recognition failures, the67-image development fit/two synthetic negatives, and5/5 same-run temporal agreements after69 controls. None is a production acceptance pass or a reason to continue template tuning.

Verified events are selected and weighted deliberately, not guessed from old reward formulas. Initial progress is an unpaid baseline; an achievement pays once per logical playthrough, including across reconnect/reload/resume. Levels/money/ordinary battles are metrics by default to avoid rewarding indefinite grinding. The completion predicate is separate from collecting all badges. Current Lua HP/level/battle evidence has known faults and must be validated before reward use. Sparse progress rewards may still be hard to learn; actual achievement curves and completion must be measured, not inferred from reward totals or a short smoke test.

S12 provides a bounded generic novelty session and standalone evaluator, separate from learner/reward composition and gameplay operations. S9 capture and platform/config guards remain. S11 implements the visual learner and S22 the fail-closed progress-reward contract; production reward and termination use remains gated by S29. Preserve existing data and use WORK_ITEMS as the canonical source for current status and next work.

## 9. Where to go next

- S23's managed windowless host serves agents 160x144 RGB frames over a
  per-slot named pipe instead of window capture. It supports GB only, allows
  only the reviewed bridge script, and must be built locally.
- File-by-file structure: [docs/CODEBASE_MAP.md](CODEBASE_MAP.md).
- Repo-wide conventions and the plan → review → implement → review → commit workflow: [.github/copilot-instructions.md](../../../.github/copilot-instructions.md).
- Historical record of *this* refactor/documentation pass, including what was and wasn't changed and why: [docs/stories/archive/S0-repo-refactor-project-overview.md](../stories/archive/S0-repo-refactor-project-overview.md).
- Initiative and Epic/story breakdown of the computer-vision + RL overhaul described in §7: [docs/initiatives/I1-computer-vision-rl-overhaul.md](../initiatives/I1-computer-vision-rl-overhaul.md).
