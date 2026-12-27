# ADR-0004: Learner-Independent Visual Reward Contract

**ID:** ADR-0004
**Date:** 2026-10-30
**Status:** Superseded
**Supersedes:** None
**Superseded by:** [ADR-0005](ADR-0005-visual-policy-ram-progress-boundary.md)
**Complements:** [ADR-0001](ADR-0001-vision-representation.md), [ADR-0003](ADR-0003-vision-frame-pipeline.md)
**Story:** [S12](../stories/archive/S12-vision-aware-reward-shaping.md)
**Decision approval:** 2026-10-30 - user approved the presented architecture and creation of this record

## Supersession (2026-10-30)

The user approved a visual policy with RAM-backed environment progress evaluation and no mandatory game-specific image recognizer. ADR-0005 replaces the semantic World/Menu/Battle gate with optional generic novelty and carries forward useful bounded-credit, ownership, identity and lifecycle safeguards. The original approved decision below and all v1-v3 evidence remain historical, not current implementation instructions.

## Context

The user explicitly clarified that current training, rewards, and related code are substantially obsolete. S12 must deliver the new visual-reward contract, not preserve old formulas or retrofit an old-policy training mode. The approved plan requires bounded novelty, conservative visual context recognition, explicit lifecycle/decision attribution, and standalone verification without S11 or Redis.

ADR-0001 governs policy representation and historical disabled-path compatibility. ADR-0003 delivered capture and diagnostics in S9 without changing that learner. Neither legacy reward parity nor the current calculator interface is an acceptance oracle for the new S12 component. This record adds a distinct component/evaluator contract; it does not replace the policy tensor representation or reopen the RL algorithm decision.

## Invariants and Seed Facts

### Invariants

- Recognition and scoring do not depend on a learner, Redis, Lua commands, the old calculator, or a particular policy tensor.
- Credits are finite nonnegative integers. Each eligible scene earns at most once under the supported signature policy; each decision can debit the budget at most once.
- History, candidate state, and budget have one per-agent, per-run owner. Episode reset, capture recovery, and source/geometry changes do not replenish the budget or erase remembered scenes.
- The disabled component contributes zero and constructs/calls no capture provider. An unsupported or ambiguous observation never becomes a positive reward through fallback behavior.
- Captured pixels retain S9's exact slot binding, explicit viewport, platform guard, and native cleanup guarantees. No background queue, guessed viewport, or substituted window is introduced.
- Old replay, models, ROMs, saves, and runtime backups are not migrated, reset, or deleted for S12 verification.

### Seed Facts

- The current calculator, ExplorationAgent signature, ModelExperience fields, normalization constants, and STATUS output describe existing implementation, not requirements for the new reward contract.
- S9 already provides owned RGB frames, source identity, dimensions, timestamp metadata, unavailable results, and scoped capture. Its policy preprocessing need not run for reward analysis.
- Agent currently guards enabled learning until S11 and branches into diagnostics before Redis/learner initialization. The standalone evaluator should reuse that early-routing boundary, not the old training loop.

## Decision

### Components and Dependencies

Keep the visual context/profile logic, deterministic signature calculation, result contract, and VisualRewardSession in PokemonRedRL.Vision. Use the existing Agent as a host for a standalone visual-reward evaluator, routed before host/Redis/learner construction. Use the existing Vision.Tests project for pure, fake-consumer, and startup checks. No new project or production package is required by this decision.

```mermaid
flowchart LR
    ID[Validated S9 slot and viewport] --> RGB[Owned RGB observation]
    RGB --> CTX[Evidence-backed context profile]
    CTX --> SESSION[Scoped visual reward session]
    SESSION --> RESULT[Versioned result and integer credits]
    RESULT --> EVAL[Standalone evaluator]
    RESULT -. future integration .-> TRAIN[Redesigned reward/training consumer]
```

The session is single-owner and processes requests serially. It must not be a mutable singleton shared across agents. The host owns the capture provider and session lifetime; the session retains only bounded signature/scalar state, not RGB images, native handles, or policy tensors.

### Observation and Result Contract

A request carries RunId, EpisodeId, a strictly increasing run-scoped DecisionId, and the capture result. A successful frame supplies its source identity and geometry through the existing frame contract. IDs are explicit attribution supplied by the consumer; timestamp metadata and nonuniform pixels are not proof of emulator-frame freshness.

