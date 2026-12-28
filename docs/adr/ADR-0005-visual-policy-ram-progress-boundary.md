# ADR-0005: Visual Policy and RAM Progress Boundary

**ID:** ADR-0005
**Date:** 2026-10-30
**Status:** Accepted
**Supersedes:** [ADR-0001](ADR-0001-vision-representation.md), [ADR-0004](ADR-0004-visual-reward-contract.md)
**Superseded by:** None
**Complements:** [ADR-0002](ADR-0002-rl-algorithm-review.md), [ADR-0003](ADR-0003-vision-frame-pipeline.md)
**Scope:** I1, E1/E2/E3; S10, S11, S12, S13, S22
**Decision approval:** 2026-10-30 - user approved the proposed visual/history policy with RAM-backed progress rewards and authorized revising the affected records. Detailed revised story plans still require approval before build.

## Context and Constraints

The goal is an agent learning to complete Pokemon Red through visual interaction, not a policy supplied with coordinates, HP, map IDs or story flags. The user explicitly permits RAM to measure achievements and provide rewards. These are different channels: policy observation versus environment evaluation. Previous14-feature fusion and mandatory World/Menu/Battle recognition no longer fit that goal.

S9 provides completed capture/preprocessing infrastructure. S12's unimplemented v1-v3 recognizers are retained as historical experiments, not promoted to runtime requirements. Legacy Lua reads already produced implausible party values and a stale battle flag; successful JSON parsing does not establish semantic truth. No ROM addresses, event catalog or reward weights are accepted by this boundary decision.

## Invariants and Seed Facts

- The actor and its temporal state receive images and permitted own-action history only. No RAM-derived auxiliary labels, critic inputs or progress features are introduced implicitly.
- Validated RAM may drive environment reward, termination and access-separated research metrics. Scalar rewards train value estimates; episode termination controls lifecycle. Neither becomes an extra policy observation/history feature by default.
- Hold actor observations/history/model state fixed: changing RAM must not change serialized actor inputs or deterministic evaluation actions. Inspect replay observation schemas as well as forward arguments; a naming convention alone is insufficient isolation.
- Observation capture failure never switches action selection to a RAM policy. Pause/truncate/fail behavior must be explicit in S11 and must distinguish infrastructure failure from game completion.
- Existing ROMs, saves, models, replay, backups and completed story records are preserved. Incompatible experiments are version-isolated, not automatically migrated or deleted.
- S9 slot/viewport identity, native ownership, platform guards and existing enabled-learning rejection remain until S11 deliberately replaces its route after approved design/build. A direction change is not a live implementation.

## Decision

```mermaid
flowchart LR
    GAME[mGBA] --> CAP[S9 image capture]
    CAP --> OBS[Images and own-action history]
    OBS --> ACTOR[S11 visual policy with temporal context]
    ACTOR --> BUTTONS[Existing button control]
    BUTTONS --> GAME
    GAME --> RAM[S10 validated ROM-specific evidence]
    RAM --> EVAL[S22 progress ledger and environment reward]
    EVAL --> TARGET[S11 training reward and episode lifecycle]
    RAM --> METRICS[Access-separated research metrics]
    CAP -. optional .-> NOVELTY[S12 bounded generic novelty]
    NOVELTY -. explicit composition .-> TARGET
```

### Visual Policy and Temporal Context

S11 replaces mandatory CNN+14-RAM fusion with a visual policy and explicitly designed temporal context. Reuse S9's84x84 grayscale preprocessing and current two-frame output as available infrastructure, not proof of long-term memory. S11 must choose and test bounded observation/action history or recurrent state, sequence sampling/burn-in if needed, reset behavior and checkpoint/evaluation semantics. Recurrent cell type, history length and tensor sizes are not silently fixed here.

Double DQN + Dueling Heads + Noisy Nets remains the ADR-0002 starting learner. This decision does not choose PPO or claim that short-frame DQN solves partial observability. S11 must reconcile the selected algorithm with temporal replay and measure resources; an algorithm replacement requires a further explicit decision. Earlier dual-modality VRAM estimates are historical, not capacity evidence for the revised design.

### Verified RAM and Progress Rewards

S10 owns ROM/version identity, command/response framing, read definitions and evidence freshness/validity semantics. Validate selected fields using known before/after game transitions and independent references for the pinned ROM. If a necessary field is wrong, repair both sides of the bridge with focused tests; do not guess an address or equate schema validity with accuracy. Screen and RAM reads are not atomic.

