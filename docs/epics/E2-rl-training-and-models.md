# Epic E2: RL Training and Models

**ID:** E2
**Parent Initiative:** [Computer-Vision + RL Overhaul](../initiatives/I1-computer-vision-rl-overhaul.md)
**Tracking:** See [Work Items Registry](../WORK_ITEMS.md) for status, branch, dependencies, and next work.

## Outcome

Implement visual learning with temporal context, environment-side verified progress rewards, measurable storage costs and recoverable checkpoints. The user approved replacing policy RAM fusion with pixels/history on2026-10-30. This changes future S11, not the historical completion of S7/S8/S9.

## Success Signals

- Action selection uses images and permitted own history only; changing environment RAM with identical actor inputs cannot change deterministic action outputs. No privileged critic/auxiliary target is introduced implicitly.
- S22 emits verified, versioned progress rewards; the trainer performs real online updates and reports badges, milestones and completion separately from optional novelty and training loss.
- Double DQN + Dueling + Noisy Nets remains the selected starting learner, not an already implemented visual/memory solution. S11 must settle temporal memory/replay boundaries and measure partial-observability behavior before build; any algorithm replacement needs its own decision.
- Redis storage impact is measured against the 10-agent workload before choosing raw-frame or embedding persistence.
- Checkpoints can be saved, identified, and resumed with relevant training metadata.

## Child User Stories

| ID | User Story | Intent | Done Signal |
|---|---|---|---|
| S8 | [Select RL algorithm](../stories/archive/S8-rl-algorithm-review.md) | Compare candidate algorithms against data reuse, Redis, and compute constraints. | ADR records Double DQN + Dueling Heads + Noisy Nets, rejected/deferred alternatives, and the VRAM estimate. The estimate is theoretical; S11 owns runtime validation. |
| S22 | Verified progress rewards | Convert validated S10 RAM evidence into environment-side badge, selected story milestone and completion rewards without leaking it to the policy. | Pin ROM/read-map and event-catalog versions; verify all eight badge identities and a completion predicate independently of badge count. Each selected milestone pays once per logical playthrough; initial pre-existing progress pays zero; repeated/stale/invalid reads, recovery/reload and incompatible resume cannot fabricate reward. Exact weights, finite limits, event list and any signed failure terms require plan approval; levels/money/repeat battles are metrics by default. No trainer or RAM repair by guesswork. |
| S11 | Visual policy and online trainer | Build the selected learner using images and own-interaction history; compose the S22 objective and optional S12 explicitly. | Verify temporal observation/memory and sequence replay/reset rules, actor RAM-isolation, real parameter updates, evaluation without learning/noise, native/tensor disposal and measured GPU memory. Run a bounded live interaction/training smoke; do not call it successful game completion. Measure raw observation/sequence Redis costs for a finite budget before choosing storage. Trainable-encoder embeddings cannot silently replace replay observations; any cache/frozen encoder needs a version/gradient-validity decision. Missing visual capture cannot fall back to RAM action selection. |
| S13 | Model persistence redesign | Save and resume compatible visual-policy checkpoints and experiment state. | Round-trip model/optimizer/exploration/RNG metadata as applicable, observation/action/reward versions, training counters and playthrough achievement-ledger identity. Explicitly initialize or restore temporal state without rewarding a pre-existing achievement again; incompatible checkpoints/data are rejected, isolated or deliberately migrated, never silently reused. |
| S27 (Bug) | [Full Flow story archive contract](../stories/archive/S27-full-flow-story-archive.md) | Restore archive support for Full-depth plans whose detailed specification and companions live in `_bmad-output`. | A lightweight canonical record under `docs/stories/archive/` links to the preserved full spec; Light/Standard movement and review/status/permission gates remain unchanged. |

## Delivery Order and Boundaries

Validate emulator evidence in S10 before implementing S22; complete the approved progress contract before S11's rewarded end-to-end acceptance. S11 need not wait for optional S12. S13 follows the new training/reward formats. RAM may be stored as access-separated diagnostic evidence, but must not be concatenated into actor observations, recurrent inputs or model-accessible replay fields. Scalar rewards/done signals train the learner and control episode lifecycle; they are not extra RAM features fed into action selection. The goal is full-game learning; no finite smoke-test duration guarantees it.

S27 is a separate workflow Bug that enables archiving Full-depth story plans; it does not change S11's scope, status, dependencies, or implementation session.

## Future Candidate

S19 — Port CleanRL PPO + LSTM to TorchSharp and evaluate it against the navigation task (`story/s19-ppo-lstm-spike`) is outside the current Initiative completion scope and requires a separately approved scope update or follow-on Initiative; it does not replace the S8-selected learner for S11. See WORK_ITEMS for dependency edges.

## Branch and Delivery

Create each story branch from `epic/e2-rl-training-and-models`. Use Quick Flow for a single well-defined build; use Full Flow when requirements or architecture must be settled first. Light/Standard plans live under `docs/stories/`; Full-depth spec folders live under `_bmad-output/spec-S<n>-<slug>/`.

E2 uses Full Flow in Automated mode, with parent
`initiative/i1-computer-vision-rl-overhaul`. The user directly authorized this
mode and the associated planning and ordinary Git operations in the combined
approval for E2 closure. This delegates decisions, not evidence: do not
archive E2 unless its applicable success signals and verification pass; do not
close I1, weaken its criteria, force-push, or treat unqualified evidence as
eligible for production rewards or termination.