A result carries the same attribution, ContractVersion, ProfileVersion/settings identity, Context (World, Menu, Battle, or Unknown), nonnegative integer Credits, a machine-readable Reason, and RemainingCredits. Diagnostic totals use these units, not an implicit conversion to the old float reward scale.

- A repeated or older DecisionId returns zero with Duplicate/Stale reason, does not capture/process again, and does not debit or add history. This is payout suppression, not replay of the original positive result.
- The evaluator checks request ownership/decision eligibility against the session before invoking IFrameProvider. Host and session are serial and single-owner; the session validates again when accepting the capture result. Supplying an already captured frame directly to the pure contract cannot retroactively prevent external capture, so the no-extra-capture assertion belongs at the evaluator boundary.
- Validate run/episode ownership before mutating session state. Wrong-run or retired-episode input is rejected without changing the current run's ledger or budget.
- An accepted new decision consumes its ID even if its observation is unavailable. Retrying that ID cannot create a later payout. The consumer must issue a new decision for a new observation.
- Episode transitions are explicit; DecisionId does not restart at an episode boundary. Profile/settings are fixed for a run. Reconfiguration needs a new explicitly created run, never an implicit reset on capture recovery.
- Cancellation must not partially debit credits. Invalid configuration is rejected before capture. Disabled composition uses a zero-result path without constructing the real capture/analysis services.

The future trainer owns deliberate conversion/weighting of credits and reward-version/store isolation. It must not accidentally add a returned positive result twice or mix incompatible reward objectives. This ADR does not prescribe today's replay field or a legacy API wrapper.

### Context and Perceptual Signature

Use a versioned support profile with explicit reference layout, approved context cues, image regions/masks, and labelled fixture IDs. World requires positive evidence; Menu/Battle conflicts, unsupported layouts, and ambiguous detections return Unknown. RAM can corroborate manual labels but is not the visual classifier.

Use a deterministic 64-bit difference hash: an approved stable image region is reduced to 9 by 8 luminance samples, then adjacent horizontal comparisons form 64 bits. Exact RGB-to-luminance, sampling/tie behavior, masks, and cue thresholds must be frozen with the profile and independently checkable golden fixtures before detector implementation. Do not select or tune these against held-out acceptance images.

Approved starting parameters are StabilityObservations=3, CandidateDistanceBits=3, and FamiliarDistanceBits=6. Candidate comparisons use a fixed candidate anchor, not a rolling anchor that can drift indefinitely. A supported World scene becomes eligible only after three consecutive valid observations within three bits of that anchor. A distance of six or fewer bits to any remembered representative means familiar; a new scene must be farther from every representative.

These are deterministic starting rules, not measured recognition accuracy or proof of game progress. Real labelled/held-out fixtures must validate them. Failed acceptance requires an explicit profile/decision revision, not relabelled tests or silent threshold changes.

### Ledger, Credits, and Lifecycle

Default settings: MaxStepCredits=1, MaxRunCredits=256, MaxSeenScenes=4096. Use integer credit/budget arithmetic; issue at most the lesser of the step limit and remaining budget. Validate positive limits and supported ranges before capture; subtraction is checked so the budget cannot underflow. These units do not calibrate or freeze the future overall reward function, which may contain separate signed components.

The ledger remembers all accepted stable scene representatives, including a no-payout initial/recovery baseline, not just paid scenes. Retaining that baseline prevents A-B-A from rewarding the initial A on return. Do not evict remembered representatives, namespace them by a new HWND to bypass suppression, or clear them on BeginEpisode.

| Event | Temporal state | Ledger and budget | Credits |
|---|---|---|---|
| Explicit new run | Empty; needs priming | New bounded ledger and configured budget | 0 until primed |
| First stable eligible scene | Prime without payout | Remember representative if capacity allows | 0 |
| Stable unfamiliar World scene | Eligible | Remember before issuing; debit at most once | Bounded positive credits |
| Familiar scene or insufficient stability | No new payout eligibility | Preserve remembered scenes and budget | 0 |
| Menu, Battle, Unknown, unavailable capture, or source/geometry discontinuity | Clear candidate; require fresh no-payout priming | Preserve ledger and remaining budget | 0 |
| Explicit next episode | Clear candidate; require fresh no-payout priming | Preserve ledger and remaining budget | 0 |
| Duplicate/stale/wrong-owner request | No reward-state advancement | No mutation | 0 or explicit ownership rejection |
| Ledger or budget exhausted | Suppress new novelty | No eviction/refill; retain attribution | 0 |