S22 consumes this evidence without depending on the learner. It defines a versioned selected milestone catalog, each of eight badges, a separate verified completion condition, exact reward weights/limits and attribution. Do not equate eight badges with completed Elite Four/Champion progression. Initial observed achievements establish an unpaid baseline; new confirmed achievements pay once per logical playthrough. Repeated/stale reads, capture/reconnect recovery and loading earlier state must not repay an achievement already credited in that playthrough. Legitimately new playthroughs are explicit, not inferred from a falling counter. Invalid/missing evidence cannot fabricate reward or successful termination; whether training pauses or continues without a component is an explicit integration policy.

Levels, HP, money, ordinary repeated battles and coordinates are metrics by default, not an unlimited grinding incentive. No complete walkthrough, automatic action advice, hand-labelled object vocabulary or model-accessible event ID is required. Sparse rewards can still fail to teach the full game; measure achievement curves, exploration and time-to-milestone rather than treating reward totals alone as success.

### Optional Generic Novelty

S12 is a learner-independent optional auxiliary, disabled by default for the first progress-reward baseline. It consumes images without RAM or hand-authored game templates and reports generic stable visual novelty, not World/Menu/Battle, meaningful story advancement or controllability. Changes in UI/animation can earn a first bonus; deterministic stability, retained signatures and a hard budget limit exposure but do not prove semantic anti-farming.

Carry forward the useful ADR-0004 component safeguards: integer bounded credits, single-owner serial run/episode/decision attribution, duplicate/stale rejection before capture at the host and again at acceptance, atomic debit, a non-evicting finite signature ledger, unpaid initial/recovery priming, retained budget/history across episodes/outages/source changes, disabled no-capture behavior and standalone evaluation without Redis/trainer. Replace the semantic context field with technical observation/suppression status. No old profile/template is an implicit successor default. The revised S12 plan governs detailed tests/settings; its plan, component settings, and verification matrix were approved on 2026-12-27, with implementation and acceptance status tracked in WORK_ITEMS.md.

S11 owns explicit reward composition/weighting and logs progress and novelty separately. S22 is its progress-objective prerequisite; optional S12 is not. A positive intrinsic score is never evidence of a badge or completed game.

### Persistence, Runtime and Verification

S13 stores compatible model/optimizer/exploration/RNG metadata as applicable, observation/action/reward versions, training counters and logical-playthrough ledger linkage. Resume must restore or explicitly re-prime temporal state and cannot mint achievement rewards. Old memory-policy replay and weights are not silently compatible with the new visual policy.

Keep Redis and TorchSharp; no new package, emulator launcher, branch operation or data migration is authorized here. Trainable visual encoders normally require replay observations or a justified gradient-valid representation; old cached embeddings cannot silently freeze learning or mix encoder versions. S11 measures storage for a finite budget and proposes a coherent bounded strategy.

Required future checks include actor RAM-perturbation isolation, invalid and repeated event evidence, initial baselines, eight-badge identity/completion separation, recovery/reload/resume, actual parameter updates, evaluation without learning, temporal-state boundaries, and measured resource cleanup. New test/live commands remain below five minutes. A bounded training smoke proves wiring/updates, not convergence or full-game capability; longer research runs need separate authorization.

## Alternatives Considered

- Keep14 RAM policy features: easier numerical access, but violates the approved visual-learning objective.
- Ban RAM everywhere: stricter pixels-only environment, but makes sparse achievement evaluation depend on unnecessary OCR/manual game recognition. Not required by the user.
- Expand v3's game-specific recognizer: rejected as the target because hand-authored semantics and fixture fitting distract from learning and progress evaluation.
- Reward only final completion: minimal specification but too sparse to assume practical learning. Use a reviewed milestone catalog and measure effectiveness.
- Reward levels/money/repeated battles freely: risks an agent learning to grind rather than complete the game; defer any such term to an explicit ablation/design decision.

## Consequences and Migration

The user-approved scope correction updates I1/E1/E2/E3, allocates S22, and revises S12 without implementing or reopening completed stories. ADR-0001 and ADR-0004 remain in place as superseded history; ADR-0003 capture and ADR-0002 learner choice remain current with dated scope clarifications. Reuse compatible capture/normalization and component invariants, not superseded fusion/context requirements.

Priority delivery is S10 -> S22 -> S11 -> S13, with optional S12 independently planned. New story branches are created only by start-flow on the correct parent; do not switch/stash/commit this dirty S12 branch automatically. Approve detailed plans and execute the normal build/review gates before claiming runtime capability.