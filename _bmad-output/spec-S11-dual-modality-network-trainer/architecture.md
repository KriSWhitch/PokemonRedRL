# S11 Architecture Proposal

**Status:** Accepted — architecture decisions approved 2026-12-28
**Parent:** [Approved S11 specification](spec-S11-dual-modality-network-trainer.md)
**Decision altitude:** Agent, Vision, Models, and Redis component boundaries
**Decision record:** [ADR-0010](../../docs/adr/ADR-0010-visual-temporal-dqn-bounded-replay.md)

## Evidence and Known State

- [ADR-0005](../../docs/adr/ADR-0005-visual-policy-ram-progress-boundary.md#L20-L23) requires visual observations and permitted own-action history at the actor, rejects RAM fallback on capture failure, and says S9's two-frame stack is not long-term memory ([context](../../docs/adr/ADR-0005-visual-policy-ram-progress-boundary.md#L46-L48)).
- [ADR-0002](../../docs/adr/ADR-0002-rl-algorithm-review.md#L46-L46) selects Double DQN + Dueling Heads + Noisy Nets; it defers n-step returns and rejects PPO ([alternatives](../../docs/adr/ADR-0002-rl-algorithm-review.md#L120-L136)).
- [ADR-0003](../../docs/adr/ADR-0003-vision-frame-pipeline.md#L43-L43) and [its reset contract](../../docs/adr/ADR-0003-vision-frame-pipeline.md#L66-L66) define host-local capture, per-agent ownership, warm-up, and reset on capture/identity/geometry failure. `VisionPreprocessorService.Process` currently resets and returns `null` on capture failure, resets on identity/geometry change, and emits the previous/current normalized `[2,84,84]` stack after warm-up ([implementation](../../src/PokemonRedRL.Vision/VisionPreprocessorService.cs#L19-L45)).
- [ADR-0009](../../docs/adr/ADR-0009-atomic-progress-reward-commits.md#L33-L33) and [S22's acceptance boundary](../../docs/stories/archive/S22-verified-progress-rewards.md#L23-L23) keep unknown replay ineligible and require `DisabledZero` experiences to have `Reward = 0` and `Done = false`. S10 runtime/lifecycle eligibility and actual transitions remain unqualified ([ADR-0009 context](../../docs/adr/ADR-0009-atomic-progress-reward-commits.md#L14-L14)).
- [E2](../../docs/epics/archive/E2-rl-training-and-models.md#success-signals) requires a measured 10-agent storage workload before choosing replay representation; [S11's done signal](../../docs/epics/archive/E2-rl-training-and-models.md#child-user-stories) also requires temporal/reset tests, actor isolation, actual parameter updates, deterministic evaluation, and no silent embedding substitution.
- [`RedisConfig.MaxStreamLength`](../../src/PokemonRedRL.Models/Configuration/RedisConfig.cs#L12-L12) is `1,000,000`; [`RedisExperienceRepository.AddAsync`](../../src/PokemonRedRL.Models/Services/RedisExperienceRepository.cs#L102-L118) appends a stream entry and then adds a priority index entry without a byte limit or append-time trim. [`ModelExperience`](../../src/PokemonRedRL.Models/Experience/ModelExperience.cs#L24-L39) versions reward provenance but not observation/action schemas. None proves a finite visual replay budget.

No visual replay bytes-per-record, Redis `MEMORY USAGE`, 10-agent capacity, quantization test, or S11 live training result has been measured in this architecture phase. The numeric deployment Redis budget is not present in the repository context and is not inferred here.

## Invariants

- Only pixels and permitted own-action history enter the visual actor, its temporal state, or model-accessible replay. RAM, reward ledger, progress evidence, achievement IDs, privileged labels, and progress metrics stay environment-side.
- Missing/invalid visual input never switches an enabled visual policy to the historical RAM learner.
- Production reward and `Done` remain disabled for unqualified S10 evidence. Current visual training admits only explicit `DisabledZero` records; synthetic qualified fixtures do not enable production use.
- Legacy replay and model keys remain untouched and are never sampled or loaded by the S11 visual model.
- Reuse S9 capture identity, platform, ownership, and disposal contracts. Keep TorchSharp/TorchVision and the existing TCP protocol; add no production package or emulator command.
- Per-agent observation history and learner state are scoped to one agent; Redis remains shared infrastructure.

## Recommended Decisions

### D1 — Bounded observation and temporal state

Use a stateless fixed window of the **four most recent unique 84×84 grayscale frames** plus the **four most recent executed actions**. Encode action history separately from image channels and include validity bits for the initial, partially filled history. The CNN receives `[batch, 4, 84, 84]`; the action-history encoding joins the visual embedding before the Q heads.

Reuse S9 preprocessing. On its first ready `[previous,current]` result, seed the window with both distinct frames; on later results, append only the newest frame. Do not repeat frames to fill history. The agent performs no policy action until four unique frames and a valid S9 capture are available. Reset both windows at episode start, capture failure, source/geometry change, or agent-scope disposal.

This is a deliberately bounded starting context that keeps DQN replay feed-forward and avoids recurrent hidden-state burn-in. It does not prove that four frames/actions solve Pokémon Red's partial observability; longer memory or a recurrent model requires measured evidence and a separately reviewed change.

### D2 — Visual DQN and evaluation lifecycle

Add a visual DQN path with a trainable CNN, an action-history feature path, Dueling value/advantage heads, and NoisyLinear exploration as selected by ADR-0002. Keep one-step Double DQN targets and the existing target-network concept. Do not add PPO, n-step returns, a privileged critic, or a RAM feature branch.

Evaluation uses the same versioned visual observation, disables NoisyNet noise and gradients, and does not write replay or optimizer state. Training, target-network synchronization, and noise reset have explicit per-agent ownership. S13 remains responsible for checkpoint persistence; S11 records only the observation/action version and temporal-state compatibility contract.

The approved S11 runtime target is CPU; the trainer must not auto-select CUDA. GPU runtime remains unqualified and requires a separately reviewed change.

### D3 — Replay schema and model isolation

Introduce a typed `VisualExperienceV1` contract rather than interpreting legacy `ModelExperience.StateBytes` as an image. Store four current grayscale frames, one next grayscale frame, the four-action history and its validity mask, selected action, scalar reward, nonterminal flag, priority/ID, and explicit observation, action-set, and reward-contract versions. Reconstruct the next frame window by shifting the current window and appending the next frame; reconstruct next action history and validity mask by shifting and appending the selected action. This stores five unique frames per transition rather than duplicating both four-frame windows.

Quantize resized grayscale pixels to `uint8` for replay and convert to normalized float32 at inference/training time. The mathematical worst-case quantization error is at most `1/255` in normalized `[-1,1]` space; this is a bound from uniform 8-bit quantization, not a measured S9 comparison. Add a pixel/tensor round-trip test with that oracle. If the test exceeds the bound, stop and revise the representation; do not silently switch to embeddings.

Use a distinct key namespace under the configured Redis prefix, for example `s11:visual:v1:`, and a distinct versioned model-parameter key. Reject missing/unknown observation or action versions before sampling into the trainer. Do not import, delete, relabel, or rewrite old memory replay/model data.

The current production writer accepts only `DisabledZero` visual records (`Reward = 0`, `Done = false`). The versioned record retains a reward-contract field so a future qualified S22 integration can be reviewed, but no positive reward producer or progress-based termination is registered now. S22 candidate commits and synthetic fixtures are not S11 production training inputs.

### D4 — Finite shared replay budget

Require a positive deployment setting named `S11_REPLAY_BUDGET_BYTES`; there is no implicit repository default. Missing/invalid budget prevents S11 training startup. The configured value is a global bound for the shared S11 visual replay and its priority index, not a claim about total Redis capacity.

Before enabling storage, use an isolated disposable Redis Stack instance and synthetic fixed-shape records to measure serialized payload size and actual key memory, including stream and priority-index overhead. Record sample count, per-record distribution, and the observed upper envelope. Derive a strict retained-record cap from that measured envelope and the configured byte budget, then verify the cap under concurrent 10-agent writes. The stream and priority index must be trimmed/reconciled together; treat the stream as authoritative and the priority index as rebuildable. Validate key types before mutation, surface partial-write errors, and pause S11 sampling until the index is reconciled rather than assuming Redis/Lua operations roll back.

No production deployment byte budget or sustained 10-agent capacity is established. A follow-up isolated CPU pilot selected a **2,000,000-byte** cap for a bounded 10-agent workload: ten independent OS processes each appended 50 transitions and completed 50 32-record minibatch updates. Of 564 offered transitions, 48 remained at **1,999,800 bytes** after about **70.6 seconds**, leaving 200 bytes under the test cap. This measured run demonstrates bounded workload operation, not a useful deployment replay horizon or production capacity. Deployment horizon, arrival rate, and representative memory distribution remain required.

### D5 — Runtime composition and failure behavior

Keep the S11 visual history and learner scoped per `ExplorationAgent`; keep the Redis replay repository shared. `Vision.Enabled=true` selects the visual route and requires a valid S9 capture association. `Vision.Enabled=false` may retain the existing memory-only path as an explicit historical mode, but it is never a fallback from the visual route and its replay/model keys are isolated from S11.

Warm-up, capture failure, identity mismatch, or unsupported platform pauses/fails the visual step explicitly. It creates no replacement RAM observation, reward, or successful terminal transition. Infrastructure failure and a configured step-limit truncation are not game completion; while rewards remain `DisabledZero`, persisted visual transitions remain nonterminal.

## Data Flow

```mermaid
flowchart LR
    CAP["S9 capture + preprocessing"] --> HIST["Scoped 4-frame / 4-action window"]
    HIST --> POLICY["Visual Double DQN<br/>Dueling + Noisy heads"]
    POLICY --> ACT["Button action"]
    ACT --> CAP
    HIST --> EXP["VisualExperienceV1<br/>versioned transition"]
    EXP --> REPLAY["Bounded S11 Redis replay"]
    REPLAY --> TRAIN["Online update / isolated evaluation"]
    TRAIN --> POLICY
    RAM["S10 candidate evidence"] -. "not eligible" .-> REWARD["S22 production reward disabled"]
    REWARD --> METRICS["Separate progress / reward / loss metrics"]
    TRAIN --> METRICS
```

## Alternatives and Trade-offs

| Alternative | Why not selected for S11 |
|---|---|
| LSTM/recurrent DQN with contiguous sequence replay and burn-in | Better potential long-horizon memory, but adds recurrent-state replay, reset/burn-in rules, training cost, and S13 checkpoint coupling; no measured advantage exists for this project yet. |
| Persist float32 windows | Preserves S9 values exactly but stores four times as many pixel bytes as uint8 before serializer/index overhead; retain as the fallback only if the quantization oracle fails or approved learning evidence requires it. |
| Cached/frozen embeddings | Smaller records, but may freeze the trainable encoder or mix encoder versions; rejected unless a separate gradient/version-valid design is approved. |
| Reuse legacy Redis replay/model keys | Rejected because existing records represent a different 14-value actor and have no visual observation/action version. |
| RAM policy fallback after capture failure | Rejected by ADR-0005; turns a missing visual input into a different policy and invalidates actor-isolation guarantees. |

## Verification Required Before Acceptance

1. Unit tests: unique chronological frame warm-up; action-history mask/shift; reset on episode, capture error, identity/geometry change; independent agent scopes; explicit unavailable result; quantization round trip within `1/255`.
2. Contract tests: RAM/reward/ledger perturbations do not change actor inputs/actions; unknown observation/action/reward versions never reach trainer; legacy data stays unchanged and is not read by S11; `DisabledZero` requires zero reward and `Done=false`.
3. Learner tests: synthetic eligible batch changes model parameters; evaluation is repeatable with no gradient, optimizer/replay mutation, or NoisyNet noise; tensor/native resources dispose on success/failure.
4. Redis integration checks: run only against disposable Redis Stack with unique test keys; measure serialized bytes and actual key memory, test shared cap and priority-index consistency under concurrent inserts/eviction/rebuild, and validate the bounded 2,000,000-byte CPU pilot scenario. Deployment capacity still requires a separately measured replay horizon and workload.
5. Build the solution and focused tests. A separately authorized one-step isolated mGBA smoke verified capture, one action, one nonterminal `DisabledZero` transition, and one CPU update while asserting no RAM-state or S10 progress-evidence read. This is wiring evidence only; it cannot qualify S10 or prove rewards, game completion, convergence, or sustained 10-agent capacity.

## Approval Outcome and Unresolved Evidence

The user approved D1–D5 on 2026-12-28; [ADR-0010](../../docs/adr/ADR-0010-visual-temporal-dqn-bounded-replay.md) records the accepted decisions. `S11_REPLAY_BUDGET_BYTES` remains a required deployment input; the 2,000,000-byte value is selected only for the bounded CPU pilot scenario and is not a production default. Isolated Redis measurements, the 10-process workload, and their limits are recorded in [verification results](verification.md). They do not establish a deployment replay horizon or sustained capacity. The authorized one-step isolated mGBA smoke completed, but does not qualify S10 or enable production rewards/termination. This decision does not authorize replay/model migration.