Allocation/validation must complete before committing a debit. The session returns suppression reasons so callers can distinguish Unknown, Priming, Familiar, Unstable, Unavailable, HistoryFull, BudgetExhausted, and duplicate/stale input. Total retained signatures never exceed the configured capacity. Familiarity lookup may scan that finite ledger; no unbounded image cache is justified.

### Standalone Configuration and Deployment

Add a distinct explicit visual-reward evaluation mode in Agent, mutually exclusive with S9 frame diagnostics and ordinary training. Require Vision.Enabled=true, an interactive Windows host, an absolute manifest path, explicit slot/index/host/port, a verified game viewport, and a validated supported profile. Reject inconsistent modes/settings before native work and before Redis or trainer construction. Do not relax the ordinary enabled-learning guard merely to demonstrate S12.

Pure context/signature/session/fake-consumer tests remain platform independent. Existing disabled Linux startup and frame diagnostics remain usable; an enabled native evaluator on an unsupported platform fails clearly. Additive CLI/configuration must not silently reinterpret existing options.

Emit a separate machine-readable visual-reward result stream with the versioned attribution and suppression reasons, plus requested/completed/failed samples and bounded resource/latency metrics. Existing training telemetry is not a consumer of this new contract by default. Evaluation does not issue game actions or read/write training stores. It is not evidence that shaped learning improves completion rate.

Live checks start at 4 Hz for 60 seconds with only diagnostic-owned processes/resources. Enforce the user's five-minute test limit through an external process deadline; synchronous PrintWindow still cannot promise safe forced cancellation inside a blocked native call. Do not close the user's emulator or modify its working save/config for verification.

### Scope of Earlier ADRs

ADR-0001's legacy parity requirements and ADR-0003's unchanged-learner/reward guarantee document the S7/S9 delivery boundary. They do not require the redesigned S12 contract to wrap old formulas or use an old-policy training mode. The existing policy representation, capture/preprocessing interfaces, and ordinary-learning guard are not replaced here. Add dated scope clarifications and links to this record; keep the older ADRs Accepted because this decision complements rather than replaces their representation/capture decisions. A future change to those actual decisions must use the normal supersession workflow.

## Alternatives Considered

- Wrap the old calculator or enable old-policy visual-reward training: rejected because the user explicitly rejected treating obsolete behavior as the new specification and it introduces avoidable trainer/store dependencies.
- Learned encoder/embedding novelty: deferred because it couples reward validation to a learned representation, training, calibration, and dependencies outside S12.
- Floating-point payout/budget arithmetic: rejected for the component ledger because integer credits provide an exact, auditable debit; the future learning scale remains a consumer decision.
- Rolling/LRU history or adjacent-frame-only novelty: rejected because eviction, animation, and A-B-A can repay known scenes. A hard capacity can suppress useful novelty, but is bounded and auditable.
- Default World classification or guessed masks: rejected because uncertain recognition would silently authorize payouts. Unknown is conservative and must be measured, not hidden.
- New executable/project or ControlPanel-hosted evaluation: unnecessary; reuse Agent's early diagnostic boundary without WPF or extra transport.

## Consequences, Risks, and Migration

This gives S11 or an approved future consumer an explicit component contract without implementing that consumer now. Hash collisions and conservative context coverage may suppress useful novelty. Distinct supported animation variants and held-out World scenes need evidence; a finite budget bounds damage but does not prove that the scorer cannot be exploited outside supported cases.

No old replay/model data is automatically compatible. The future consumer must select a deliberate reward version and isolated experiment; S12 only records that handoff. No Redis schema/migration, ROM/save deletion, or old-model conversion is authorized.

The approved architecture still needs a reviewed support profile and a risk-based verification matrix. The exact visual cues/masks/golden data are an explicit input gate, not permission to invent labels or report synthetic-only recognition as live coverage. Record fixture provenance, use a hold-out set, and obtain an explicit review disposition for missing evidence. Do not inherit S9's waivers.

Implement only after the remaining verification/build gates. Update producer, result consumer, tests, and mode validation together; update the map for actual added source/fixture files. This record describes an approved target architecture, not implemented runtime capability.